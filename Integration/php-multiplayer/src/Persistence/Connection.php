<?php
declare(strict_types=1);

namespace App\Persistence;

use PDO;

final class Connection
{
    // Docker Desktop may restart all containers together before MySQL accepts connections.
    public static function waitForDatabase(): PDO
    {
        for ($i=0; ; ++$i) {
            try {
                return self::open();
            } catch (\PDOException $error) {
                if ($i>=45 || !in_array($error->errorInfo[1]??0,[2002,2003,2005],true)) throw $error;
                sleep(1);
            }
        }
    }

    public static function open(): PDO
    {
        $dsn = sprintf(
            'mysql:host=%s;port=%s;dbname=%s;charset=utf8mb4',
            getenv('DB_HOST'),
            getenv('DB_PORT'),
            getenv('DB_DATABASE')
        );
        $pdo = new PDO($dsn, getenv('DB_USERNAME'), getenv('DB_PASSWORD'), [
            PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION,
            PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC,
            PDO::ATTR_EMULATE_PREPARES => false,
            PDO::ATTR_PERSISTENT => false,
            PDO::ATTR_TIMEOUT => 3,
        ]);
        // Explicit choice for this application's transaction connections.
        $pdo->exec('SET SESSION TRANSACTION ISOLATION LEVEL READ COMMITTED');
        $pdo->exec('SET SESSION innodb_lock_wait_timeout = 3');
        return $pdo;
    }
}
