<?php
declare(strict_types=1);
require __DIR__.'/../Server/Arena.php';
function check(bool $ok,string $why):void {
    if(!$ok) throw new RuntimeException($why);
}
function game():Arena {
    $g=new Arena();
    for($i=0;$i<135;$i++) $g->step();
    foreach($g->players as $p) {
        check(count(array_unique($p->spells))===3,'duplicate slot');
        $p->spells=[0,1,4];
    }
    return $g;
}
function advance(Arena $g,int $count,array $a=Arena::IDLE,array $b=Arena::IDLE):void {
    while($count-->0) $g->step($a,$b);
}
function aim(int $x,int $slot=1,bool $down=true):array {
    return ['slot'=>$slot,'mask'=>$down?128:0,'aim'=>['x'=>$x,'y'=>232]]+Arena::IDLE;
}
$g=game();
$g->players[0]->pos['y']=152;
$g->step(['move'=>['x'=>630,'y'=>152]]+Arena::IDLE);
for($i=0;$i<240;$i++) {
    $g->step();
    foreach(Arena::PILLARS as [$x,$y]) {
        $p=$g->players[0]->pos;
        check(hypot($p['x']-$x,$p['y']-$y)>=34.99,'pillar traversal');
    }
}
check($p['x']==630 && $p['y']==152,'destination');
$g=game();
advance($g,6,['mask'=>256]+aim(613));
$g->step();
check(!$g->shots && !$g->players[0]->charge,'tap only selects');
advance($g,90,['mask'=>256]+aim(613));
check(!$g->shots && $g->players[0]->charge===72,'charge cap');
$g->step(aim(613,1,false));
check(count($g->shots)===1 && $g->shots[0]->damage===42,'charged release');
advance($g,80);
check($g->players[1]->life===58,'charged damage');
$g=game();
advance($g,18,aim(613));
check(count($g->shots)===1 && !$g->players[0]->charge,'mouse does not charge');
$g->step(aim(613,1,false));
check($g->shots[0]->damage===14,'tap');
$g=game();
advance($g,25,aim(613,2));
check(count($g->shots)===2 && $g->shots[0]->ttl===4,'sustained spray');
advance($g,40);
check(!$g->shots,'spray release and range');
foreach([1=>110,2=>124] as $spell=>$limit) {
    $g=game();
    $g->players[0]->spells=[0,$spell,4];
    $g->step(aim(613,2));
    $last=0;
    while($g->shots) {
        $last=hypot($g->shots[0]->pos['x']-155,$g->shots[0]->pos['y']-232);
        $g->step();
    }
    check(abs($last-$limit)<0.001,'spray reach');
}
$g=game();
advance($g,20,aim(613),aim(155));
advance($g,35);
check(!$g->shots && $g->hits[0]->label==='CLASH' && $g->players[0]->life===100,'projectile collision');
$g=game();
$g->players[1]->spells=[5,3,2];
advance($g,35,aim(613,3),aim(155));
check($g->players[1]->life===100 && $g->hits[0]->label==='BLOCK','ward');
$g=game();
advance($g,1500);
check(count($g->portals)===3,'portal cap');
$before=$g->players[0]->spells;
$g->players[0]->pos=$g->portals[0];
$g->step(aim(613,2,false));
$after=$g->players[0]->spells;
check(count($g->portals)===2 && $after[0]===$before[0] && $after[2]===$before[2] &&
    !in_array($after[1],$before,true),'selected reroll');
advance($g,500);
check(count($g->portals)===3,'replenish portals');
$g=game();
$g->step(aim(384,3),aim(384,3));
advance($g,35);
check($g->hits[0]->label==='CLASH','lightning clash');
$g=game();
$target=$g->players[1];
$start=$target->pos;
foreach([Arena::FIREBALL,Arena::SHARD,Arena::FLAME,Arena::FROST] as $kind) {
    $g->shots[]=(object)['owner'=>0,'kind'=>$kind,'pos'=>$target->pos,'speed'=>['x'=>0,'y'=>0],'ttl'=>3,'radius'=>8,'damage'=>1];
    $g->step();
    if($kind===Arena::FIREBALL) check($target->pos==$start,'fireball must not move players');
}
check($target->bleed>0 && $target->burn>0 && $target->slow===60,'status applied');
advance($g,90);
check($target->life===87 && !$target->burn && !$target->bleed && !$target->slow,'timed damage and expiry');
echo "PASS PHP pathfinding, spells, charge, sprays, collisions, ward and portals.\n";
