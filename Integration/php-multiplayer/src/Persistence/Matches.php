<?php
declare(strict_types=1);
namespace App\Persistence;

use App\Games\GameModule;
use App\Games\CardBoard\Lines;
use App\Games\Tactics\Summit;
use DomainException;
use PDOException;

final class Matches
{
    public static function rules(string $game): GameModule
    {
        return match ($game) {
            'lines'=>new Lines(), 'summit'=>new Summit(),
            default=>throw new DomainException('unknown_game')
        };
    }

    public static function create(string $game, array $players): array
    {
        $state=['players'=>$players,'winner'=>null];
        if ($game!=='ring') $state+=self::rules($game)->start();
        $db=Connection::open();
        $db->beginTransaction();
        try {
            $db->prepare("INSERT INTO matches(game_type,rules_version,status,state_json)
                VALUES(?,'1','active',?)")->execute([$game,json_encode($state,JSON_THROW_ON_ERROR)]);
            $id=(int)$db->lastInsertId();
            $stmt=$db->prepare('INSERT INTO match_players(match_id,user_id,seat_number) VALUES(?,?,?)');
            foreach ($players as $seat=>$player) $stmt->execute([$id,$player['id'],$seat]);
            $db->commit();
            return ['id'=>$id,'game'=>$game,'version'=>0,'state'=>$state];
        } finally {
            if ($db->inTransaction()) $db->rollBack();
        }
    }

    public static function load(int $user, ?int $id=null): ?array
    {
        $stmt=Connection::open()->prepare('SELECT m.id,m.game_type AS game,m.rules_version,
            m.state_version AS version,m.state_json FROM matches m JOIN match_players p ON p.match_id=m.id
            WHERE p.user_id=? AND '.($id===null ? "m.status='active'" : 'm.id=?').' ORDER BY m.id DESC LIMIT 1');
        $stmt->execute($id===null?[$user]:[$user,$id]);
        if (!$row=$stmt->fetch()) return null;
        if ($row['rules_version']!=='1') throw new DomainException('unsupported_rules');
        $row['state']=json_decode($row['state_json'],true,32,JSON_THROW_ON_ERROR);
        unset($row['state_json']);
        return $row;
    }

    // Only the internal room owner can submit a ring result or a forfeit.
    public static function commit(array $job): array
    {
        [$id,$user,$request,$version,$payload]=$job;
        ksort($payload);
        for ($attempt=0; ; $attempt++) {
            try {
                $receipt=(new TurnStore(Connection::open()))->accept($id,$user,$request,$version,$payload,
                    static function ($s,$uid,$action,$game,$rules) {
                        if ($rules!=='1') throw new DomainException('unsupported_rules');
                        $seat=array_search($uid,array_column($s['players'],'id'),true);
                        if ($seat===false) throw new DomainException('not_a_player');
                        if ($action['action']==='forfeit') {
                            $s['winner']=1-$seat;
                            $s['forfeit']=true;
                            return $s;
                        }
                        if ($game==='ring') return array_replace($s,$action['result']);
                        return self::rules($game)->apply($s,$seat,$action);
                    });
                return ['receipt'=>$receipt,'match'=>self::load($user,$id)];
            } catch (PDOException $e) {
                if ($attempt>=2 || !in_array($e->errorInfo[1]??0,[1205,1213],true)) throw $e;
                usleep(random_int(10000,50000));
            }
        }
    }
}
