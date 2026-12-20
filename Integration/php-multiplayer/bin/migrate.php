<?php
declare(strict_types=1);

require dirname(__DIR__) . '/vendor/autoload.php';
use App\Persistence\Connection;

$db = Connection::waitForDatabase();
$db->exec('CREATE TABLE IF NOT EXISTS migrations (filename VARCHAR(100) PRIMARY KEY,
    applied_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP) ENGINE=InnoDB');
$files = glob(dirname(__DIR__) . '/database/migrations/*.sql');
if (!$files || (isset($argv[1]) && !in_array($argv[1], array_map('basename', $files), true))) {
    throw new InvalidArgumentException('Missing or unknown migration');
}
$done = $db->query('SELECT filename FROM migrations')->fetchAll(PDO::FETCH_COLUMN);
foreach ($files as $file) {
    $name = basename($file);
    if (!in_array($name, $done, true)) {
        $db->exec(file_get_contents($file));
        $db->prepare('INSERT INTO migrations(filename) VALUES (?)')->execute([$name]);
        echo "Applied $name\n";
    }
    if (($argv[1] ?? null) === $name) break;
}
echo "Schema ready.\n";
