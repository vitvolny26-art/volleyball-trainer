import test from 'node:test';
import assert from 'node:assert/strict';
import {reliefPixels,reliefIndex,reliefMultiplier,RELIEF_METERS} from '../public/court/sand-relief.mjs';
import {courtPrimitives} from '../public/court/software-renderer.mjs';
import {geometry,COURT} from '../public/court/geometry.mjs';

test('relief is deterministic, varied, bounded and world-anchored',()=>{
 const size=256,a=reliefPixels(size);
 assert.deepEqual(a,reliefPixels(size));
 assert.equal(a.length,size*size*4);
 assert.equal(reliefIndex(1.4,-3.9,size),reliefIndex(1.4+RELIEF_METERS,-3.9+RELIEF_METERS,size));
 const values=a.filter((_,i)=>i%4===0);
 assert.ok(new Set(values).size>30);
 assert.ok(values.every(v=>reliefMultiplier(v)>=.65&&reliefMultiplier(v)<=1.35));
});
test('real net height changes shadow on ground without changing court',()=>{
 const m=courtPrimitives(geometry('men'),COURT),w=courtPrimitives(geometry('women'),COURT);
 assert.equal(m.shadowWires.length,97);
 assert.ok(m.shadowWires.every(e=>e.a[1]===.006&&e.b[1]===.006));
 assert.notDeepEqual(m.shadowWires,w.shadowWires);
 assert.deepEqual(m.floor,w.floor);
 assert.equal(m.shadows.length,4);
});
