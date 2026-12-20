<?php
declare(strict_types=1);
namespace App\Auth;

use PDO;
use DomainException;
use PDOException;

final class Sessions
{
    public function __construct(private PDO $db) {}

    public static function allowed(string $origin): bool
    {
        $port = (int)getenv('WEB_PORT');
        $suffix = $port === 80 ? '' : ":$port";
        return in_array($origin, ["http://localhost$suffix", "http://127.0.0.1$suffix"], true);
    }

    public static function secureProxy(): bool
    {
        $key=(string)getenv('SD_PROXY_KEY');
        return strlen($key)>=32 && hash_equals($key,(string)($_SERVER['HTTP_X_SD_PROXY']??''));
    }

    // A wizard pass cannot be used as an arcade socket ticket, or vice versa.
    public function wizardPass(string $hash): string
    {
        if (!$this->profile($hash)) throw new DomainException('not_authenticated');
        $value=strtoupper(bin2hex(random_bytes(6)));
        $this->db->exec('DELETE FROM tickets WHERE expires_at<=NOW()');
        $this->db->prepare('INSERT INTO tickets VALUES (?,?,NOW()+INTERVAL 90 SECOND)')
            ->execute([hash('sha256','wizard:'.$value),$hash]);
        return $value;
    }

    public function consumeWizard(string $value): array
    {
        if (!preg_match('/^[0-9A-F]{12}$/D',$value)) throw new DomainException('invalid_ticket');
        return $this->consume('wizard:'.$value,true);
    }

    public function profile(string $hash): ?array
    {
        $query = $this->db->prepare('SELECT u.id, u.display_name AS name FROM users u
            JOIN sessions s ON u.id=s.user_id WHERE token_hash=? AND expires_at>NOW()');
        $query->execute([$hash]);
        return $query->fetch() ?: null;
    }

    public function signIn(string $mode, array $body): int
    {
        $guest = $mode === 'guest';
        $email = $guest ? bin2hex(random_bytes(16)).'@guest.invalid' : ($body['email'] ?? '');
        $password = $guest ? bin2hex(random_bytes(24)) : ($body['password'] ?? '');
        if (!is_string($email) || strlen($email)>254 || !filter_var($email, FILTER_VALIDATE_EMAIL)
            || !is_string($password) || strlen($password)<8 || strlen($password)>72 || str_contains($password, "\0")) {
            throw new DomainException('invalid_email_or_password');
        }
        if ($mode === 'login') {
            $query = $this->db->prepare('SELECT id,password_hash FROM users WHERE email=?');
            $query->execute([$email]);
            $row = $query->fetch();
            if (!$row || !password_verify($password, $row['password_hash'])) {
                throw new DomainException('invalid_email_or_password');
            }
            return $row['id'];
        }
        $name = $body['name'] ?? '';
        if (!is_string($name) || !preg_match('/\A[\p{L}\p{N} _-]{1,20}\z/u', $name) || trim($name)==='') {
            throw new DomainException('invalid_player_name');
        }
        try {
            $this->db->prepare('INSERT INTO users(email,display_name,password_hash) VALUES(?,?,?)')
                ->execute([$email,trim($name),password_hash($password, PASSWORD_DEFAULT)]);
        } catch (PDOException $e) {
            if (($e->errorInfo[1] ?? null) === 1062) throw new DomainException('email_already_registered');
            throw $e;
        }
        return (int)$this->db->lastInsertId();
    }

    public function issue(int $id): string
    {
        $token = bin2hex(random_bytes(32));
        $this->db->exec('DELETE FROM sessions WHERE expires_at<=NOW()');
        $this->db->prepare('INSERT INTO sessions VALUES (?,?,NOW()+INTERVAL 7 DAY)')
            ->execute([hash('sha256',$token),$id]);
        return $token;
    }

    public function ticket(string $hash): string
    {
        if (!$this->profile($hash)) throw new DomainException('not_authenticated');
        $value = bin2hex(random_bytes(32));
        $this->db->exec('DELETE FROM tickets WHERE expires_at<=NOW()');
        $this->db->prepare('INSERT INTO tickets VALUES (?,?,NOW()+INTERVAL 30 SECOND)')
            ->execute([hash('sha256',$value),$hash]);
        return $value;
    }

    public function consume(string $value, bool $wizard=false): array
    {
        if (!$wizard && !preg_match('/^[a-f0-9]{64}$/D',$value)) throw new DomainException('invalid_ticket');
        $hash = hash('sha256',$value);
        $this->db->beginTransaction();
        try {
            $query = $this->db->prepare('SELECT session_hash FROM tickets
                WHERE ticket_hash=? AND expires_at>NOW() FOR UPDATE');
            $query->execute([$hash]);
            $session = $query->fetchColumn();
            $player = $session ? $this->profile($session) : null;
            if (!$player) throw new DomainException('invalid_ticket');
            $this->db->prepare('DELETE FROM tickets WHERE ticket_hash=?')->execute([$hash]);
            $this->db->commit();
            return $player + ['session'=>$session];
        } finally {
            if ($this->db->inTransaction()) $this->db->rollBack();
        }
    }
}
