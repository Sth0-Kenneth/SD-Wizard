<?php
declare(strict_types=1);

trait Navigation
{
    private array $paths=[[],[]];

    // Squared distance from point to the closest point on a line segment.
    private static function segment2(array $a,array $b,float $x,float $y): float
    {
        $dx=$b['x']-$a['x']; $dy=$b['y']-$a['y'];
        $fx=$x-$a['x']; $fy=$y-$a['y'];
        $den=$dx*$dx+$dy*$dy;
        $t=$den<0.0001?0:max(0,min(1,($fx*$dx+$fy*$dy)/$den));
        return ($fx-$t*$dx)**2+($fy-$t*$dy)**2;
    }
    private static function visible(array $a,array $b): bool
    {
        foreach(self::PILLARS as [$x,$y]) if(self::segment2($a,$b,$x,$y)<(self::PILLAR_GAP-.01)**2) return false;
        return true;
    }
    private static function plot(array $start,array $end): array
    {
        $end=self::legal($end);
        if(self::visible($start,$end)) return [$end];
        $nodes=[$start,$end];
        foreach(self::PILLARS as [$x,$y]) {
            $step=self::PILLAR_GAP+2;
            foreach([-$step,0,$step] as $i) foreach([-$step,0,$step] as $j)
                if(($i||$j) && $y+$j>=113 && $y+$j<=351) $nodes[]=['x'=>$x+$i,'y'=>$y+$j];
        }
        $cost=[0=>0]; $seen=[]; $prev=[];
        while($cost) {
            $best=array_search(min($cost),$cost,true);
            if($best===1) {
                $route=[];
                for($i=1;$i!==0;$i=$prev[$i]) array_unshift($route,$nodes[$i]);
                return $route;
            }
            $seen[$best]=true;
            foreach($nodes as $i=>$node) {
                if(isset($seen[$i])) continue;
                $alt=$cost[$best]+self::distance($nodes[$best],$node);
                if($alt>=($cost[$i]??INF) || !self::visible($nodes[$best],$node)) continue;
                $cost[$i]=$alt;
                $prev[$i]=$best;
            }
            unset($cost[$best]);
        }
        return [];
    }
    private function move(int $id,array $cmd): void
    {
        $p=$this->players[$id];
        $mask=$cmd['mask'];
        $old=$p->pos;
        if($p->castTime) --$p->castTime;
        if($p->hurtTime) --$p->hurtTime;
        if($p->shield) --$p->shield;
        foreach($p->cooldown as $i=>$cd) $p->cooldown[$i]=max(0,$cd-1);
        $speed=$p->slow?1.7:2.6;
        if($p->slow) --$p->slow;
        $x=(($mask>>1)&1)-($mask&1);
        $y=(($mask>>3)&1)-(($mask>>2)&1);
        $path=&$this->paths[$id];
        if($cmd['move']) $path=self::plot($p->pos,$cmd['move']);
        if($x||$y) {
            $path=[];
            $p->pos=self::legal(self::plus($p->pos,compact('x','y'),$speed/hypot($x,$y)));
        } elseif($path) {
            $d=self::distance($p->pos,$path[0]);
            $p->pos=self::legal(self::plus($p->pos,self::direction($p->pos,$path[0]),min($speed,$d)));
            if($d<=$speed) array_shift($path);
        }
        $p->motion=self::plus($p->pos,$old,-1);
        $p->destination=$path?end($path):['x'=>0,'y'=>0];
    }
}
