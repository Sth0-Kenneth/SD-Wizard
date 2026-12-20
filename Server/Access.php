<?php
declare(strict_types=1);

use App\Auth\Sessions;
use App\Persistence\Connection;
use Workerman\Connection\TcpConnection;
use Workerman\Worker;

final class Access
{
    private array $buckets=[];
    private array $active=[];
    private array $players=[];
    private array $origins;
    private string $proxy;
    private string $mode;
    private bool $online;
    private ?Sessions $sessions=null;

    function __construct(string $ip)
    {
        $this->mode=getenv('SD_MODE')?:'local';
        $this->proxy=(string)getenv('SD_PROXY_KEY');
        $public=(string)getenv('SD_PUBLIC_ORIGIN');
        $this->online=$public!=='' || $this->proxy!=='';
        if(!in_array($this->mode,['local','lan','relay'],true) ||
           ($this->mode==='local' && $ip!=='127.0.0.1') ||
           ($this->online && ($this->mode!=='relay' || strlen($this->proxy)<32 ||
             !preg_match('~^https://[a-z0-9.-]+(:[0-9]+)?$~iD',$public)))) {
            throw new RuntimeException('Invalid server mode or proxy configuration');
        }
        $this->origins=array_values(array_filter(array_map('trim',explode(',',getenv('SD_ORIGINS')?:''))));
        foreach($this->origins as $origin) {
            if(!preg_match('~^https://[a-z0-9.-]+(:[0-9]+)?$~iD',$origin) &&
                ($this->online || !preg_match('~^http://(localhost|127\.0\.0\.1):[0-9]+$~D',$origin))) {
                throw new RuntimeException('Use exact HTTPS game origins');
            }
        }
        if($this->online) $this->origins[]=$public;
        if($this->mode==='relay') {
            require_once '/app/vendor/autoload.php';
            Worker::$logFile='/tmp/wizard.log';
            Worker::$pidFile='/tmp/wizard.pid';
            Worker::$statusFile='/tmp/wizard.status';
        }
    }

    private function auth(): Sessions
    {
        return $this->sessions??=new Sessions(Connection::open());
    }
    private function audit(string $event,string $ip): void
    {
        // Never log request contents, room codes, passes or session hashes.
        if($this->allow('logs',30,60)) error_log('SD wizard '.$event.' '.substr(hash('sha256',$ip),0,12));
    }
    private function allow(string $key,int $limit,int $seconds): bool
    {
        $t=time();
        if(($this->buckets[$key][0]??0)<=$t) {
            if(count($this->buckets)>=10000 && !isset($this->buckets[$key])) return false;
            $this->buckets[$key]=[$t+$seconds,0];
        }
        return ++$this->buckets[$key][1]<=$limit;
    }
    public function handshake(TcpConnection $c,$request): bool
    {
        $p=$c->context;
        $ip=$c->getRemoteIp();
        $origin=(string)$request->header('origin');
        if($this->online) {
            if(!hash_equals($this->proxy,(string)$request->header('x-sd-proxy')) ||
               $request->header('x-forwarded-proto')!=='https') return false;
            $ip=(string)$request->header('x-real-ip');
            if(!filter_var($ip,FILTER_VALIDATE_IP)) return false;
        } elseif($request->header('x-forwarded-proto') || $request->header('x-sd-proxy')) {
            return false;
        } elseif($this->mode==='lan' &&
                 !preg_match('/^(127\.|10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[01])\.)/D',$ip)) return false;
        if($request->uri()!=='/duel' || ($origin!=='' && !in_array($origin,$this->origins,true))) {
            $this->audit('origin-denied',$ip);
            return false;
        }
        if(!$this->allow('connect:'.$ip,40,60) || ($this->active[$ip]??0)>=8) {
            $this->audit('connection-limit',$ip);
            return false;
        }
        $this->active[$ip]=($this->active[$ip]??0)+1;
        $p->ip=$ip;
        return true;
    }
    public function authenticate(TcpConnection $c,string $msg): bool
    {
        $p=$c->context;
        if(!isset($p->ip) || !$this->allow('auth:'.$p->ip,20,60)) return false;
        if($this->mode!=='relay') {
            if($msg!=='guest') return false;
            // Local guests are socket-bound and never receive reusable credentials.
            $id='guest:'.bin2hex(random_bytes(16));
        } else {
            if(!preg_match('/^auth ([A-F0-9]{12})$/D',$msg,$m)) return false;
            try {
                $player=$this->auth()->consumeWizard($m[1]);
                $id='relay:'.$player['id'];
                if(isset($this->players[$id])) return false;
                $p->session=$player['session'];
            } catch(Throwable $e) {
                if(!($e instanceof DomainException)) $this->sessions=null;
                $this->audit('pass-refused',$p->ip);
                return false;
            }
        }
        $p->identity=$id;
        $this->players[$id]=$c->id;
        return true;
    }
    public function attempt(object $p,string $action): bool
    {
        $limit=$action==='create'?6:12;
        $ok=$this->allow($action.':ip:'.$p->ip,$limit,60) &&
            $this->allow($action.':id:'.$p->identity,$limit,60);
        if(!$ok) $this->audit('room-limit',$p->ip);
        return $ok;
    }
    public function valid(object $p): bool
    {
        if(now()-$p->created>3600) return false;
        if(!isset($p->session)) return $this->mode!=='relay';
        try {
            $user=$this->auth()->profile($p->session);
            return $user && 'relay:'.$user['id']===$p->identity;
        } catch(Throwable $e) {
            $this->sessions=null;
            $this->audit('session-unavailable',$p->ip);
            return false;
        }
    }
    public function close(object $p): void
    {
        if(isset($p->identity)) unset($this->players[$p->identity]);
        if(isset($p->ip) && --$this->active[$p->ip]<=0) unset($this->active[$p->ip]);
    }
    public function sweep(): void
    {
        $t=time();
        foreach($this->buckets as $key=>$bucket) if($bucket[0]<=$t) unset($this->buckets[$key]);
    }
}
