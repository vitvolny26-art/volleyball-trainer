import assert from 'node:assert/strict';
import test from 'node:test';
import {SEA,shoreline,waterline,waves,seaSample,shadeSea,seaMayBeVisible,SEA_VERTEX,SEA_FRAGMENT} from '../public/court/sea-material.mjs';
import {cameraPreset,moveCamera} from '../public/court/camera.mjs';
import {sandRayRow} from '../public/court/sand-material.mjs';

test('shoreline curves naturally, stays strictly outside 5m free zone including swash',()=>{
 const line=[];
 for(let z=-300;z<=300;z+=.5){
  line.push(shoreline(z));
  for(const t of [0,1,3,7,20])assert.ok(waterline(z,t)-SEA.wetWidth>9);
 }
 assert.ok(Math.max(...line)-Math.min(...line)>2);
 assert.equal(shoreline(2),shoreline(2));
});
test('small waves move shoreward and remain under 0.22m peak-to-trough',()=>{
 for(let x=15;x<40;x+=.2)for(const t of [0,.7,2,5]){
  const w=waves(x,2.4,t);assert.ok(Math.abs(w.height)<=.105000001);
  assert.ok(Math.abs(w.dx)<.38&&Math.abs(w.dz)<.13);
 }
 assert.notDeepEqual(waves(17,4,0),waves(17,4,1));
 assert.notEqual(waterline(3,0),waterline(3,1));
});
test('dry sand, wet sand, foamy shore, shallow and deep water are distinct',()=>{
 const z=2,t=.8,origin=waterline(z,t);
 const dry=seaSample(origin-2,z,t),wet=seaSample(origin-.5,z,t),edge=seaSample(origin,z,t),shallow=seaSample(origin+1,z,t),deep=seaSample(origin+20,z,t);
 assert.equal(dry.cover,0);assert.equal(dry.wet,0);
 assert.ok(wet.wet>0&&wet.cover===0);
 assert.ok(edge.foam>.3);
 assert.equal(shallow.cover,1);assert.ok(shallow.depth<deep.depth);
 const rgb=q=>shadeSea(q,[.3,.25,.9],[185,220,240],[215,192,153],[0,0,0]);
 assert.ok(rgb(wet)[0]<rgb(dry)[0]);
 assert.ok(rgb(shallow)[1]>rgb(deep)[1]);
 assert.notDeepEqual(rgb(seaSample(origin+2,z,.8)),rgb(seaSample(origin+2,z,1.7)));
 for(const q of [dry,wet,edge,shallow,deep])assert.ok(rgb(q).every(v=>Number.isInteger(v)&&v>=0&&v<=255));
});
test('sea uses stable world coordinates under movement and rotation',()=>{
 const p=cameraPreset(),q=moveCamera(p,1,0);
 const row1=sandRayRow(p,500,800,600,66),row2=sandRayRow(q,500,800,600,66);
 assert.equal(row2.z,row1.z);assert.equal(row2.x-row1.x,1);
 assert.equal(seaMayBeVisible({...p,yaw:Math.PI/2},800,600,66),true);
 assert.equal(seaMayBeVisible({...p,yaw:-Math.PI/2},800,600,66),false);
 assert.match(SEA_VERTEX,/modelMatrix\*vec4/);assert.match(SEA_FRAGMENT,/reflect\(-V,N\)/);
 assert.match(SEA_FRAGMENT,/seaTime/);assert.match(SEA_FRAGMENT,/discard/);
});

import {createSoftwareRenderer} from '../public/court/software-renderer.mjs';
import {geometry,COURT} from '../public/court/geometry.mjs';
test('CPU renderer projects animated water pixels, without moving court or camera',()=>{
 const oceanFrames=[];
 const baseContext={
  setTransform(){},createLinearGradient(){return {addColorStop(){}}},fillRect(){},
  beginPath(){},moveTo(){},lineTo(){},closePath(){},fill(){},stroke(){},rect(){},drawImage(){},
  createImageData(w,h){return {data:new Uint8ClampedArray(w*h*4)}},
  putImageData(frame){oceanFrames.push(new Uint8ClampedArray(frame.data))}
 };
 const saved=globalThis.document;
 globalThis.document={createElement(){return {width:0,height:0,getContext(){return baseContext}}}};
 try {
  const canvas={width:0,height:0,getContext(){return baseContext}};
  const r=createSoftwareRenderer(canvas,COURT);r.setGeometry(geometry());
  const s={...cameraPreset(),yaw:Math.PI/2,pitch:-.12};
  r.draw(s,240,160,66,1,0);r.draw(s,240,160,66,1,.6);
  assert.equal(oceanFrames.length,2);assert.ok(oceanFrames[0].some((v,i)=>i%4===3&&v===255));
  assert.ok(oceanFrames[0].some((v,i)=>v!==oceanFrames[1][i]));
 }finally{if(saved===undefined)delete globalThis.document;else globalThis.document=saved;}
});
