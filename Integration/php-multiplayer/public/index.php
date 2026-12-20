<?php
declare(strict_types=1);
require dirname(__DIR__) . '/vendor/autoload.php';

use App\Auth\Sessions;
use App\Persistence\Connection;

header('Content-Type: application/json; charset=utf-8');
header('Cache-Control: no-store');
ini_set('display_errors','0');

function respond(array $body, int $status=200): never {
    http_response_code($status);
    echo json_encode($body, JSON_THROW_ON_ERROR);
    exit;
}

try {
    $route = parse_url($_SERVER['REQUEST_URI'], PHP_URL_PATH);
    $method = $_SERVER['REQUEST_METHOD'];
    $db = Connection::open();
    $sessions = new Sessions($db);
    $hash = hash('sha256', $_COOKIE['arcade'] ?? '');
    if ($method === 'GET' && $route === '/api/health') {
        $db->query('SELECT 1 FROM tickets LIMIT 1');
        respond(['status'=>'ok','database'=>'connected']);
    }
    if ($method === 'GET' && $route === '/api/me') respond(['player'=>$sessions->profile($hash)]);
    if ($method !== 'POST') respond(['error'=>'not_found'],404);
    $origin=$_SERVER['HTTP_ORIGIN']??'';
    $proxy=Sessions::secureProxy();
    $allowed=$proxy ? ($origin!=='' && $origin===getenv('SD_PUBLIC_ORIGIN') && str_starts_with($origin,'https://'))
                    : Sessions::allowed($origin);
    if (!$allowed ||
        explode(';',$_SERVER['CONTENT_TYPE'] ?? '')[0] !== 'application/json') {
        respond(['error'=>'invalid_origin_or_content_type'],403);
    }
    $raw=file_get_contents('php://input',false,null,0,8193);
    if(strlen($raw)>8192) respond(['error'=>'too_large'],413);
    $body = json_decode($raw,true,8,JSON_THROW_ON_ERROR);
    if (!is_array($body)) respond(['error'=>'invalid_request'],400);
    if ($route === '/api/socket-ticket') respond(['ticket'=>$sessions->ticket($hash)]);
    if ($route === '/api/wizard-pass') respond(['pass'=>$sessions->wizardPass($hash)]);
    $token = '';
    $id = null;
    if (in_array($route, ['/api/login','/api/register','/api/guest'],true)) {
        $id = $sessions->signIn(substr($route,5),$body);
        $token = $sessions->issue($id);
    } elseif ($route !== '/api/logout') respond(['error'=>'not_found'],404);
    $db->prepare('DELETE FROM sessions WHERE token_hash=?')->execute([$hash]);
    setcookie('arcade', $token, ['expires'=>$token ? time()+604800 : 1, 'path'=>'/',
        'secure'=>$proxy || !empty($_SERVER['HTTPS']), 'httponly'=>true,'samesite'=>'Strict']);
    respond(['player'=>$id ? $sessions->profile(hash('sha256',$token)) : null]);
} catch (DomainException $e) {
    respond(['error'=>$e->getMessage()], $e->getMessage()==='not_authenticated'?401:400);
} catch (JsonException) {
    respond(['error'=>'invalid_json'],400);
} catch (Throwable $e) {
    error_log('API unavailable: '.get_class($e).' '.$e->getCode());
    respond(['status'=>'unavailable'],503);
}
