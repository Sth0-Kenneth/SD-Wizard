<?php
declare(strict_types=1);

use Workerman\Worker;
use Workerman\Timer;
use Workerman\Connection\TcpConnection;

if(PHP_SAPI!=='cli') exit;
ini_set('display_errors','0');
ini_set('log_errors','1');
require __DIR__.'/Arena.php';
require __DIR__.'/Access.php';
spl_autoload_register(static function(string $name):void {
    if(!str_starts_with($name,'Workerman\\')) return;
    $file=str_replace('\\','/',substr($name,10)).'.php';
    foreach(['workerman/src/'.$file,'coroutine/src/'.$file,'coroutine/src/'.substr($file,10)] as $rel) {
        $path=__DIR__.'/vendor/'.$rel;
        if(is_file($path)) { require $path; return; }
    }
});
ini_set('serialize_precision','7');
$ip=getenv('SD_BIND')?:'127.0.0.1';
$port=(int)(getenv('SD_PORT')?:8787);
if(!filter_var($ip,FILTER_VALIDATE_IP,FILTER_FLAG_IPV4) || $port<1024 || $port>65535) exit("Invalid SD_BIND or SD_PORT\n");
$access=new Access($ip);
$server=new Worker("websocket://$ip:$port");
$server->name='SD wizard';
$server->count=1;
$rooms=[];
$clients=[];
function now():float { return hrtime(true)/1e9; }
function reject(TcpConnection $c,string $reason):void {
    if(!empty($c->context->closing)) return;
    $c->context->closing=true;
    $c->send(json_encode(['type'=>'error','error'=>$reason]));
    // Give the peer time to receive the final status while draining in-flight inputs.
    Timer::delay(0.15,static fn()=>$c->close("\x88\x02\x03\xe8",true));
}
function newCode(array $rooms):string {
    $alphabet='ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
    do {
        $code='';
        for($i=0;$i<6;$i++) $code.=$alphabet[random_int(0,31)];
    } while(isset($rooms[$code]));
    return $code;
}
$server->onConnect=static function(TcpConnection $c) use (&$clients) {
    if(count($clients)>=96) { $c->destroy(); return; }
    if(!getenv('SD_PROXY_KEY')) {
        $same=0;
        foreach($clients as $other) {
            if($other->getRemoteIp()===$c->getRemoteIp() && ++$same>=8) { $c->destroy(); return; }
        }
    }
    $c->maxPackageSize=8192;
    $c->maxSendBufferSize=65536;
    $c->onBufferFull=static fn($slow)=>$slow->destroy();
    $clients[$c->id]=$c;
    $p=$c->context;
    $p->code=null;
    $p->last=$p->window=$p->created=now();
    $p->count=$p->mask=$p->pressed=0;
    $p->slot=0; $p->move=$p->aim=null;
    $p->vote=false;
};
$server->onWebSocketConnect=static function($c,$request) use ($access) {
    if(!$access->handshake($c,$request)) {
        $c->close("HTTP/1.1 403 Forbidden\r\nConnection: close\r\nContent-Length: 0\r\n\r\n",true);
    }
};
$server->onMessage=static function(TcpConnection $c,$msg) use (&$rooms,$access) {
    $p=$c->context;
    if(!empty($p->closing)) return;
    $t=now();
    if($t-$p->window>=1) { $p->window=$t; $p->count=0; }
    if(++$p->count>120 || !is_string($msg) || strlen($msg)>32) { $c->destroy(); return; }
    if(!isset($p->identity)) {
        if(!$access->authenticate($c,$msg)) { reject($c,'auth'); return; }
        $c->send('{"type":"authenticated"}');
        return;
    }
    $p->last=$t;
    if($p->code===null) {
        $gate=false;
        if(in_array(getenv('SD_MODE'),['lan','local'],true) &&
           preg_match('/^route2 ([12]) ([0-5]{3})(?: ([A-Z2-9]{6}))?$/D',$msg,$m)) {
            $p->chapter=(int)$m[1];
            $hand=array_map('intval',str_split($m[2]));
            if(count(array_unique($hand))!==3) { reject($c,'protocol'); return; }
            $gate=true;
            $p->hand=$hand;
            $msg=isset($m[3])?'join '.$m[3]:'create';
        }
        if(!$access->attempt($p,$msg==='create'?'create':'join')) { reject($c,'limit'); return; }
        if($msg==='create' && count($rooms)<32) {
            $code=newCode($rooms);
            $rooms[$code]=(object)['clients'=>[$c],'gate'=>$gate,'frame'=>0,'game'=>null,'created'=>$t];
            $p->seat=0;
        } elseif(preg_match('/^join ([A-Z2-9]{6})$/D',$msg,$m) && isset($rooms[$m[1]]) && $rooms[$m[1]]->gate===$gate && count($rooms[$m[1]]->clients)===1) {
            $code=$m[1];
            $room=$rooms[$code];
            $room->clients[]=$c;
            $room->game=$gate?true:new Arena();
            $p->seat=1;
        } else { reject($c,'room'); return; }
        $p->code=$code;
        $c->send(json_encode(['type'=>'seat','seat'=>$p->seat,'code'=>$code]));
        if($gate && $p->seat===1) {
            $start=json_encode(['type'=>'gate','chapter'=>$room->clients[0]->context->chapter,'first'=>$room->clients[0]->context->hand,'second'=>$p->hand]);
            foreach($room->clients as $peer) $peer->send($start);
        }
        return;
    }
    $room=$rooms[$p->code]??null;
    if(!$room) return;
    if(preg_match('/^c (\d{1,4}) ([0-3]) (\d{1,3}) (\d{1,3}) (\d{1,3}) (\d{1,3})$/D',$msg,$m)) {
        [, $mask,$slot,$ax,$ay,$mx,$my]=array_map('intval',$m);
        if($mask>($room->gate?2047:1023) || $ax>767 || $ay>431 || $mx>767 || $my>431) { reject($c,'protocol'); return; }
        $p->mask=$mask&1023;
        $p->pressed|=$mask&($room->gate?1279:255);
        if($slot) $p->slot=$slot;
        if($mx) $p->move=['x'=>$mx,'y'=>$my];
        if($ax) $p->aim=['x'=>$ax,'y'=>$ay];
    } elseif(preg_match('/^i ([0-9]{1,3})$/D',$msg,$m) && (int)$m[1]<=127) {
        // Preserve a tap even if press and release arrive within the same tick.
        $p->mask=(int)$m[1];
        $p->pressed|=$p->mask;
    } elseif(!$room->gate && $msg==='again' && $room->game?->mode===Arena::RESULT) {
        $p->vote=true;
        if($room->clients[1-$p->seat]->context->vote) {
            foreach($room->clients as $peer) $peer->context->vote=false;
            $room->game=new Arena();
        }
    } else reject($c,'protocol');
};
$server->onClose=static function($c) use (&$rooms,&$clients,$access) {
    $access->close($c->context);
    unset($clients[$c->id]);
    $code=$c->context->code??null;
    if($code===null || !isset($rooms[$code])) return;
    $room=$rooms[$code];
    unset($rooms[$code]);
    foreach($room->clients as $peer) if($peer!==$c) reject($peer,'left');
};
$server->onWorkerStart=static function() use (&$rooms,&$clients,$ip,$port,$access) {
    echo "\nSD wizard ready on ws://$ip:$port/duel\n";
    if(getenv('SD_MODE')==='lan') {
        echo "Use 127.0.0.1:$port on this PC. LAN addresses for your guest:\n";
        foreach(gethostbynamel(gethostname())?:[] as $host) echo "  $host:$port\n";
    }
    $last=now();
    $acc=0.0;
    $tick=0;
    Timer::add(0.008,static function() use (&$rooms,&$last,&$acc,&$tick) {
        $time=now();
        $acc+=min(0.1,$time-$last);
        $last=$time;
        while($acc>=1/60) {
            $acc-=1/60;
            ++$tick;
            foreach($rooms as $room) {
                if(!$room->game) continue;
                $inputs=[];
                foreach($room->clients as $peer) {
                    $p=$peer->context;
                    $inputs[]=($time-$p->last>0.55)?Arena::IDLE:[
                        'mask'=>$p->mask|$p->pressed, 'slot'=>$p->slot,
                        'aim'=>$p->aim, 'move'=>$p->move
                    ];
                    $p->pressed=$p->slot=0;
                    $p->move=null;
                }
                if($room->gate) {
                    // Ordered LAN frames drive the same campaign simulation on both PCs.
                    $packet=['type'=>'gateTick','ticks'=>++$room->frame];
                    foreach($inputs as $i=>$input) {
                        $packet[$i===0?'first':'second']=[
                            $input['mask'],$input['slot'],$input['aim']['x']??0,$input['aim']['y']??0,
                            $input['move']['x']??0,$input['move']['y']??0
                        ];
                    }
                    $wire=json_encode($packet);
                    foreach($room->clients as $peer) $peer->send($wire);
                    continue;
                }
                $room->game->step(...$inputs);
                if(($tick%2)===0) {
                    $packet=json_encode($room->game);
                    foreach($room->clients as $peer) $peer->send($packet);
                }
            }
        }
    });
    Timer::add(2,static function() use (&$clients,&$rooms,$access) {
        $access->sweep();
        $t=now();
        foreach($clients as $c) {
            $p=$c->context;
            if(!isset($p->identity) && $t-$p->created>4) { $c->destroy(); continue; }
            if(isset($p->identity) && !$access->valid($p)) { reject($c,'expired'); continue; }
            if($t-$p->last>10) { $c->destroy(); continue; }
            if($p->code!==null && isset($rooms[$p->code]) && !$rooms[$p->code]->game) {
                if($t-$p->created>600) reject($c,'expired');
                else $c->send('{"type":"ping"}');
            }
        }
    });
};
Worker::runAll();
