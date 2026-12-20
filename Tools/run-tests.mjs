import {spawn} from 'node:child_process';
import {existsSync} from 'node:fs';
import {once} from 'node:events';
const php=process.env.PHP_CLI || (existsSync('Server/runtime/php.exe')?'Server/runtime/php.exe':'php');
const port=process.env.TEST_PORT || '18781';
const child=spawn(php,['-n','Server/server.php','start'],{
  env:{...process.env,SD_BIND:'127.0.0.1',SD_PORT:port,SD_MODE:'local',SD_PUBLIC_ORIGIN:'',SD_PROXY_KEY:'',
    SD_ORIGINS:'http://127.0.0.1:18782'},windowsHide:true,stdio:['ignore','pipe','inherit']
});
try {
  await new Promise((resolve,reject)=>{
    const timeout=setTimeout(()=>reject(Error('Server startup timed out')),9000);
    child.on('error',reject);
    child.on('exit',()=>{ clearTimeout(timeout); reject(Error('PHP exited')); });
    child.stdout.on('data',d=>{ if(d.toString().includes('SD wizard ready')) {clearTimeout(timeout);resolve(true);} });
  });
  const web=process.argv.includes('--web');
  process.argv[2]='ws://127.0.0.1:'+port+'/duel';
  if(web) await (await import('./test-web.cjs')).default;
  else await import('./test-network.mjs');
} finally {
  if(child.exitCode===null && child.pid){ child.kill(); await once(child,'exit'); }
}
