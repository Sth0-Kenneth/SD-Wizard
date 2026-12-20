<?php
declare(strict_types=1);
require dirname(__DIR__).'/vendor/autoload.php';

use App\Auth\Sessions;
use App\Lobby\Lobby;
use App\Persistence\Connection;
use App\Persistence\Matches;
use Workerman\Worker;
use Workerman\Timer;
use Workerman\Connection\TcpConnection;

$writer = new Worker('text://127.0.0.1:8092');
$writer->name='turn-writer';
$writer->count=1;
$writer->onMessage=static function ($c,$raw) {
    $job=json_decode($raw,true);
    try {
        $reply=Matches::commit($job);
    } catch (DomainException $e) {
        $reply=['error'=>$e->getMessage()];
        if ($e->getMessage()==='stale_state') $reply['match']=Matches::load($job[1],$job[0]);
    } catch (Throwable $e) {
        error_log('Turn failure '.get_class($e).' '.$e->getCode());
        $reply=['error'=>'save_failed'];
    }
    $c->close(json_encode($reply));
};

$server=new Worker('websocket://0.0.0.0:8081');
$server->name='arcade';
$server->count=1;
$lobby=new Lobby();
$server->onConnect=static function (TcpConnection $c) {
    $c->maxPackageSize=8192;
    $c->maxSendBufferSize=65536;
    $c->onBufferFull=fn($c)=>$c->destroy();
    $c->context->start=$c->context->last=$c->context->window=time();
    $c->context->count=0;
};
$server->onWebSocketConnect=static function ($c,$request) {
    if (!Sessions::allowed((string)$request->header('origin'))) {
        $c->close("HTTP/1.1 403 Forbidden\r\nConnection: close\r\n\r\n",true);
        return;
    }
    $c->context->allowed=true;
};
$server->onClose=$lobby->disconnect(...);
$server->onMessage=static function ($c,$raw) use ($lobby) {
    $ctx=$c->context;
    if (time()!==$ctx->window) {
        $ctx->window=time();
        $ctx->count=0;
    }
    if (empty($ctx->allowed) || strlen($raw)>4096 || ++$ctx->count>60) {
        $c->close();
        return;
    }
    try {
        $m=json_decode($raw,true,12,JSON_THROW_ON_ERROR);
        if (!is_array($m)) throw new DomainException('invalid_message');
        if (($m['type']??'')==='heartbeat.ack') {
            $ctx->last=time();
            return;
        }
        $lobby->message($c,$m);
        return;
    } catch (JsonException) {
        $code='invalid_json';
    } catch (DomainException $e) {
        $code=$e->getMessage();
    } catch (Throwable $e) {
        error_log('Socket failure '.get_class($e).' '.$e->getCode().' line '.$e->getLine());
        $code='temporarily_unavailable';
    }
    $lobby->send($c,['type'=>'error','code'=>$code]);
};
$server->onWorkerStart=static function ($worker) use ($lobby) {
    Connection::waitForDatabase()->exec("UPDATE matches SET status='aborted',finished_at=NOW()
        WHERE game_type='ring' AND status='active'");
    Timer::add(1,static function () use ($worker,$lobby) {
        foreach ($worker->connections as $c) {
            $ctx=$c->context;
            if ((!isset($ctx->player) && time()-$ctx->start>10) || time()-$ctx->last>55) $c->close();
        }
        $lobby->expire();
    });
    Timer::add(25,static function () use ($worker,$lobby) {
        try {
            $auth=new Sessions(Connection::open());
            foreach ($worker->connections as $c) {
                if (!isset($c->context->player)) continue;
                if (!$auth->profile($c->context->player['session'])) $c->close();
                else $lobby->send($c,['type'=>'heartbeat']);
            }
        } catch (Throwable) { error_log('Session check unavailable'); }
    });
    $last=hrtime(true);
    $lag=$ticks=$overloads=$maxStep=$maxDelay=0;
    Timer::add(0.01,static function () use ($lobby,&$last,&$lag,&$ticks,&$overloads,&$maxStep,&$maxDelay) {
        $now=hrtime(true);
        $maxDelay=max($maxDelay,$now-$last-10000000);
        $lag+=$now-$last;
        $last=$now;
        if ($lag>250000000) {
            $overloads++;
            $lag=250000000;
        }
        while ($lag>=50000000) {
            $start=hrtime(true);
            $lobby->step(++$ticks%2===0);
            $maxStep=max($maxStep,hrtime(true)-$start);
            $lag-=50000000;
        }
    });
    Timer::add(30,static function () use ($lobby,&$ticks,&$overloads,&$maxStep,&$maxDelay) {
        echo json_encode(['ticks'=>$ticks,'overloads'=>$overloads,'maxStepMs'=>$maxStep/1e6,
            'maxDelayMs'=>$maxDelay/1e6,'maxBytes'=>$lobby->bytes,'queued'=>$lobby->queued,
            'memory'=>memory_get_usage(true)])."\n";
        $ticks=$overloads=$maxStep=$maxDelay=$lobby->bytes=$lobby->queued=0;
    });
};
Worker::runAll();
