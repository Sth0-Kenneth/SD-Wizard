'use strict';
const el=id=>document.getElementById(id);
let timeout;
function clearPass(){
  clearTimeout(timeout);
  el('pass').textContent=el('expiry').textContent='';
}
async function api(action,body={}){
  clearPass();
  el('status').textContent='';
  const buttons=document.querySelectorAll('button');
  buttons.forEach(b=>b.disabled=true);
  try {
    const res=await fetch('/api/'+action,action==='me'?{cache:'no-store'}:{
      method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)
    });
    if(res.status===401) show(null);
    if(!res.ok){el('status').textContent=res.status===429?'Please wait before trying again.':'Request failed. Check your account details or sign in again.';return;}
    const data=await res.json();
    if(data.pass){
      el('pass').textContent=data.pass;
      el('expiry').textContent='Valid for 90 seconds and one connection.';
      timeout=setTimeout(clearPass,90000);
    }else show(data.player);
  } catch {el('status').textContent='Server unavailable.';}
  finally {buttons.forEach(b=>b.disabled=false);el('password').value='';}
}
function show(player){
  el('login').hidden=!!player;
  el('account').hidden=!player;
  el('name').textContent=player?'Signed in as '+player.name:'';
}
function signIn(action){
  if(!el('login').reportValidity())return;
  const name=action==='register'?prompt('Choose your player name (up to 20 characters)'):'';
  if(name!==null)api(action,{name,email:el('email').value,password:el('password').value});
}
el('login').onsubmit=e=>{e.preventDefault();signIn('login');};
el('register').onclick=()=>signIn('register');
el('guest').onclick=()=>api('guest',{name:'Guest'});
el('issue').onclick=()=>api('wizard-pass');
el('logout').onclick=()=>api('logout');
window.addEventListener('pagehide',clearPass);
api('me');
