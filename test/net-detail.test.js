import assert from 'node:assert/strict';
import test from 'node:test';
import {geometry,COURT} from '../public/court/geometry.mjs';
import {netDetails,NET_MATERIALS,fabricPixels} from '../public/court/net-detail.mjs';
import {courtPrimitives} from '../public/court/software-renderer.mjs';

test('net preserves legal dimensions for both height profiles, real mesh cell pitch',()=>{
 for(const category of ['men','women']){
  const d=geometry(category),n=d.net,m=netDetails(d,COURT);
  const v=m.rods.filter(r=>r.kind==='mesh-v'),h=m.rods.filter(r=>r.kind==='mesh-h');
  assert.equal(v.length,86);assert.equal(h.length,11);assert.equal(m.knots.length,946);
  assert.equal(v[0].a[0],n.minX);assert.equal(v.at(-1).a[0],n.maxX);
  assert.ok(v.every(r=>r.a[1]===n.bottom&&r.b[1]===n.top&&r.r===.002));
  for(let i=1;i<v.length;i++)assert.ok(Math.abs(v[i].a[0]-v[i-1].a[0]-.10)<1e-9);
  const tape=m.boxes.filter(b=>b.kind==='tape');assert.equal(tape.length,2);
  assert.ok(Math.abs(tape[0].y+tape[0].h/2-n.top)<1e-10);
  assert.ok(Math.abs(tape[1].y-tape[1].h/2-n.bottom)<1e-10);
  assert.equal(m.rods.filter(r=>r.kind==='antenna-stripe').length,16);
  assert.ok(m.rods.filter(r=>r.kind==='antenna-stripe').every(r=>Math.abs(r.a[0])===4));
 }
});
test('two symmetric metal uprights are outside court with safety covers, straps and adjustment hardware',()=>{
 const g=geometry(),m=netDetails(g,COURT);
 const posts=m.rods.filter(r=>r.kind==='post');assert.deepEqual(posts.map(r=>r.a[0]),[-5,5]);
 assert.ok(posts.every(r=>r.a[1]===0&&r.b[1]===2.55));
 for(const kind of ['pad','cap','base-collar','winch-drum','winch-crank','crank-grip'])assert.equal(m.rods.filter(r=>r.kind===kind).length,2,kind);
 for(const kind of ['pad-strap','tension','turnbuckle','adjust-collar'])assert.equal(m.rods.filter(r=>r.kind===kind).length,4,kind);
 assert.equal(m.boxes.filter(b=>b.kind==='winch-body').length,2);
 assert.ok(m.boxes.filter(b=>b.kind==='winch-body').every(b=>Math.abs(b.x)>5));
 assert.ok(m.rods.filter(r=>r.kind==='pad').every(r=>Math.abs(r.a[0])-r.r>4));
 assert.ok(m.rods.filter(r=>r.kind==='tension').every(r=>r.a[1]===r.b[1]&&[g.net.top,g.net.bottom].includes(r.a[1])));
});
test('cloth, polished steel and cable have distinct rendering materials; UV weave deterministic',()=>{
 assert.ok(NET_MATERIALS.steel.metalness>.7);assert.equal(NET_MATERIALS.pad.fabric,true);
 assert.equal(NET_MATERIALS.tape.fabric,true);assert.notEqual(NET_MATERIALS.steel.color,NET_MATERIALS.tape.color);
 const pixels=fabricPixels();assert.equal(pixels.length,64*64*4);assert.deepEqual(pixels,fabricPixels());
 assert.ok(new Set(pixels.filter((_,i)=>i%4===0)).size>4);
});
test('CPU uses faceted metal/foam and same grid, with varying face shades',()=>{
 const m=courtPrimitives(geometry(),COURT);
 assert.ok(m.solids.length>160);
 assert.ok(new Set(m.solids.map(p=>p.color)).size>20);
 assert.equal(m.wires.filter(w=>w.kind==='mesh-v').length,86);
 assert.equal(m.wires.filter(w=>w.kind==='mesh-h').length,11);
 assert.equal(m.wires.filter(w=>w.kind==='knot').length,946);
 assert.ok(m.solids.every(p=>p.vertices.flat().every(Number.isFinite)));
});
