<?php
declare(strict_types=1);
namespace App\Lobby;

use App\Games\Brawler\Ring;
use App\Persistence\Matches;

final class Room
{
    public array $players=[];
    public array $ready=[];
    public ?array $match=null;
    public ?Ring $ring=null;
    public bool $busy=false;
    public array $away=[];
    public int $retryAt=0;

    public function __construct(public string $code, public string $game) {}

    public function snapshot(int $seat): array
    {
        $state=null;
        if ($this->match) {
            if ($this->ring) {
                $state=$this->ring->view();
                // Wait for the result transaction before announcing a winner.
                $state['winner']=$this->match['state']['winner'];
            } else {
                $state=Matches::rules($this->game)->viewFor($this->match['state'],$seat);
                unset($state['players']);
            }
        }
        return ['type'=>'room','code'=>$this->code,'game'=>$this->game,'seat'=>$seat,
            'players'=>$this->players,'ready'=>$this->ready,'away'=>array_keys($this->away),
            'matchId'=>$this->match['id']??null,'version'=>$this->match['version']??0,'state'=>$state];
    }
}
