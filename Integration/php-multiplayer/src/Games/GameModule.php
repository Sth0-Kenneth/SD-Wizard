<?php
declare(strict_types=1);
namespace App\Games;

interface GameModule
{
    public function start(): array;
    public function apply(array $state, int $seat, array $action): array;
    public function viewFor(array $state, int $seat): array;
}
