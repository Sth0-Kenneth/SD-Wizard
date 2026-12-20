<?php
declare(strict_types=1);
namespace App\Lobby;

use App\Auth\Sessions;
use App\Games\Brawler\Ring;
use App\Persistence\Connection;
use App\Persistence\Matches;
use DomainException;
use Workerman\Connection\AsyncTcpConnection;
use Workerman\Connection\TcpConnection;
use Workerman\Timer;
use Throwable;

final class Lobby
{
    private array $online=[];
    private array $rooms=[];
    private array $membership=[];
    public int $bytes=0;
    public int $queued=0;

    public function send(TcpConnection $c,array $data): void
    {
        $json=json_encode($data,JSON_THROW_ON_ERROR);
        $this->bytes=max($this->bytes,strlen($json));
        $this->queued=max($this->queued,$c->getSendBufferQueueSize());
        $c->send($json);
    }

    private function publish(Room $room): void
    {
        foreach ($room->players as $seat=>$p) {
            if (isset($this->online[$p['id']])) $this->send($this->online[$p['id']],$room->snapshot($seat));
        }
    }

    private function listRooms(): void
    {
        $open=[];
        foreach ($this->rooms as $r) {
            if (!$r->match && count($r->players)===1 && !$r->away) {
                $open[]=['code'=>$r->code,'game'=>$r->game,'host'=>$r->players[0]['name']];
            }
        }
        foreach ($this->online as $id=>$c) {
            if (!isset($this->membership[$id])) {
                $this->send($c,['type'=>'lobby','rooms'=>$open,'online'=>count($this->online)]);
            }
        }
    }

    private function attach(TcpConnection $c, string $ticket): void
    {
        $player=(new Sessions(Connection::open()))->consume($ticket);
        $id=$player['id'];
        $room=$this->membership[$id]??null;
        if (!$room && ($match=Matches::load($id)) && $match['game']!=='ring') {
            $room=new Room('M'.$match['id'],$match['game']);
            $room->match=$match;
            $room->players=$match['state']['players'];
            $this->rooms[$room->code]=$room;
            foreach ($room->players as $p) {
                $this->membership[$p['id']]=$room;
                if (!isset($this->online[$p['id']])) $room->away[$p['id']]=time();
            }
        }
        $old=$this->online[$id]??null;
        $this->online[$id]=$c;
        $c->context->player=$player;
        if ($old) $old->close(json_encode(['type'=>'replaced']));
        $this->send($c,['type'=>'authenticated','id'=>$id,'name'=>$player['name']]);
        if ($room) {
            unset($room->away[$id]);
            $room->ring?->clear(array_search($id,array_column($room->players,'id'),true));
            $this->publish($room);
        }
        $this->listRooms();
    }

    public function disconnect(TcpConnection $c): void
    {
        $id=$c->context->player['id']??null;
        if (!$id || ($this->online[$id]??null)!==$c) return;
        unset($this->online[$id]);
        if ($room=$this->membership[$id]??null) {
            $seat=array_search($id,array_column($room->players,'id'),true);
            $room->away[$id]=time();
            $room->ring?->clear($seat);
            if (!$room->match) $room->ready[$seat]=false;
            $this->publish($room);
        }
        $this->listRooms();
    }

    private function leave(Room $room,int $id): void
    {
        unset($this->membership[$id],$room->away[$id]);
        $room->players=array_values(array_filter($room->players,fn($p)=>$p['id']!==$id));
        if (!$room->players) unset($this->rooms[$room->code]);
        else {
            $room->ready=[false];
            $this->publish($room);
        }
        $this->listRooms();
    }

