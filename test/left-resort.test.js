import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {URL} from 'node:url';
import {LEFT_FILES,LEFT_PROPS,SHADOW,propCorners,propUV,shadowUV,blendPixel} from '../public/court/left-resort.mjs';

test('four distinct palm types, dense garden and villa grounded outside the play area',()=>{
 const palms=LEFT_PROPS.filter(p=>p.type.startsWith('palm'));assert.equal(palms.length,6);assert.equal(new Set(palms.map(p=>p.type)).size,4);assert.equal(LEFT_PROPS.filter(p=>p.type==='garden').length,6);
 assert.equal(LEFT_PROPS.filter(p=>p.type==='villa').length,1);
 for(const p of LEFT_PROPS){
  assert.ok(p.x<=-10);assert.ok(propCorners(p).every(v=>v[0]<-9));assert.ok(p.w>0&&p.h>0);
  assert.ok(propCorners(p).slice(0,2).every(v=>Math.abs(v[1]+.025)<1e-10));
  assert.ok(propCorners(p,true).every(v=>v[1]===SHADOW.y));
 }
 const villa=LEFT_PROPS.find(p=>p.type==='villa');assert.ok(villa.x+villa.w/2<-9);
});
test('transparent palm and villa textures have exact dimensions and reasonable weight',()=>{
 for(const [kind,file] of Object.entries(LEFT_FILES)){
  const b=readFileSync(new URL('../public/court/textures/'+file,import.meta.url));
  assert.equal(b.toString('ascii',0,4),'RIFF');assert.equal(b.toString('ascii',8,12),'WEBP');assert.equal(b.toString('ascii',12,16),'VP8X');
  assert.ok(b[20]&0x10);assert.deepEqual([b.readUIntLE(24,3)+1,b.readUIntLE(27,3)+1],({palm:[1024,1536],villa:[1774,887],palmCoconut:[373,705],palmDate:[483,576],palmFan:[505,663],garden:[740,498]})[kind]);
  assert.ok(b.length<700000&&b.length>15000);
 }
});
test('perspective ray and sunlight shadow both invert the same world coordinates',()=>{
 const s={x:0,y:1.7,z:-9};
 for(const p of LEFT_PROPS){
  const u=.25,v=.35,localU=p.mirror?1-u:u,h=(1-v)*p.h,a=Math.cos(p.angle),b=Math.sin(p.angle);
  const x=p.x+(localU-.5)*p.w*a,z=p.z+(localU-.5)*p.w*b,y=h-.025;
  const uv=propUV(p,s,x-s.x,y-s.y,z-s.z);assert.ok(uv&&Math.abs(uv[0]-u)<1e-9&&Math.abs(uv[1]-v)<1e-9);
  const shade=shadowUV(p,x+SHADOW.x*h,z+SHADOW.z*h);
  assert.ok(shade&&Math.abs(shade[0]-u)<1e-9&&Math.abs(shade[1]-v)<1e-9);
 }
});
test('cutout pixel compositing keeps detailed alpha and respects transparency',()=>{
 const out=new Uint8ClampedArray(4);blendPixel(out,0,20,40,60,0);assert.deepEqual([...out],[0,0,0,0]);
 blendPixel(out,0,20,40,60,.5);assert.deepEqual([...out],[20,40,60,128]);
 blendPixel(out,0,200,100,50,1);assert.deepEqual([...out],[200,100,50,255]);
});
