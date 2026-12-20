<?php
declare(strict_types=1);
namespace App\Games\Brawler;

use DomainException;

final class Ring
{
    private array $inputs = [];
    public array $fighters = [];
    public ?int $winner = null;
    public int $tick = 0;

    public function __construct()
    {
        foreach ([120,480] as $x) $this->fighters[]=['x'=>$x,'y'=>160,'hp'=>5,'cool'=>0,'seq'=>-1];
    }

    public function clear(int $seat): void
    {
        unset($this->inputs[$seat]);
        $this->fighters[$seat]['seq'] = -1;
    }

    public function input(int $seat, array $p): void
    {
        if (count($p)!==4 || !is_int($p['seq']??null) || !is_bool($p['attack']??null) ||
            !in_array($p['dx']??null,[-1,0,1],true) || !in_array($p['dy']??null,[-1,0,1],true)) {
            throw new DomainException('illegal_input');
        }
        if ($p['seq'] <= ($this->inputs[$seat]['seq'] ?? $this->fighters[$seat]['seq'])) return;
        $this->inputs[$seat]=$p+['expires'=>$this->tick+6];
    }

    public function step(): void
    {
        if ($this->winner!==null) return;
        ++$this->tick;
        foreach ($this->fighters as $i=>&$f) {
            $f['cool']=max(0,$f['cool']-1);
            $input=$this->inputs[$i]??null;
            if (!$input || $input['expires']<$this->tick) continue;
            $f['seq']=$input['seq'];
            $speed=9/max(1,hypot($input['dx'],$input['dy']));
            $f['x']=max(22,min(578,$f['x']+$speed*$input['dx']));
            $f['y']=max(22,min(298,$f['y']+$speed*$input['dy']));
        }
        unset($f);
        [$a,$b]=$this->fighters;
        $dx=$b['x']-$a['x'];
        $dy=$b['y']-$a['y'];
        $d=hypot($dx,$dy);
        if ($d<44) {
            $push=(44-$d)/2;
            foreach ([-1,1] as $i=>$sign) {
                $this->fighters[$i]['x']=max(22,min(578,$this->fighters[$i]['x']+$sign*$push*($d?$dx/$d:1)));
                $this->fighters[$i]['y']=max(22,min(298,$this->fighters[$i]['y']+$sign*$push*($d?$dy/$d:0)));
            }
        }
        foreach ($this->inputs as $i=>$input) {
            if ($input['expires']<$this->tick || !$input['attack'] || $this->fighters[$i]['cool']) continue;
            $this->fighters[$i]['cool']=10;
            if ($d<=84) --$this->fighters[1-$i]['hp'];
        }
        [$a,$b]=$this->fighters;
        if (!$a['hp'] || !$b['hp']) $this->winner = $a['hp']?0:($b['hp']?1:-1);
    }

    public function view(): array
    {
        return ['fighters'=>$this->fighters,'winner'=>$this->winner,'tick'=>$this->tick];
    }
}
