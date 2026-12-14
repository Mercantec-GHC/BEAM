// Unity world coordinates (Y up). Fixed-step simulation is independent of rendering.
export const DT = 1 / 120;
export function rectangle(x, y, w, h) { return [[x,y],[x+w,y],[x+w,y+h],[x,y+h]]; }
const cross = (a,b) => a[0]*b[1]-a[1]*b[0];
const sub = (a,b) => [a[0]-b[0],a[1]-b[1]];
export function bounds(poly) {
    return { left:Math.min(...poly.map(p=>p[0])), right:Math.max(...poly.map(p=>p[0])),
        bottom:Math.min(...poly.map(p=>p[1])), top:Math.max(...poly.map(p=>p[1])) };
}
// SAT returns the minimum displacement that takes the player out of a convex solid.
export function penetration(player, polygon) {
    const b = bounds(polygon), hw=.5, hh=.875;
    if(player.x+hw<=b.left || player.x-hw>=b.right || player.y+hh<=b.bottom || player.y-hh>=b.top) return null;
    const axes = [[1,0],[0,1]];
    for(let i=0;i<polygon.length;i++) {
        const e=sub(polygon[(i+1)%polygon.length],polygon[i]), length=Math.hypot(...e);
        if(length>1e-6) axes.push([-e[1]/length,e[0]/length]);
    }
    let best=null, depth=Infinity;
    for(const n of axes) {
        const values=polygon.map(p=>p[0]*n[0]+p[1]*n[1]);
        const center=player.x*n[0]+player.y*n[1], radius=hw*Math.abs(n[0])+hh*Math.abs(n[1]);
        const lo=Math.min(...values), hi=Math.max(...values);
        if(center+radius<=lo || center-radius>=hi) return null;
        const negative=lo-center-radius, positive=hi-center+radius;
        const d=Math.abs(negative)<Math.abs(positive)?negative:positive;
        if(Math.abs(d)<depth) { depth=Math.abs(d); best=[n[0]*d,n[1]*d]; }
    }
    return best;
}
export function makeWorld(level) {
    // Merge consecutive tiles in a row to avoid collisions at internal tile seams.
    const rows = new Map();
    for(const [x,y] of level.tiles) { if(!rows.has(y)) rows.set(y,[]); rows.get(y).push(x); }
    const solids=[];
    for(const [y,xs] of rows) {
        xs.sort((a,b)=>a-b); let start=xs[0], end=start;
        for(const x of [...xs.slice(1),Infinity]) {
            if(x===end+1) { end=x; continue; }
            solids.push(rectangle(start+level.offset[0],y+level.offset[1],end-start+1,1)); start=end=x;
        }
    }
    return { level, solids, player:{x:level.spawn[0],y:level.spawn[1],vx:0,vy:0,grounded:false}, frozen:false, shadows:[], best:0 };
}
export function projectShadows(world) {
    const origin=[world.player.x,world.player.y], length=world.level.physics.shadowLength;
    const edges=world.level.casters.flatMap(poly=>poly.map((a,i)=>[a,poly[(i+1)%poly.length]]));
    function project(vertex) {
        const v=sub(vertex,origin), size=Math.hypot(...v)||1, dir=v.map(n=>n/size);
        let distance=length;
        // Raycast beyond the casting vertex, stopping at the first ground edge.
        const start=[vertex[0]+dir[0]*.002,vertex[1]+dir[1]*.002];
        if(world.solids.some(poly=>{const b=bounds(poly);return start[0]>b.left+.0001 && start[0]<b.right-.0001 && start[1]>b.bottom+.0001 && start[1]<b.top-.0001;})) return vertex;
        for(const [a,b] of edges) {
            const edge=sub(b,a), den=cross(dir,edge); if(Math.abs(den)<1e-7) continue;
            const delta=sub(a,start), t=cross(delta,edge)/den, u=cross(delta,dir)/den;
            if(t>.003 && u>=0 && u<=1) distance=Math.min(distance,t);
        }
        return [vertex[0]+dir[0]*distance,vertex[1]+dir[1]*distance];
    }
    const result=[];
    for(const [a,b] of edges) {
        const c=project(b),d=project(a);
        // Two triangles remain convex even where projected rays meet a wall.
        for(const triangle of [[a,b,c],[a,c,d]])
            if(Math.abs(cross(sub(triangle[1],triangle[0]),sub(triangle[2],triangle[0])))>.005) result.push(triangle);
    }
    return result;
}
export function toggleShadows(world) {
    if(world.frozen) { world.frozen=false; world.shadows=[]; return true; }
    const shadows=projectShadows(world);
    // Avoid trapping the player inside a newly solid shadow.
    if(shadows.some(p=>{const d=penetration(world.player,p);return d && Math.hypot(...d)>.002;})) return false;
    world.shadows=shadows; world.frozen=true; return true;
}
export function step(world, input, dt=DT) {
    const p=world.player, cfg=world.level.physics;
    if(input.freeze) toggleShadows(world);
    const target=Math.max(-1,Math.min(1,input.move||0))*cfg.maxSpeed;
    const rate=target?cfg.acceleration:cfg.deceleration;
    p.vx+=(target-p.vx)*Math.min(1,rate*dt);
    if(input.jump && p.grounded) { p.vy=cfg.jumpForce; p.grounded=false; }
    if(input.release && p.vy>0) p.vy*=cfg.jumpCutMultiplier;
    p.vy-=9.81*(p.vy<0?cfg.fallGravityMultiplier:1)*dt;
    const solids=world.frozen?[...world.solids,...world.shadows]:world.solids;
    // Resolve each axis separately so a grounded player can cross tile boundaries.
    p.x+=p.vx*dt;
    for(let pass=0;pass<3;pass++) for(const solid of solids) {
        const d=penetration(p,solid); if(!d) continue;
        p.x+=d[0]; p.y+=d[1];
        if(Math.abs(d[0])>Math.abs(d[1])) p.vx=0;
    }
    p.y+=p.vy*dt; p.grounded=false;
    for(let pass=0;pass<3;pass++) for(const solid of solids) {
        const d=penetration(p,solid); if(!d) continue;
        p.x+=d[0]; p.y+=d[1];
        if(d[1]>0 && p.vy<=0) p.grounded=true;
        if(d[1]*p.vy<0) p.vy=0;
    }
    world.best=Math.max(world.best,p.y-world.level.spawn[1]);
    return p;
}
