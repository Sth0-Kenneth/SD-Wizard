// Requires an isolated Pixel Relay fixture. Uses disposable users only.
import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
const secure=process.argv.includes('--tls');
const origin=secure?'https://localhost:19443':'http://127.0.0.1:18680';
const url=secure?'wss://localhost:19443/duel':'ws://127.0.0.1:18687/duel';
const clients=[];
function account(){
  let cookie='';
  return async(route,body={},status=200)=>{
    const response=await fetch(origin+'/api/'+route,{method:'POST',headers:{origin,cookie,'content-type':'application/json'},body:JSON.stringify(body)});
    assert.equal(response.status,status,route+' returned '+response.status);
    const value=response.headers.get('set-cookie');
    if(value){
      assert.match(value,/HttpOnly/i);
      if(secure) assert.match(value,/; secure/i);
      assert.match(value,/SameSite=Strict/i);
      cookie=value.split(';')[0];
    }
    return response.json();
  }
}
async function socket(cmd,type='authenticated'){
  const s=new WebSocket(url);
  const events=[];
  clients.push(s);
  s.onmessage=e=>events.push(JSON.parse(e.data));
  s.onopen=()=>s.send(cmd);
  const wait=async kind=>{
    for(let n=0;n<120;n++){
      const found=events.find(p=>p.type===kind);
      if(found)return found;
      await new Promise(r=>setTimeout(r,50));
    }
    throw Error('Missing '+kind+' / received '+events.map(p=>p.type).slice(0,4));
  };
  const first=await wait(type);
  return {s,wait,first};
}
try{
  const a=account(), b=account();
  const id=randomBytes(8).toString('hex');
  const credentials={email:id+'@example.invalid',name:'Tester',password:randomBytes(18).toString('hex')};
  const registered=await a('register',credentials);
  await a('logout');
  const login=await a('login',credentials);
  assert.equal(login.player.id,registered.player.id);
  await b('guest',{name:'Guest'});
  const passA=(await a('wizard-pass')).pass;
  const passB=(await b('wizard-pass')).pass;
  assert.equal((await socket('create','error')).first.error,'auth');
  assert.equal((await socket('guest','error')).first.error,'auth');
  const host=await socket('auth '+passA);
  assert.equal((await socket('auth '+passA,'error')).first.error,'auth');
  const peer=await socket('auth '+passB);
  host.s.send('create');
  peer.s.send('join '+(await host.wait('seat')).code);
  assert.equal((await peer.wait('seat')).seat,1);
  await host.wait('frame');
  await peer.wait('frame');
  const stale=(await a('wizard-pass')).pass;
  await a('logout');
  assert.equal((await host.wait('error')).error,'expired');
  assert.equal((await peer.wait('error')).error,'left');
  assert.equal((await socket('auth '+stale,'error')).first.error,'auth');
  await a('wizard-pass',{},401);
  console.log('PASS account login, guest, single use, room, logout, live revocation and stale ticket rejection');
} finally { for(const s of clients)s.close(); }
