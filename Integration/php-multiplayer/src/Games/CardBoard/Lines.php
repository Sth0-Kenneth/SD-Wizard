<?php
declare(strict_types=1);
namespace App\Games\CardBoard;

use App\Games\GameModule;
use DomainException;

final class Lines implements GameModule
{
    public function start(): array
    {
        return ['board'=>array_fill(0,9,null), 'turn'=>0, 'winner'=>null];
    }

    public function apply(array $state, int $seat, array $action): array
    {
        if ($state['turn'] !== $seat) throw new DomainException('not_your_turn');
        $i = $action['cell'] ?? -1;
        if (($action['action'] ?? '') !== 'place' || !is_int($i) || $i<0 || $i>8 || $state['board'][$i] !== null) {
            throw new DomainException('illegal_action');
        }
        $state['board'][$i] = $seat;
        foreach ([[0,1,2],[3,4,5],[6,7,8],[0,3,6],[1,4,7],[2,5,8],[0,4,8],[2,4,6]] as $line) {
            foreach ($line as $cell) if ($state['board'][$cell] !== $seat) continue 2;
            return array_replace($state, ['winner'=>$seat,'line'=>$line]);
        }
        if (!in_array(null,$state['board'],true)) $state['winner'] = -1;
        $state['turn'] = 1-$seat;
        return $state;
    }

    public function viewFor(array $state, int $seat): array { return $state; }
}
