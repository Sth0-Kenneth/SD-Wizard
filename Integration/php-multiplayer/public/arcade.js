'use strict';
const $ = id => document.getElementById(id);
const names = {lines:'Tic-Tac-Toe',summit:'Summit Duel',ring:'Neon Ring'};
const other = new URL('/', location.href);
other.hostname = location.hostname === 'localhost' ? '127.0.0.1' : 'localhost';
$('second').href = other.href;
const invite = location.hash.slice(1).toUpperCase();
let joinCode = /^[0-9A-F]{6}$/.test(invite) ? invite : '';
let ws, ready=false, retry=500, timer, stopped=false, pingAt=0, lastSeen=0;
let room=null, selected=null, waiting=false, ended=false, arena=null;
let playerId=null;
const buttons = document.querySelectorAll('[data-game], #join button');
function el(tag,text,cls) {
  const node=document.createElement(tag);
  node.textContent=text;
  if(cls) node.className=cls;
  return node;
}
function button(text,action,cls) {
  const node=el('button',text,cls);
  node.onclick=action;
  return node;
}
function notice(text='') {
  $('notice').textContent=text;
  $('notice').hidden=!text;
}
function status(text,online=false) {
  ready=online;
  $('status').querySelector('span').textContent=text;
  $('status').classList.toggle('live',online);
  $('status').disabled=!online;
  buttons.forEach(b=>b.disabled=!online);
}
async function api(route,body) {
  const res=await fetch('/api/'+route,{signal:AbortSignal.timeout(5000),...(body ? {
    method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)
  }:{})});
  const data=await res.json();
  if(!res.ok) throw new Error((data.error||'Service unavailable').replaceAll('_',' '));
  return data;
}
function send(type,fields={}) {
  if(ws?.readyState===1 && ready) ws.send(JSON.stringify({type,...fields}));
}
function reconnect() {
  if(stopped) return;
  stopArena();
  status('Retrying');
  notice('Waiting for the game server. This page will reconnect automatically.');
  clearTimeout(timer);
  timer=setTimeout(connect,retry);
  retry=Math.min(8000,retry*2);
}
async function connect() {
  try {
    const health=await api('health');
    if(health.database!=='connected') throw Error();
    let {player}=await api('me');
    if(!player) {
      if(localStorage.signedOut) {
        status('Sign in');
        if(!$('auth').open) $('auth').showModal();
        return;
      }
      await api('guest',{name:'Player '+Math.floor(1000+Math.random()*9000)});
    }
    const {ticket}=await api('socket-ticket',{});
    const socket=ws=new WebSocket((location.protocol==='https:'?'wss://':'ws://')+location.host+'/ws');
    socket.onopen=()=>socket.send(JSON.stringify({type:'authenticate',ticket}));
    socket.onclose=()=>{if(ws===socket) reconnect()};
    socket.onmessage=e=>{
      if(ws!==socket) return;
      lastSeen=Date.now();
      receive(JSON.parse(e.data));
    };
    setTimeout(()=>{if(ws===socket && !ready) socket.close()},9000);
  } catch {reconnect()}
}
function receive(m) {
  switch(m.type) {
    case 'authenticated':
      playerId=m.id;
      retry=500;
      waiting=false;
      $('handle').textContent=$('who').textContent=m.name;
      $('avatar').textContent=m.name[0];
      status('Connected',true);
      notice();
      if(sessionStorage.pendingTurn) {
        const pending=JSON.parse(sessionStorage.pendingTurn);
        if(pending.player===playerId) send('game.action',pending.action);
        else delete sessionStorage.pendingTurn;
      }
      break;
    case 'action.accepted':
      if(sessionStorage.pendingTurn && JSON.parse(sessionStorage.pendingTurn).action.requestId===m.requestId)
        delete sessionStorage.pendingTurn;
      break;
    case 'pong': status(Math.round(performance.now()-pingAt)+' ms',true); break;
    case 'heartbeat': send('heartbeat.ack'); break;
    case 'replaced':
      stopped=true;
      stopArena();
      status('Paused');
      notice('Your player is active in another tab. Reload to take over, or open player 2 below.');
      break;
    case 'lobby':
      renderRooms(m);
      if(!ended) showLobby();
      if(joinCode) {
        const code=joinCode;
        joinCode='';
        history.replaceState(null,'','/');
        send('room.join',{code});
      }
      break;
    case 'room':
      if(joinCode) {joinCode='';history.replaceState(null,'','/')}
      if(m.version!==room?.version || m.matchId!==room?.matchId) selected=null;
      room=m;
      waiting=false;
      renderRoom();
      break;
    case 'error':
      waiting=false;
      if(!['not_authenticated','invalid_ticket','save_failed'].includes(m.code)) delete sessionStorage.pendingTurn;
      if(['invalid_ticket','not_authenticated'].includes(m.code)) ws.close();
      else notice(({room_full:'That room is full. Pick another open room.',room_not_found:'Room not found. Check the code or choose another room.',
        stale_state:'The board changed. Your view has been refreshed.',save_failed:'Could not confirm the move. Reconnecting to check the saved game.'})[m.code]||m.code.replaceAll('_',' '));
      if(m.code==='save_failed') ws.close();
  }
}
setInterval(()=>{if(ready && Date.now()-lastSeen>55000) ws.close()},5000);
window.addEventListener('online',()=>{if(!ready && !stopped && timer){clearTimeout(timer);timer=setTimeout(connect,100)}});
$('status').onclick=()=>{pingAt=performance.now();send('ping')};
document.querySelectorAll('[data-game]').forEach(b=>b.onclick=()=>{
  notice();send('room.create',{game:b.dataset.game});
});
$('join').onsubmit=e=>{
  e.preventDefault();notice();
  send('room.join',{code:e.target.querySelector('input').value.trim().toUpperCase()});
};
function showLobby() {
  stopArena();
  ended=false;
  room=null;
  selected=null;
  $('play').hidden=true;
  $('lobby').hidden=false;
  $('second').href=other.href;
  $('join').reset();
}
function renderRooms({online,rooms}) {
  $('online').textContent=online+' player'+(online===1?'':'s')+' online';
  $('count').textContent=rooms.length;
  $('rooms').replaceChildren();
  if(!rooms.length) {
    const row=el('div','','row empty');
    const img=new Image();
    img.src='/relay.svg';img.alt='';
    row.append(img,el('span','No open rooms yet. Create one above or wait here for a player.'));
    $('rooms').append(row);
  }
  for(const r of rooms) {
    const row=el('div','','row');
    row.append(el('b',names[r.game]),el('span',r.host+' · '+r.code),
      button('Join →',()=>{notice();send('room.join',{code:r.code})}));
    $('rooms').append(row);
  }
}
$('leave').onclick=()=>{
  if(ended) showLobby();
  else if(!room?.state || confirm('Forfeit this match? Your opponent will win.')) send('room.leave');
};
function renderRoom() {
  const {game,code,seat,state,players,away}=room;
  const finished=state && state.winner!==null;
  if(game==='ring' && arena && !finished && !away.length && !arena.paused) {
    arena.update(state);
    return;
  }
  $('lobby').hidden=true;
  $('play').hidden=false;
  $('second').href=other.href+(state?'':'#'+code);
  $('leave').textContent=finished?'← Back to lobby':state?'← Forfeit match':'← Leave room';
  $('title').textContent=names[game];
  $('tag').textContent=state?'MATCH #'+room.matchId:'ROOM · '+code;
  $('seats').replaceChildren();
  for(let i=0;i<2;i++) {
    const p=players[i];
    const box=el('div','','seat');
    const label=game==='lines'?['X','O'][i]:'P'+(i+1);
    box.append(el('b',label),document.createTextNode(p?p.name+(i===seat?' (you)':''):'Open seat'));
    if(p) box.append(el('span',away.includes(p.id)?'Reconnecting…':state?(game==='ring'?state.fighters[i].hp+' HP':i===0?'Orange':'Mint'):room.ready[i]?'Ready':'Not ready'));
    $('seats').append(box);
  }
  const controls=$('controls'),board=$('board');
  controls.replaceChildren();board.replaceChildren();
  board.className=game;
  $('help').textContent='';
  if(!state) {
    $('turn').textContent=players.length<2?'Waiting for player 2…':room.ready.every(Boolean)?(seat?'Waiting for the host to start':'Both players are ready'):'Ready to play?';
    controls.append(button(room.ready[seat]?'Cancel ready':'Ready up',()=>send('room.ready')));
    if(!seat && room.ready.length===2 && room.ready.every(Boolean) && !away.length)
      controls.append(button('Start match',()=>send('match.start')));
    if(players.length===1) {
      controls.append(button('Open player 2 ↗',()=>window.open($('second').href,'_blank','noopener'),'sub'));
      $('help').textContent='Open player 2 on this computer, or enter '+code+' in a private browser window. Both players must ready up.';
    }
    return;
  }
  if(finished) {
    ended=true;
    stopArena();
    $('turn').textContent=state.winner===-1?'Draw!':state.winner===seat?'You win!':'You lost this round';
    controls.append(button('Back to lobby',showLobby));
  } else $('turn').textContent=state.turn===seat?'Your turn':players[1-seat].name+'’s turn';
  if(game==='ring') {
    stopArena();
    if(!finished) {
      $('turn').textContent=away.length?'Paused · waiting for reconnect':'Fight!';
      if(!away.length) arena=startArena(state);
      $('help').textContent='Move with WASD or arrows. Hold Space to strike at close range. First to five hits wins.';
    }
  } else if(game==='lines') {
    state.board.forEach((mark,i)=>{
      const b=button(mark===null?'':mark?'O':'X',()=>act({action:'place',cell:i}),mark===null?'':mark?'b':'a');
      b.setAttribute('aria-label','Cell '+(i+1)+(mark===null?'':' '+b.textContent));
      b.disabled=finished || mark!==null || state.turn!==seat;
      if(state.line?.includes(i)) b.classList.add('win');
      board.append(b);
    });
  } else {
    const active=state.units[selected];
    for(let cell=0;cell<36;cell++) {
      const id=state.units.findIndex(u=>u.hp && u.cell===cell);
      const unit=state.units[id];
      const move=active?.moves.includes(cell),attack=active?.targets.includes(cell);
      const rock=state.rocks.includes(cell);
      const b=button(rock?'▲':unit?'◆':move?'·':'',()=>{
        if(move||attack) act({action:move?'move':'attack',unit:selected,cell});
        else {selected=selected===id?null:id;renderRoom()}
      },rock?'rock':unit?unit.owner?'b':'a':move?'move':'');
      if(unit) b.append(el('em','♥'.repeat(unit.hp)));
      b.setAttribute('aria-label','Tile '+cell+(unit?' player '+(unit.owner+1):''));
      if(attack) b.classList.add('target');
      if(id===selected) b.classList.add('selected');
      b.disabled=finished || state.turn!==seat || !(move || attack || unit?.owner===seat);
      board.append(b);
    }
    if(!finished) {
      if(state.turn===seat) controls.append(button('End turn',()=>act({action:'end'})));
      $('help').textContent='Select a unit. Move up to 3 tiles on green or attack a red target within 2 tiles. Each unit can do both once per turn. Defeat both rivals to win.';
    }
  }
}
function act(payload) {
  if(waiting || !ready) return;
  waiting=true;
  notice();
  const action={matchId:room.matchId,expectedVersion:room.version,requestId:crypto.randomUUID(),payload};
  sessionStorage.pendingTurn=JSON.stringify({player:playerId,action});
  send('game.action',action);
}
function stopArena() {
  arena?.stop();arena=null;
}
function startArena(initial) {
  const canvas=document.createElement('canvas');
  canvas.width=600;canvas.height=320;
  $('board').append(canvas);
  const ctx=canvas.getContext('2d');
  const keys=new Set(),seat=room.seat;
  const bindings={ArrowUp:'up',KeyW:'up',ArrowDown:'down',KeyS:'down',ArrowLeft:'left',KeyA:'left',ArrowRight:'right',KeyD:'right',Space:'hit'};
  let seq=Math.max(0,initial.fighters[seat].seq),frame,world=initial,shown=structuredClone(initial.fighters),time=performance.now();
  function input() {
    const payload={seq:++seq,dx:+keys.has('right')-keys.has('left'),dy:+keys.has('down')-keys.has('up'),attack:keys.has('hit')};
    send('game.action',{matchId:room.matchId,payload});
  }
  function key(e) {
    if(!bindings[e.code] || e.repeat || $('auth').open) return;
    e.preventDefault();
    if(e.type==='keydown') keys.add(bindings[e.code]);else keys.delete(bindings[e.code]);
    input();
  }
  function reset(){keys.clear();input()}
  window.addEventListener('keydown',key);window.addEventListener('keyup',key);window.addEventListener('blur',reset);
  for(const [label,dir] of [['←','left'],['↑','up'],['↓','down'],['→','right'],['Hit','hit']]) {
    const b=button(label,()=>{},'pad');
    b.onpointerdown=e=>{b.setPointerCapture(e.pointerId);keys.add(dir);input()};
    b.onlostpointercapture=()=>{keys.delete(dir);input()};
    $('controls').append(b);
  }
  const repeat=setInterval(input,100);
  function draw(now) {
    const dt=Math.min(.05,(now-time)/1000);time=now;
    ctx.fillStyle='#211b39';ctx.fillRect(0,0,600,320);
    ctx.fillStyle='#362958';
    for(let x=0;x<600;x+=40) ctx.fillRect(x,0,1,320);
    for(let y=0;y<320;y+=40) ctx.fillRect(0,y,600,1);
    for(const [i,f] of world.fighters.entries()) {
      const p=shown[i],color=i?'#85e7d4':'#ffb77f';
      const dx=+keys.has('right')-keys.has('left'),dy=+keys.has('down')-keys.has('up');
      const lead=i===seat?Math.min(18,Math.max(0,seq-f.seq)*9)/Math.max(1,Math.hypot(dx,dy)):0;
      p.x+=(Math.max(22,Math.min(578,f.x+dx*lead))-p.x)*Math.min(1,dt*16);
      p.y+=(Math.max(22,Math.min(298,f.y+dy*lead))-p.y)*Math.min(1,dt*16);
      ctx.fillStyle=color;
      if(f.cool>=7) {
        ctx.strokeStyle=color;ctx.lineWidth=4;
        ctx.beginPath();ctx.arc(p.x,p.y,82-(f.cool-7)*12,0,Math.PI*2);ctx.stroke();
      }
      const x=Math.round(p.x),y=Math.round(p.y);
      ctx.fillRect(x-20,y-14,40,30);ctx.fillRect(x-15,y-20,30,40);
      ctx.fillStyle='#141221';ctx.fillRect(x-14,y-9,28,14);
      ctx.fillStyle='#fff';ctx.fillRect(x-9,y-6,4,8);ctx.fillRect(x+5,y-6,4,8);
      if(i===seat){ctx.strokeStyle='#fff';ctx.lineWidth=2;ctx.strokeRect(x-24,y-24,48,48)}
    }
    frame=requestAnimationFrame(draw);
  }
  draw(time);
  return {update(s){world=s;s.fighters.forEach((f,i)=>$('seats').children[i].querySelector('span').textContent=f.hp+' HP')},
    stop(){clearInterval(repeat);cancelAnimationFrame(frame);window.removeEventListener('keydown',key);window.removeEventListener('keyup',key);window.removeEventListener('blur',reset)}};
}
$('profile').onclick=()=>{
  if(room && !ended) return notice('Leave your room before switching players.');
  $('auth').showModal();
};
$('close').onclick=()=>$('auth').close();
const form=$('account'),fields=form.elements;
fields.mode.onchange=()=>{
  const mode=fields.mode.value;
  for(const field of ['email','name','password']) {
    const show=field==='name'?mode!=='login':mode!=='guest';
    fields[field].hidden=!show;fields[field].required=show;
  }
  fields.password.autocomplete=mode==='login'?'current-password':'new-password';
};
form.onsubmit=async e=>{
  e.preventDefault();
  try {
    const {mode,...body}=Object.fromEntries(new FormData(form));
    await api(mode,body);
    delete localStorage.signedOut;
    location.reload();
  } catch(err){$('error').textContent=err.message}
};
$('logout').onclick=async()=>{
  try {await api('logout',{});localStorage.signedOut='1';location.reload()}
  catch(err){$('error').textContent=err.message}
};
connect();
