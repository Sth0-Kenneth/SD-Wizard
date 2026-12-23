<?php
declare(strict_types=1);

require_once __DIR__.'/Navigation.php';

// This is the authoritative network simulation. One tick is 1/60 s.
// The public fields are the wire format consumed by Unity's NetworkMatch.
final class Arena
{
    use Navigation;
    const FIREBALL=0, FLAME=1, FROST=2, SHARD=3, STRIKE=4, WARD=5;
    const RECOVERY=[28,7,9,25,180,264];
    const IDLE=['mask'=>0,'slot'=>0,'aim'=>null,'move'=>null];
    private int $nextPortal;
    private array $held=[false,false], $autoAim=[false,false];
    public array $portals=[];
    const COUNTDOWN=1, PLAY=2, ROUND_END=4, RESULT=5;
    const PILLARS=[[256,152],[512,152],[256,312],[512,312]];
    public string $type='frame';
    public int $mode=1, $ticks=0, $round=1, $remaining=135, $winner=-1;
    public array $players=[], $score=[0,0], $shots=[], $storms=[], $hits=[];

    public function __construct() { $this->resetRound(); }

    private function resetRound(): void
    {
        $old=$this->players;
        $this->players=[];
        $this->held=$this->autoAim=[false,false];
        $this->paths=[[],[]];
        $this->portals=[];
        $this->nextPortal=random_int(180,360);
        foreach ([155,613] as $i=>$x) {
            $pool=range(0,5);
            shuffle($pool);
            $this->players[]=(object)['pos'=>['x'=>$x,'y'=>232],'life'=>100,'shield'=>0,'cooldown'=>[0,0,0],
                'destination'=>['x'=>0,'y'=>0], 'motion'=>['x'=>0,'y'=>0],'castDir'=>['x'=>0,'y'=>0],'castTime'=>0,'hurtTime'=>0,'slow'=>0,'bleed'=>0,'burn'=>0, 'charge'=>0, 'selected'=>0,
                'spells'=>$old[$i]->spells??array_slice($pool,0,3)];
        }
        $this->shots=$this->storms=$this->hits=[];
        $this->mode=self::COUNTDOWN;
        $this->ticks=0;
        $this->remaining=135;
        $this->winner=-1;
    }
    private static function distance(array $a,array $b): float
    {
        return hypot($b['x']-$a['x'],$b['y']-$a['y']);
    }
    private static function plus(array $p,array $v,float $factor=1): array
    {
        return ['x'=>$p['x']+$v['x']*$factor,'y'=>$p['y']+$v['y']*$factor];
    }
    private static function direction(array $a,array $b): array
    {
        $d=self::distance($a,$b);
        return $d==0 ? ['x'=>1,'y'=>0] : ['x'=>($b['x']-$a['x'])/$d,'y'=>($b['y']-$a['y'])/$d];
    }
    private const PILLAR_GAP=39;
    private static function legal(array $p): array
    {
        $p=['x'=>max(100,min(668,$p['x'])),'y'=>max(113,min(351,$p['y']))];
        foreach(self::PILLARS as [$x,$y]) {
            $c=['x'=>$x,'y'=>$y];
            if(self::distance($p,$c)<self::PILLAR_GAP) $p=self::plus($c,self::direction($c,$p),self::PILLAR_GAP);
        }
        return ['x'=>max(100,min(668,$p['x'])),'y'=>max(113,min(351,$p['y']))];
    }
    private function cast(int $owner,array $cmd): void
    {
        $p=$this->players[$owner];
        $mask=$cmd['mask'];
        $quick=($mask&16)?1:(($mask&32)?2:(($mask&64)?3:0));
        $select=$quick?:$cmd['slot'];
        if($select && $select!==$p->selected+1) {
            $p->selected=$select-1;
            $p->charge=0;
            $this->held[$owner]=false;
        }
        $down=$quick || ($mask&128);
        if($down || ($mask>>8)) $this->autoAim[$owner]=(bool)$quick;
        $target=$this->autoAim[$owner]||!$cmd['aim']?$this->players[1-$owner]->pos:$cmd['aim'];
        $tap=$down&&!$this->held[$owner];
        $this->held[$owner]=$down;
        $slot=$p->selected;
        if($p->cooldown[$slot]>0) return;
        $kind=$p->spells[$slot];
        $charge=0;
        if($kind===self::FIREBALL) {
            if($quick || ($mask>>8)===$slot+1) {
                $p->castDir=self::plus($target,$p->pos,-1);
                $p->charge=min(72,$p->charge+1);
                return;
            }
            $charge=$p->charge;
            $p->charge=0;
            if(!$tap && (!$charge || ($charge<12 && !$this->autoAim[$owner]))) return;
        } elseif(!$down || (!$tap && $kind!==self::FLAME && $kind!==self::FROST)) return;
        $p->castTime=24;
        $p->castDir=self::plus($target,$p->pos,-1);
        $p->cooldown[$slot]=self::RECOVERY[$kind];
        if($kind===self::WARD) { $p->shield=52; return; }
        if($kind===self::STRIKE) {
            $this->storms[]=(object)['owner'=>$owner,'pos'=>$target,'wait'=>35];
            return;
        }
        $dir=self::direction($p->pos,$target);
        $damage=14+intdiv(28*$charge,72); $radius=8+intdiv(8*$charge,72);
        $ttl=110; $speed=6.8;
        if($kind===self::SHARD) { $damage=11; $radius=7; $speed=9; }
        if($kind===self::FLAME || $kind===self::FROST) {
            $fire=$kind===self::FLAME;
            $spread=(intdiv($this->ticks,self::RECOVERY[$kind])%3-1)*.045;
            $dir=self::direction(['x'=>0,'y'=>0],['x'=>$dir['x']-$dir['y']*$spread,'y'=>$dir['y']+$dir['x']*$spread]);
            $damage=$fire?4:3; $radius=9; $speed=7; $ttl=$fire?15:17;
        }
        $this->shots[]=(object)['owner'=>$owner,'kind'=>$kind,'pos'=>self::plus($p->pos,$dir,12),
            'speed'=>['x'=>$dir['x']*$speed,'y'=>$dir['y']*$speed],'ttl'=>$ttl,'radius'=>$radius,'damage'=>$damage];
    }
    private function portals(): void
    {
        if(count($this->portals)<3 && $this->ticks>=$this->nextPortal) {
            $this->nextPortal=$this->ticks+random_int(270,480);
            for($n=0;$n<32;$n++) {
                $x=random_int(100,668); $y=random_int(119,334);
                $spot=compact('x','y');
                foreach(self::PILLARS as [$a,$b]) if(hypot($x-$a,$y-$b)<64) continue 2;
                foreach($this->portals as $other) if(self::distance($spot,$other)<84) continue 2;
                foreach($this->players as $p) if(self::distance($spot,$p->pos)<70) continue 2;
                $this->portals[]=$spot;
                break;
            }
        }
        for($i=count($this->portals)-1;$i>=0;--$i) {
            foreach($this->players as $p) {
                if(self::distance($this->portals[$i],$p->pos)>27) continue;
                $pool=array_values(array_diff(range(0,5),$p->spells));
                $p->spells[$p->selected]=$pool[random_int(0,count($pool)-1)];
                $p->charge=$p->cooldown[$p->selected]=0;
                $this->effect($p->pos,'REROLL',false);
                array_splice($this->portals,$i,1);
                break;
            }
        }
    }
    private function effect(array $pos,string $label,bool $lightning): void
    {
        $this->hits[]=(object)['pos'=>$pos,'label'=>$label,'lightning'=>$lightning,'time'=>37];
    }
    private function damage(object $p,int $amount,array $from,bool $storm,bool $push=true): void
    {
        $this->effect($p->pos,$p->shield?'BLOCK':"-$amount",$storm);
        if($p->shield) return;
        $p->hurtTime=18;
        $p->life=max(0,$p->life-$amount);
        if($push) $p->pos=self::legal(self::plus($p->pos,self::direction($from,$p->pos),$storm?15:9));
    }
    private function resolve(): void
    {
        $this->hits=array_values(array_filter($this->hits,fn($hit)=>--$hit->time>0));
        foreach($this->players as $p) {
            $damage=0;
            if($p->bleed>0 && --$p->bleed%30===0) $damage+=2;
            if($p->burn>0 && --$p->burn%30===0) ++$damage;
            if($damage && !$p->shield) {
                $p->life=max(0,$p->life-$damage);
                $this->effect($p->pos,"-$damage",false);
            }
        }
        foreach($this->shots as $s) {
            $s->pos=self::plus($s->pos,$s->speed);
            $x=$s->pos['x']; $y=$s->pos['y'];
            if(--$s->ttl<=0 || $x<52||$x>716||$y<73||$y>380) { $s->ttl=0; continue; }
            foreach(self::PILLARS as [$cx,$cy]) {
                if(hypot($x-$cx,$y-$cy)<=18+$s->radius) {
                    $this->effect($s->pos,'',false);
                    $s->ttl=0;
                    break;
                }
            }
        }
        foreach($this->shots as $i=>$a) {
            if(!$a->ttl) continue;
            for($j=$i+1;$j<count($this->shots);$j++) {
                $b=$this->shots[$j];
                if(!$b->ttl || $a->owner===$b->owner) continue;
                $d=self::plus($a->pos,$b->pos,-1);
                $start=self::plus(self::plus($d,$a->speed,-1),$b->speed);
                if(self::segment2($start,$d,0,0)>($a->radius+$b->radius)**2) continue;
                $this->effect(self::plus($b->pos,$d,.5),'CLASH',false);
                $a->ttl=$b->ttl=0;
                break;
            }
        }
        foreach($this->shots as $s) {
            if(!$s->ttl) continue;
            foreach($this->storms as $storm) {
                if($storm->wait===1 && $storm->owner!==$s->owner && self::distance($s->pos,$storm->pos)<=50+$s->radius) {
                    $this->effect($s->pos,'CLASH',false);
                    $s->ttl=0;
                    continue 2;
                }
            }
            $p=$this->players[1-$s->owner];
            if(self::distance($p->pos,$s->pos)<16+$s->radius) {
                if(!$p->shield) {
                    if($s->kind===self::FROST) $p->slow=60;
                    if($s->kind===self::SHARD) $p->bleed=$p->bleed?61+($p->bleed-1)%30:90;
                    if($s->kind===self::FLAME) $p->burn=$p->burn?61+($p->burn-1)%30:90;
                }
                $this->damage($p,$s->damage,$s->pos,false,$s->kind!==self::FIREBALL);
                $s->ttl=0;
            }
        }
        $this->shots=array_values(array_filter($this->shots,fn($s)=>$s->ttl>0));
        if(count($this->storms)===2) {
            [$a,$b]=$this->storms;
            if($a->wait===1 && $b->wait===1 && $a->owner!==$b->owner && self::distance($a->pos,$b->pos)<=100) {
                $d=self::plus($a->pos,$b->pos,-1);
                $this->effect(self::plus($b->pos,$d,.5),'CLASH',false);
                $this->storms=[];
            }
        }
        for($i=count($this->storms)-1;$i>=0;--$i) {
            $s=$this->storms[$i];
            if(--$s->wait>0) continue;
            $p=$this->players[1-$s->owner];
            if(self::distance($p->pos,$s->pos)<=50) $this->damage($p,32,$s->pos,true);
            else $this->effect($s->pos,'MISS',true);
            array_splice($this->storms,$i,1);
        }
    }
    public function step(array $blue=self::IDLE,array $red=self::IDLE): void
    {
        if($this->mode==self::COUNTDOWN) {
            foreach([$blue,$red] as $id=>$cmd)
                if($cmd['slot']) $this->players[$id]->selected=$cmd['slot']-1;
            if(--$this->remaining===0) $this->mode=self::PLAY;
            return;
        }
        if($this->mode==self::ROUND_END) {
            if(--$this->remaining===0) {
                if(max($this->score)>=2) $this->mode=self::RESULT;
                else { ++$this->round; $this->resetRound(); }
            }
            return;
        }
        if($this->mode!=self::PLAY) return;
        ++$this->ticks;
        [$a,$b]=$this->players;
        $this->move(0,$blue);
        $this->move(1,$red);
        $distance=self::distance($a->pos,$b->pos);
        if($distance<35) {
            $u=self::direction($a->pos,$b->pos);
            $a->pos=self::legal(self::plus($a->pos,$u,($distance-35)/2));
            $b->pos=self::legal(self::plus($b->pos,$u,(35-$distance)/2));
        }
        $this->cast(0,$blue);
        $this->cast(1,$red);
        $this->portals();
        $this->resolve();
        if(!$a->life || !$b->life || $this->ticks>=3600) {
            if($a->life!==$b->life) {
                $this->winner=$a->life>$b->life?0:1;
                ++$this->score[$this->winner];
            }
            $this->shots=$this->storms=[];
            $this->remaining=104;
            $this->mode=self::ROUND_END;
        }
    }
}
