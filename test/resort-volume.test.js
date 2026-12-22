import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {MeshoptDecoder} from 'three/addons/libs/meshopt_decoder.module.js';
import {MODEL_NAMES,VOLUME_PROPS,fitValues,useVolumeProxy,transformedFaces,volumePoint} from '../public/court/volume-resort.mjs';
const lib=new URL('../public/court/models/',import.meta.url);
const data=JSON.parse(readFileSync(new URL('volume-proxies.json',lib),'utf8'));
test('all eight locally bundled GLBs contain true meshes, WebP texture and Meshopt data that decodes',async()=>{
 await MeshoptDecoder.ready;
 let bytes=0;
 for(const n of MODEL_NAMES){
  const b=readFileSync(new URL(n+'.glb',lib));bytes+=b.length;
  assert.equal(b.toString('ascii',0,4),'glTF');assert.equal(b.readUInt32LE(4),2);
  const json=JSON.parse(b.toString('utf8',20,20+b.readUInt32LE(12))),binStart=28+b.readUInt32LE(12);
  assert.ok(json.meshes?.length&&json.images?.length,n);assert.ok(json.extensionsRequired.includes('EXT_meshopt_compression'),n);
  let count=0;
  for(const v of json.bufferViews){const e=v.extensions?.EXT_meshopt_compression;if(!e)continue;
   const src=new Uint8Array(b.buffer,b.byteOffset+binStart+(e.byteOffset||0),e.byteLength);
   const target=new Uint8Array(e.count*e.byteStride);MeshoptDecoder.decodeGltfBuffer(target,e.count,e.byteStride,src,e.mode,e.filter);count++;
  }
  assert.ok(count>0,n);
 }
 assert.ok(bytes<2_600_000,bytes);
});
test('source-mesh placements do not intersect the regulation free zone, heights positive',()=>{
 for(const p of VOLUME_PROPS){
  const m=data[p.type];assert.ok(m?.triangles.length&&p.height>0);
  const w=m.width/2,l=m.depth/2,cs=[[-w,-l],[-w,l],[w,-l],[w,l]].map(([x,z])=>volumePoint(p,x,0,z));
  const X=cs.map(x=>x[0]),Z=cs.map(x=>x[2]);
  assert.ok(Math.max(...X)<=-9||Math.min(...X)>=9||Math.max(...Z)<=-13||Math.min(...Z)>=13,JSON.stringify(p));
 }
 assert.deepEqual(fitValues({min:{x:-2,y:-1,z:-3},max:{x:2,y:3,z:1}},{height:8}),{scale:2,x:-0,y:2,z:2});
});
test('overview and side software mode use actual source mesh triangles, normal view retains photographic detail',()=>{
 assert.ok(useVolumeProxy({y:14,yaw:0,z:-9}));assert.ok(useVolumeProxy({y:1.7,yaw:1.2,z:-9}));assert.equal(useVolumeProxy({y:1.7,yaw:0,z:-9}),false);
 const faces=transformedFaces(data);assert.ok(faces.length>3500);
 assert.ok(faces.every(p=>p.vertices.flat().every(Number.isFinite)&&p.color.startsWith('rgb')));
 const src=readFileSync(new URL('SOURCES.txt',lib),'utf8');assert.match(src,/CC BY 4\.0/);assert.match(src,/Poly Haven/);assert.match(src,/Mint/);
});
