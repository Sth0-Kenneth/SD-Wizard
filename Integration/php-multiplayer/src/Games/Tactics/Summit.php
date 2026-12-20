<?php
declare(strict_types=1);
namespace App\Games\Tactics;

use App\Games\GameModule;
use DomainException;

final class Summit implements GameModule
{
    public function start(): array
    {
        $units = [];
        foreach ([6,24,11,29] as $id=>$cell) {
            $units[] = ['owner'=>intdiv($id,2), 'cell'=>$cell, 'hp'=>3, 'moved'=>false, 'hit'=>false];
        }
        return ['turn'=>0,'winner'=>null,'rocks'=>[8,15,20,27],'units'=>$units];
    }

    private function distance(int $a, int $b): int
    {
        return abs($a%6-$b%6) + abs(intdiv($a,6)-intdiv($b,6));
    }

    private function moves(array $state, array $unit): array
    {
        if ($unit['moved']) return [];
        $blocked = $state['rocks'];
        foreach ($state['units'] as $u) if ($u['hp']) $blocked[] = $u['cell'];
        $front = [$unit['cell']];
        $moves = [];
        for ($step=0; $step<3; $step++) {
            $next = [];
            foreach ($front as $p) {
                foreach ([$p-6,$p+6,$p-1,$p+1] as $q) {
                    if ($q<0 || $q>=36 || $this->distance($p,$q)!==1 || in_array($q,$blocked,true)) continue;
                    $next[] = $blocked[] = $moves[] = $q;
                }
            }
            $front = $next;
        }
        return $moves;
    }

    public function viewFor(array $state, int $seat): array
    {
        foreach ($state['units'] as &$unit) {
            $unit['moves'] = $unit['targets'] = [];
            if (!$unit['hp'] || $unit['owner']!==$seat || $state['turn']!==$seat || $state['winner']!==null) continue;
            $unit['moves'] = $this->moves($state,$unit);
            foreach ($state['units'] as $other) {
                if ($other['hp'] && !$unit['hit'] && $other['owner']!==$seat &&
                    $this->distance($unit['cell'],$other['cell'])<=2) $unit['targets'][]=$other['cell'];
            }
        }
        return $state;
    }

    public function apply(array $state, int $seat, array $action): array
    {
        if ($state['turn'] !== $seat) throw new DomainException('not_your_turn');
        if ($action['action']==='end') {
            $state['turn'] = 1-$seat;
            foreach ($state['units'] as &$unit) $unit['moved']=$unit['hit']=false;
            return $state;
        }
        $id = $action['unit'] ?? -1;
        $cell = $action['cell'] ?? -1;
        $legal = $this->viewFor($state,$seat)['units'][$id] ?? null;
        if (!$legal) throw new DomainException('illegal_action');
        if ($action['action']==='move' && in_array($cell,$legal['moves'],true)) {
            $state['units'][$id]['moved']=true;
            $state['units'][$id]['cell']=$cell;
        } elseif ($action['action']==='attack' && in_array($cell,$legal['targets'],true)) {
            $state['units'][$id]['hit']=true;
            $remaining=0;
            foreach ($state['units'] as &$other) {
                if ($other['owner']===$seat || !$other['hp']) continue;
                if ($other['cell']===$cell) --$other['hp'];
                $remaining+=$other['hp'];
            }
            if (!$remaining) $state['winner']=$seat;
        } else throw new DomainException('illegal_action');
        return $state;
    }
}
