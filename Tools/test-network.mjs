// Node 22+ integration test. Start Server/server.php on loopback first.
import assert from 'node:assert/strict';
const url=process.argv[2]||'ws://127.0.0.1:8787/duel';
const clients=[];
function open(message){
  const socket=new WebSocket(url);
  clients.push(socket);
  const peer={socket,order:'c 0 0 0 0 0 0',frames:[],events:[]};
  socket.onopen=()=>socket.send('guest');
  socket.onmessage=({data})=>{
    const p=JSON.parse(data);
    if(p.type==='authenticated'){socket.send(message);return;}
    if(p.type==='frame') peer.frames.push(p);
    else peer.events.push(p);
  };
  socket.onerror=e=>console.error(e.error||e.message);
  return peer;
}
const wait=async (check,ms=5000)=>{
  const start=Date.now();
  while(!check()){
    if(Date.now()-start>ms)throw Error('Timed out: '+check);
    await new Promise(r=>setTimeout(r,20));
  }
};
try {
  const a=open('create');
  await wait(()=>a.events.length>0);
  const seat=a.events[0];
  assert.equal(seat.seat,0);
  assert.match(seat.code,/^[A-Z2-9]{6}$/);
  const b=open('join '+seat.code);
  await wait(()=>b.events.length>0);
  assert.equal(b.events[0].seat,1);
  const late=open('join '+seat.code);
  await wait(()=>late.events.length>0);
  assert.equal(late.events[0].error,'room');
  const tick=setInterval(()=>{
    for(const p of [a,b]) if(p.socket.readyState===1)p.socket.send(p.order);
  },100);
  tick.unref();
  await wait(()=>a.frames.some(f=>f.mode===2));
  for (const p of a.frames.at(-1).players) assert.equal(new Set(p.spells).size,3);
  a.socket.send('c 0 2 550 232 537 232');
  b.socket.send('c 0 3 155 232 600 232');
  await wait(()=>a.frames.at(-1).players[0].pos.x===537 && b.frames.at(-1).players[1].pos.x===600);
  assert.deepEqual(b.frames.at(-1).players.map(w=>w.selected),[1,2]);
  await wait(()=>a.frames.at(-1).portals.length>0,8000);
  const [portal]=a.frames.at(-1).portals;
  const old=a.frames.at(-1).players[0].spells;
  a.socket.send('c 0 2 600 232 '+portal.x+' '+portal.y);
  await wait(()=>!old.includes(a.frames.at(-1).players[0].spells[1]));
  let prev=-1;
  const play=setInterval(()=>{
    const frame=a.frames.at(-1);
    if(frame.mode!==2) return;
    const [me,other]=frame.players;
    if(prev!==frame.round) {
      a.socket.send('c 0 0 0 0 537 232');
      b.socket.send('c 0 0 0 0 600 232');
      prev=frame.round;
    }
    if(other.pos.x-me.pos.x>95 && frame.ticks%10<4) a.socket.send('c 0 0 0 0 620 232');
    const slot=me.spells.includes(0)?me.spells.indexOf(0):me.spells.findIndex(k=>k<4);
    const mask=(frame.ticks%64<44)?(me.spells[slot]===0?((slot+1)<<8):128):0;
    a.order='c '+mask+' '+(slot+1)+' '+Math.floor(other.pos.x)+' '+Math.floor(other.pos.y)+' 0 0';
  },50);
  play.unref();
  await wait(()=>a.frames.some(f=>f.mode===5),48000);
  clearInterval(play); a.order='c 0 0 0 0 0 0';
  await wait(()=>b.frames.some(f=>f.mode===5));
  assert.deepEqual(a.frames.find(f=>f.mode===5).score,[2,0]);
  assert.deepEqual(a.frames.slice(0,100),b.frames.slice(0,100));
  a.socket.send('again'); b.socket.send('again');
  await wait(()=>a.frames.at(-1).mode===1 && b.frames.at(-1).mode===1);
  assert.deepEqual(a.frames.at(-1).score,[0,0]);
  b.socket.close();
  await wait(()=>a.events.some(e=>e.error==='left'));
  clearInterval(tick);
  console.log('PASS rooms, full room rejection, identical frames, movement, selection, reroll, scoring, rematch and leave.');
}finally{for(const c of clients)c.close();}
