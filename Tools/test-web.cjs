// End-to-end smoke test on the actual Unity player. Requires playwright-core and Chrome.
const {chromium}=require('playwright-core');
const fs=require('node:fs'),http=require('node:http'),path=require('node:path');
const assert=require('node:assert/strict');
const root=path.resolve('Build/Web');
const srv=http.createServer((req,res)=>{
  const file=path.resolve(root,'.'+(req.url==='/'?'/index.html':req.url));
  if(!file.startsWith(root+path.sep)||!fs.existsSync(file)||!fs.statSync(file).isFile())
    return res.writeHead(404).end();
  res.setHeader('Content-Type',({'.js':'application/javascript','.wasm':'application/wasm','.html':'text/html'})[path.extname(file)]||'application/octet-stream');
  fs.createReadStream(file).pipe(res);
});
let browser,guest,heartbeat;
async function wait(check,ms=9000) {
  const start=Date.now();
  while(!check()) {
    if(Date.now()-start>ms) throw Error('Timeout: '+check);
    await new Promise(r=>setTimeout(r,60));
  }
}
async function main() {
  await new Promise(r=>srv.listen(18782,'127.0.0.1',r));
  browser=await chromium.launch({channel:'chrome',headless:true,args:['--enable-unsafe-swiftshader','--disable-background-timer-throttling']});
  const page=await browser.newPage({viewport:{width:960,height:540}});
  const shot=async name=>page.screenshot({path:'Logs/'+name+'.png'});
  const press=async key=>{await page.keyboard.press(key,{delay:110});await page.waitForTimeout(160)};
  let code,frame,loaded=false;
  const errors=[],events=[],messages=[];
  page.on('pageerror',e=>errors.push(e.message));
  page.on('console',m=>{
    const line=m.text();
    if(/UnloadTime/.test(line)) loaded=true;
    if(/Exception|RuntimeError/.test(line)) errors.push(line.slice(0,240));
  });
  page.on('dialog',async d=>{errors.push(d.message());await d.dismiss()});
  page.on('websocket',ws=>{
    ws.on('framesent',e=>messages.push(e.payload.startsWith('auth ')?'auth [hidden]':e.payload));
    ws.on('framereceived',e=>{
      const p=JSON.parse(e.payload);
      if(p.type==='seat')code=p.code;
      if(p.type==='frame'){ frame=p;events.push(p); }
    });
  });
  try {
    await page.goto('http://127.0.0.1:'+srv.address().port+'/');
    await wait(()=>loaded,30000);
    await page.waitForTimeout(2700);
    await page.click('canvas'); await press('3');
    await press('Delete');
    const address=new URL(process.argv[2]).host;
    for(const char of address) await press(char);
    let peerHello='guest';
    if(process.argv.includes('--relay')){
      async function getPass(){
        const portal=await browser.newPage();
        await portal.goto('http://127.0.0.1:18680/wizard.html');
        await portal.click('#guest');
        await portal.click('#issue');
        await portal.waitForFunction(()=>document.querySelector('#pass').textContent.length===12);
        const pass=await portal.textContent('#pass');
        await portal.close();
        return pass;
      }
      const pass=await getPass();
      peerHello='auth '+await getPass();
      await page.bringToFront();
      await press('Tab'); await press('Tab');
      for(const char of pass.toLowerCase()) await press(char);
    }
    await shot('SpellLobby');
    await press('Enter');await wait(()=>code);
    guest=new WebSocket(process.argv[2]);
    guest.onopen=()=>{
      guest.send(peerHello);
      guest.send('join '+code);
      heartbeat=setInterval(()=>{if(guest.readyState===1)guest.send('c 0 0 0 0 0 0')},150);
    };
    await wait(()=>frame?.mode===2);
    await page.mouse.click(475,290,{button:'right',delay:120});
    await wait(()=>frame.players[0].pos.x>=377);
    const hand=frame.players[0].spells;
    const slot=hand.findIndex(n=>n<=3);
    await press(String(slot+1));
    await wait(()=>frame.players[0].selected===slot);
    await page.mouse.move(766,290);
    if(hand[slot]===0) await page.keyboard.down(String(slot+1)); else await page.mouse.down();
    await page.waitForTimeout(1450);
    await shot('SpellCast');
    if(hand[slot]===0) await page.keyboard.up(String(slot+1)); else await page.mouse.up();
    await wait(()=>events.some(f=>f.shots.length>0));
    if(hand[slot]===0) assert.ok(events.some(f=>f.players[0].charge>35));
    if(hand[slot]===1||hand[slot]===2) assert.ok(events.some(f=>f.shots.length>1));
    await press('3'); await wait(()=>frame.players[0].selected===2);
    await wait(()=>frame.portals.length);
    const p=frame.portals[0];
    await shot('SpellArena');
    await page.mouse.click(Math.round(p.x*1.25),Math.round(p.y*1.25),{button:'right',delay:110});
    await wait(()=>frame.players[0].spells[2]!==hand[2]);
    assert.deepEqual(frame.players[0].spells.slice(0,2),hand.slice(0,2));
    await shot('SpellPortal');
    assert.equal(errors.length,0,errors.join('\n'));
    console.log('PASS Unity Web mouse path, selection, casting and portal; spells',hand,'->',frame.players[0].spells,'frames',events.length);
  }catch(e){
    console.error(errors,messages.slice(-6));
    await shot('SpellFailure');
    throw e;
  }
}
module.exports=main().finally(async()=>{clearInterval(heartbeat);guest?.close();await browser?.close();srv.close()});
