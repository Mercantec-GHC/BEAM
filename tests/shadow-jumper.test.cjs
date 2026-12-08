const {test}=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const root=path.resolve(__dirname,'../src/BEAM.Web/wwwroot/games/shadow-jumper');
const level=JSON.parse(fs.readFileSync(path.join(root,'level.json')));
const physics=import('../src/BEAM.Web/wwwroot/games/shadow-jumper/physics.js');
test('imported tower preserves source tiles, outlines, sprite references and spawn',()=>{
    assert.equal(level.tiles.length,309);assert.equal(level.casters.length,5);
    assert.deepEqual(level.spawn,[-9.24,.7]);
    assert.equal(new Set(level.tiles.map(t=>`${t[0]},${t[1]}`)).size,309);
    for(const t of level.tiles) assert.ok(level.sprites[t[2]]);
});
test('player lands on original floor, jumps, cuts jump height, and cannot walk through walls',async()=>{
    const {makeWorld,step,DT}=await physics;
    const w=makeWorld(level);for(let i=0;i<240;i++)step(w,{});
    assert.ok(w.player.grounded);assert.ok(Math.abs(w.player.y-(-2.03+.875))<.001);
    const ground=w.player.y;step(w,{jump:true});assert.ok(w.player.vy>0);
    const initial=w.player.vy;step(w,{release:true});assert.ok(w.player.vy<initial*.5);
    for(let i=0;i<400;i++)step(w,{move:-1});
    assert.ok(w.player.x>=-9.61);assert.ok(w.player.y>=ground-.01);
    for(let i=0;i<120;i++)step(w,{move:1},DT);
    assert.ok(w.player.x>-8);
});
test('freeze captures geometry, stays fixed as player moves, then releases',async()=>{
    const {makeWorld,toggleShadows,projectShadows}=await physics;
    const w=makeWorld(level);
    assert.ok(projectShadows(w).length>20);
    assert.equal(toggleShadows(w),true);assert.equal(w.frozen,true);
    const frozen=JSON.stringify(w.shadows);w.player.x+=2;
    assert.equal(JSON.stringify(w.shadows),frozen);
    assert.notEqual(JSON.stringify(projectShadows(w)),frozen);
    toggleShadows(w);assert.equal(w.frozen,false);assert.equal(w.shadows.length,0);
});
test('solid shadow catches a falling player; releasing permits falling through',async()=>{
    const {makeWorld,rectangle,step}=await physics;
    const w=makeWorld(level);w.solids=[];w.player={x:0,y:4,vx:0,vy:0,grounded:false};
    w.frozen=true;w.shadows=[rectangle(-3,0,6,.2)];
    for(let i=0;i<240;i++)step(w,{});
    assert.ok(w.player.grounded);assert.ok(Math.abs(w.player.y-1.075)<.001);
    step(w,{freeze:true});for(let i=0;i<120;i++)step(w,{});
    assert.ok(w.player.y<0);
});
