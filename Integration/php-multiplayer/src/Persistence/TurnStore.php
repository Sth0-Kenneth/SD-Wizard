<?php
declare(strict_types=1);

namespace App\Persistence;

use Closure;
use DomainException;
use InvalidArgumentException;
use PDO;
use RuntimeException;
use Throwable;

final class TurnStore
{
    public function __construct(private PDO $pdo) {}

    /**
     * $userId comes from authentication, never from a client-supplied identity.
     * $action is validated and normalized into a fixed field order beforehand.
     * $apply validates rules and returns a NEW state without external side effects.
     */
    public function accept(
        int $matchId,
        int $userId,
        string $requestId,
        int $expectedVersion,
        array $action,
        Closure $apply
    ): array {
        if ($matchId < 1 || $userId < 1 || $expectedVersion < 0
            || !preg_match('/\A[A-Za-z0-9_-]{1,64}\z/', $requestId)) {
            throw new InvalidArgumentException('invalid_request');
        }
        $requestHash = hash('sha256', json_encode(
            ['expectedVersion' => $expectedVersion, 'action' => $action],
            JSON_THROW_ON_ERROR
        ));

        $this->pdo->beginTransaction();
        try {
            // All code that mutates this match must lock this row FIRST.
            $query = $this->pdo->prepare(
                'SELECT state_json, state_version, status, game_type, rules_version FROM matches
                 WHERE id = ? FOR UPDATE'
            );
            $query->execute([$matchId]);
            $match = $query->fetch();
            if (!$match) {
                throw new DomainException('match_not_found');
            }

            $query = $this->pdo->prepare(
                'SELECT user_id FROM match_players WHERE match_id = ? AND user_id = ?'
            );
            $query->execute([$matchId, $userId]);
            if (!$query->fetch()) {
                throw new DomainException('not_a_player');
            }

            // Check duplicates BEFORE status/version: a successful last move
            // must remain retryable even after the match has finished.
            $query = $this->pdo->prepare(
                'SELECT request_hash, receipt_json FROM match_actions
                 WHERE match_id = ? AND user_id = ? AND request_id = ?'
            );
            $query->execute([$matchId, $userId, $requestId]);
            $existing = $query->fetch();
            if ($existing) {
                if (!hash_equals($existing['request_hash'], $requestHash)) {
                    throw new DomainException('request_id_reused');
                }
                $receipt = json_decode($existing['receipt_json'], true, 512, JSON_THROW_ON_ERROR);
                $this->pdo->commit();
                return $receipt;
            }

            if ($match['status'] !== 'active') {
                throw new DomainException('match_not_active');
            }
            if ((int) $match['state_version'] !== $expectedVersion) {
                throw new DomainException('stale_state');
            }
            if ($match['state_json'] === null) {
                throw new RuntimeException('Match has no initialized state');
            }

            $state = json_decode($match['state_json'], true, 512, JSON_THROW_ON_ERROR);
            // Validate turn ownership, move legality, resources, etc. here.
            // The callback must not modify the live in-memory match object.
            $nextState = $apply($state, $userId, $action, $match['game_type'], $match['rules_version']);
            if (!is_array($nextState)) {
                throw new RuntimeException('Rules must return an array state');
            }
            $nextVersion = $expectedVersion + 1;
            $query = $this->pdo->prepare(
                'UPDATE matches SET state_json = ?, state_version = ?
                 WHERE id = ? AND state_version = ?'
            );
            $query->execute([
                json_encode($nextState, JSON_THROW_ON_ERROR),
                $nextVersion, $matchId, $expectedVersion,
            ]);
            if ($query->rowCount() !== 1) {
                throw new RuntimeException('Concurrent state change');
            }
            if (isset($nextState['winner'])) {
                $this->pdo->prepare("UPDATE matches SET status='finished',finished_at=NOW()
                    WHERE id=?")->execute([$matchId]);
                $this->pdo->prepare("UPDATE match_players SET result=CASE
                    WHEN ?=-1 THEN 'draw' WHEN seat_number=? THEN 'win' ELSE 'loss' END
                    WHERE match_id=?")->execute([$nextState['winner'],$nextState['winner'],$matchId]);
            }

            $receipt = [
                'type' => 'action.accepted',
                'requestId' => $requestId,
                'matchId' => $matchId,
                'stateVersion' => $nextVersion,
            ];
            $query = $this->pdo->prepare(
                'INSERT INTO match_actions
                 (match_id, user_id, request_id, request_hash, state_version, receipt_json)
                 VALUES (?, ?, ?, ?, ?, ?)'
            );
            $query->execute([
                $matchId, $userId, $requestId, $requestHash, $nextVersion,
                json_encode($receipt, JSON_THROW_ON_ERROR),
            ]);
            $this->pdo->commit();
            return $receipt;
        } catch (Throwable $error) {
            if ($this->pdo->inTransaction()) {
                $this->pdo->rollBack();
            }
            throw $error;
        }
    }
}
