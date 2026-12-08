import { makeWorld, projectShadows, step, DT } from './physics.js';
const canvas=document.querySelector('#game'), ctx=canvas.getContext('2d');
const menu=document.querySelector('#menu'), start=document.querySelector('#start'), status=document.querySelector('#status');
const freezeButton=document.querySelector('#freeze'), height=document.querySelector('#height'), hint=document.querySelector('#hint');
let level, world, running=false, camera=0, accumulator=0, previous=0, facing=1, best=0;
let width=0, heightPx=0, scale=1, wasJump=false, wasFreeze=false, wasStart=false;
let pendingJump=false, pendingFreeze=false, pendingRelease=false;
const keys=new Set(), touchKeys=new Set(), assets={};
try { best=Number(localStorage.getItem('shadow-jumper-best'))||0; } catch {}
function saveBest() { try { localStorage.setItem('shadow-jumper-best',String(best)); } catch {} }
function reset() {
    world=makeWorld(level); camera=world.player.y+2; accumulator=0;
    running=true; menu.hidden=true; canvas.focus();
    keys.clear(); touchKeys.clear(); wasJump=wasFreeze=false;
    pendingJump=pendingFreeze=pendingRelease=false;
}
function resize() {
    width=innerWidth; heightPx=innerHeight;
    const ratio=Math.min(devicePixelRatio||1,2);
    canvas.width=Math.round(width*ratio); canvas.height=Math.round(heightPx*ratio);
    ctx.setTransform(ratio,0,0,ratio,0,0);
    scale=Math.min(width/33,heightPx/19);
}
addEventListener('resize',resize); resize();
canvas.tabIndex=0;
const controls=['ArrowLeft','ArrowRight','ArrowUp','Space','KeyA','KeyD','KeyW','KeyZ','KeyX','KeyF','Enter','KeyR'];
addEventListener('keydown',e=>{
    if(!controls.includes(e.code)) return;
    e.preventDefault(); keys.add(e.code);
    if(!e.repeat && ['Space','ArrowUp','KeyW','KeyZ'].includes(e.code)) pendingJump=true;
    if(!e.repeat && ['KeyF','KeyX'].includes(e.code)) pendingFreeze=true;
    if(!e.repeat && level && (e.code==='KeyR' || (!running && e.code==='Enter'))) reset();
});
addEventListener('keyup',e=>{keys.delete(e.code);if(['Space','ArrowUp','KeyW','KeyZ'].includes(e.code))pendingRelease=true;});
function clearInput() { keys.clear(); touchKeys.clear(); wasJump=wasFreeze=false;pendingJump=pendingFreeze=pendingRelease=false; accumulator=0; previous=0; }
addEventListener('blur',clearInput);
document.addEventListener('visibilitychange',clearInput);
start.addEventListener('click',reset);
document.querySelector('#restart').addEventListener('click',()=>level&&reset());
freezeButton.addEventListener('pointerdown',()=>{touchKeys.add('KeyF');pendingFreeze=true;});
for(const name of ['pointerup','pointercancel','pointerleave']) freezeButton.addEventListener(name,()=>touchKeys.delete('KeyF'));
for(const button of document.querySelectorAll('[data-key]')) {
    button.addEventListener('pointerdown',e=>{ e.preventDefault(); button.setPointerCapture(e.pointerId); touchKeys.add(button.dataset.key);if(button.dataset.key==='KeyF')pendingFreeze=true;if(button.dataset.key==='Space')pendingJump=true; });
    for(const name of ['pointerup','pointercancel','lostpointercapture']) button.addEventListener(name,()=>{touchKeys.delete(button.dataset.key);if(button.dataset.key==='Space')pendingRelease=true;});
}
const down=(...codes)=>codes.some(k=>keys.has(k)||touchKeys.has(k));
function input() {
    const pad=[...(navigator.getGamepads?.()||[])].find(p=>p?.connected);
    const pressed=i=>!!pad?.buttons[i]?.pressed;
    const axis=pad?.axes[0]||0;
    const move=down('ArrowRight','KeyD')?1:down('ArrowLeft','KeyA')?-1:pressed(15)?1:pressed(14)?-1:Math.abs(axis)>.2?axis:0;
    const jump=down('Space','ArrowUp','KeyW','KeyZ')||pressed(0);
    const freeze=down('KeyF','KeyX')||pressed(2);
    const begin=pressed(9)||pressed(0);
    if(!running && level && begin && !wasStart) reset();
    wasStart=begin;
    return {move,jump,freeze};
}
const screenX=x=>width/2+(x-.89)*scale, screenY=y=>heightPx/2-(y-camera)*scale;
function polygon(points) {
    ctx.beginPath(); points.forEach(([x,y],i)=>i?ctx.lineTo(screenX(x),screenY(y)):ctx.moveTo(screenX(x),screenY(y))); ctx.closePath();
}
function draw() {
    ctx.fillStyle='#111721';ctx.fillRect(0,0,width,heightPx);
    if(!world) return;
    // The Unity scene repeats the tower background vertically at 38 world units.
    const bg=assets.tower, bw=40.96*scale, bh=38.34*scale;
    for(let i=-3;i<5;i++) {
        const top=screenY(1.282+(-1.282+i*38)+19.17);
        if(top<heightPx && top+bh>0) ctx.drawImage(bg,screenX(2)-bw/2,top,bw,bh);
    }
    ctx.fillStyle='#08101a66'; ctx.fillRect(0,0,width,heightPx);
    const light=ctx.createRadialGradient(screenX(world.player.x),screenY(world.player.y),0,screenX(world.player.x),screenY(world.player.y),scale*13);
    light.addColorStop(0,'#ffdea22b');light.addColorStop(1,'#080c1700');ctx.fillStyle=light;ctx.fillRect(0,0,width,heightPx);
    const shadows=world.frozen?world.shadows:projectShadows(world);
    // Fill a single path so adjoining shadow triangles do not accumulate opacity.
    ctx.beginPath();
    for(const poly of shadows) { poly.forEach(([x,y],i)=>i?ctx.lineTo(screenX(x),screenY(y)):ctx.moveTo(screenX(x),screenY(y)));ctx.closePath(); }
    ctx.fillStyle=world.frozen?'#335f77cc':'#050a1477';ctx.fill();
    if(world.frozen) { ctx.strokeStyle='#7edce966';ctx.lineWidth=1;ctx.stroke(); }
    ctx.imageSmoothingEnabled=false;
    for(const [x,y,index] of level.tiles) {
        const dx=screenX(x+level.offset[0]),dy=screenY(y+level.offset[1]+1);
        if(dy>heightPx || dy+scale<0) continue;
        const [sx,sy,sw,sh]=level.sprites[index];
        ctx.drawImage(assets.tiles,sx,assets.tiles.height-sy-sh,sw,sh,dx,dy,scale+.5,scale+.5);
    }
    const p=world.player;
    if(Math.abs(p.vx)>.15) facing=Math.sign(p.vx);
    ctx.save();ctx.translate(screenX(p.x),screenY(p.y));ctx.scale(facing,1);
    ctx.drawImage(assets.character,-scale*.5,-scale,scale,scale*2);ctx.restore();
    height.textContent=`${Math.max(0,Math.floor(p.y-level.spawn[1]))} m · Best ${Math.floor(Math.max(best,world.best))} m`;
    freezeButton.textContent=world.frozen?'F · Release shadows':'F · Freeze shadows';
    freezeButton.setAttribute('aria-pressed',String(world.frozen));
}
function frame(time) {
    const elapsed=previous?Math.min((time-previous)/1000,.05):0; previous=time;
    const state=input();
    if(running && !document.hidden) {
        accumulator+=elapsed;
        let first=true;
        while(accumulator>=DT) {
            const freeze=first&&(pendingFreeze||(state.freeze&&!wasFreeze));
            step(world,{move:state.move,jump:first&&(pendingJump||(state.jump&&!wasJump)),release:first&&(pendingRelease||(!state.jump&&wasJump)),freeze});
            if(first) pendingJump=pendingFreeze=pendingRelease=false;
            if(freeze) hint.textContent=world.frozen?'Shadows are solid. Climb them. Press F to release.':'Shadows released. Move and freeze from a new position.';
            accumulator-=DT;first=false;
        }
        if(!first) { wasJump=state.jump; wasFreeze=state.freeze; }
        camera+=(world.player.y+2-camera)*(1-Math.exp(-elapsed*5));
        if(world.best>best+1) { best=world.best;saveBest(); }
        if(world.player.y < -10 || Math.abs(world.player.x)>25) reset();
        if(world.player.y>=20.5) {
            best=Math.max(best,world.best);saveBest();running=false;menu.hidden=false;
            document.querySelector('.eyebrow').textContent='TOWER SUMMIT REACHED';
            start.textContent='Climb again';status.textContent=`Best height: ${Math.floor(best)} m`;
        }
    }
    draw();requestAnimationFrame(frame);
}
async function load() {
    try {
        const response=await fetch('level.json');if(!response.ok) throw new Error('Tower data unavailable');level=await response.json();
        await Promise.all(['tower','character','tiles'].map(name=>new Promise((resolve,reject)=>{
            const img=new Image();img.onload=()=>{assets[name]=img;resolve();};img.onerror=()=>reject(new Error(`Unable to load ${name}`));img.src=`assets/${name}.png`;
        })));
        world=makeWorld(level);camera=world.player.y+2;
        start.disabled=false;start.textContent='Play · Enter';status.textContent='Browser port · Original tower and artwork by Shadow-Jumper';
    } catch(error) { status.textContent=`${error.message}. Reload to retry.`; }
}
load();requestAnimationFrame(frame);