    public function message(TcpConnection $c,array $m): void
    {
        $type=$m['type']??'';
        if ($type==='ping') {
            $this->send($c,['type'=>'pong','serverTimeMs'=>(int)(microtime(true)*1000)]);
            return;
        }
        if (!isset($c->context->player)) {
            if ($type!=='authenticate' || !is_string($m['ticket']??null)) throw new DomainException('not_authenticated');
            $this->attach($c,$m['ticket']);
            return;
        }
        $player=$c->context->player;
        $id=$player['id'];
        if (($this->online[$id]??null)!==$c) throw new DomainException('not_authenticated');
        $r=$this->membership[$id]??null;
        if (!$r && ($type==='room.create' || $type==='room.join')) {
            if ($type==='room.create') {
                $game=$m['game']??'';
                if (!in_array($game,['lines','summit','ring'],true)) throw new DomainException('unknown_game');
                do { $code=strtoupper(bin2hex(random_bytes(3))); } while (isset($this->rooms[$code]));
                $r=$this->rooms[$code]=new Room($code,$game);
            } else {
                $code=$m['code']??null;
                if (!is_string($code) || !isset($this->rooms[$code])) throw new DomainException('room_not_found');
                $r=$this->rooms[$code];
                if (count($r->players)>=2 || $r->match || $r->away) throw new DomainException('room_full');
            }
            $this->membership[$id]=$r;
            $r->players[]=['id'=>$id,'name'=>$player['name']];
            $r->ready[]=false;
            $this->publish($r);
            $this->listRooms();
            return;
        }
        // A final move may have committed before the socket received its receipt.
        // A finished match can only return an existing receipt, never accept another turn.
        if (!$r && $type==='game.action' && is_int($m['matchId']??null) &&
            is_string($m['requestId']??null) && is_int($m['expectedVersion']??null) && is_array($m['payload']??null)) {
            $past=Matches::load($id,$m['matchId']);
            if ($past && isset($past['state']['winner']) && $past['game']!=='ring') {
                $result=Matches::commit([$past['id'],$id,$m['requestId'],$m['expectedVersion'],$m['payload']]);
                $archive=new Room('M'.$past['id'],$past['game']);
                $archive->match=$past;
                $archive->players=$past['state']['players'];
                $this->send($c,$result['receipt']);
                $this->send($c,$archive->snapshot(array_search($id,array_column($archive->players,'id'),true)));
                return;
            }
        }
        if (!$r) throw new DomainException('not_a_player');
        $seat=array_search($id,array_column($r->players,'id'),true);
        if ($seat===false) throw new DomainException('not_a_player');
        if ($type==='match.resume') {
            $this->send($c,$r->snapshot($seat));
            return;
        }
        if ($r->busy) throw new DomainException('saving_turn');
        if ($type==='room.leave') {
            if (!$r->match) $this->leave($r,$id);
            else $this->save($r,$id,'quit-'.bin2hex(random_bytes(8)),$r->match['version'],['action'=>'forfeit']);
            return;
        }
        if (!$r->match) {
            if ($type==='room.ready') $r->ready[$seat]=!$r->ready[$seat];
            elseif ($type==='match.start') {
                if ($seat!==0 || $r->ready!==[true,true] || $r->away) throw new DomainException('not_ready');
                $r->match=Matches::create($r->game,$r->players);
                if ($r->game==='ring') $r->ring=new Ring();
            } else throw new DomainException('invalid_room_action');
            $this->publish($r);
            return;
        }
        if ($type!=='game.action' || ($m['matchId']??null)!==$r->match['id'] || !is_array($m['payload']??null)) {
            throw new DomainException('invalid_request');
        }
        $p=$m['payload'];
        if ($r->ring) {
            $r->ring->input($seat,$p);
            return;
        }
        $keys=match ($p['action']??'') {
            'place'=>['action','cell'], 'end'=>['action'], 'attack','move'=>['action','cell','unit'],
            default=>throw new DomainException('illegal_action')
        };
        if (array_diff(array_keys($p),$keys) || array_diff($keys,array_keys($p)) ||
            !is_int($p['cell']??0) || !is_int($p['unit']??0) ||
            !is_int($m['expectedVersion']??null) || !is_string($m['requestId']??null) ||
            !preg_match('/\A[A-Za-z0-9_-]{1,64}\z/',$m['requestId'])) throw new DomainException('invalid_request');
        $this->save($r,$id,$m['requestId'],$m['expectedVersion'],$p);
    }

    // A private loopback worker performs locking writes outside the simulation.
    private function save(Room $r,int $id,string $request,int $version,array $payload): void
    {
        $r->busy=true;
        $job=[$r->match['id'],$id,$request,$version,$payload];
        $link=new AsyncTcpConnection('text://127.0.0.1:8092');
        $link->onConnect=fn($socket)=>$socket->send(json_encode($job,JSON_THROW_ON_ERROR));
        $link->onMessage=function ($socket,$raw) use ($r,$id) {
            $result=json_decode($raw,true);
            $r->busy=false;
            if (isset($result['match'])) $r->match=$result['match'];
            if (isset($this->online[$id])) {
                $this->send($this->online[$id],$result['receipt']??['type'=>'error','code'=>$result['error']??'save_failed']);
            }
            if (isset($result['error'])) $r->retryAt=time()+2;
            $this->publish($r);
            if (isset($r->match['state']['winner'])) {
                foreach ($r->players as $p) unset($this->membership[$p['id']]);
                unset($this->rooms[$r->code]);
                $this->listRooms();
            }
            $socket->close();
        };
        $link->onClose=function () use ($r,$id) {
            if (!$r->busy) return;
            $r->busy=false;
            $r->retryAt=time()+2;
            if (isset($this->online[$id])) $this->send($this->online[$id],['type'=>'error','code'=>'save_failed']);
        };
        $link->connect();
        Timer::add(15,fn()=>$link->close(),[],false);
    }

    public function expire(): void
    {
        foreach ($this->rooms as $r) {
            if ($r->busy || $r->retryAt>time()) continue;
            foreach ($r->away as $id=>$since) {
                if (time()-$since<60) continue;
                if (!$r->match) $this->leave($r,$id);
                elseif ($r->ring) {
                    $r->ring->winner=count($r->away)===2?-1:($r->players[0]['id']===$id?1:0);
                    break;
                }
            }
        }
    }

    public function step(bool $broadcast): void
    {
        foreach ($this->rooms as $r) {
            if (!$r->ring || $r->busy || $r->retryAt>time()) continue;
            if (!$r->away) $r->ring->step();
            if ($r->ring->winner!==null) {
                $this->save($r,$r->players[0]['id'],'ring-result',0,['action'=>'finish','result'=>$r->ring->view()]);
            } elseif ($broadcast && !$r->away) $this->publish($r);
        }
    }
}
