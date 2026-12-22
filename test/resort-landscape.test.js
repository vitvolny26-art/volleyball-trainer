import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {URL} from 'node:url';
import {RESORT,resortUV,resortRayRow,resortEdgeFade,RESORT_VERTEX,RESORT_FRAGMENT} from '../public/court/resort-landscape.mjs';
import {cameraPreset,moveCamera} from '../public/court/camera.mjs';

test('distant photo asset is transparent WebP at original wide 3:1 ratio',()=>{
 const b=readFileSync(new URL('../public/court/textures/'+RESORT.file,import.meta.url));
 assert.equal(b.subarray(0,4).toString(),'RIFF');assert.equal(b.subarray(8,12).toString(),'WEBP');
 assert.equal(b.subarray(12,16).toString(),'VP8X');assert.ok(b[20]&0x10); // WebP alpha flag
 assert.equal(b.readUIntLE(24,3)+1,2172);assert.equal(b.readUIntLE(27,3)+1,724);
 assert.ok(b.length<700000&&b.length>100000);
 assert.match(readFileSync(new URL('../public/court/textures/RESORT-PROVENANCE.txt',import.meta.url),'utf8'),/generated for Volleyball Trainer/i);
});
test('horizon behind far baseline is fixed in world coordinates, not screenshot-locked',()=>{
 const s={...cameraPreset(),pitch:0},p=resortUV(s,400,300,800,600,66);
 assert.ok(p&&p[0]>.6&&p[0]<.7);
 const q=resortUV(moveCamera(s,1,0),400,300,800,600,66);
 assert.ok(q[0]>p[0]);assert.ok(Math.abs((q[0]-p[0])-1/(RESORT.right-RESORT.left))<1e-10);
 assert.ok(Math.abs(q[1]-p[1])<1e-8);
 assert.equal(resortUV({...s,yaw:Math.PI},400,300,800,600,66),null);
 assert.equal(resortUV({...s,yaw:Math.PI/2},400,300,800,600,66),null);
 assert.ok(RESORT.depth>13&&RESORT.depth<75&&RESORT.bottom<0);
});
test('scanline projection uses same world ray as independent pixel calculation',()=>{
 const s={...cameraPreset(),pitch:.1,yaw:-.15},w=800,h=600,y=240.5,row=resortRayRow(s,y,w,h,66);
 for(const x of [100,220,400]){
  const t=(RESORT.depth-s.z)/(row.dz+x*row.stepZ);
  const wx=s.x+t*(row.dx+x*row.stepX),wy=s.y+t*row.dy;
  const actual=resortUV(s,x+.5,y,w,h,66);
  if(actual){
   assert.ok(Math.abs(actual[0]-(wx-RESORT.left)/(RESORT.right-RESORT.left))<1e-9);
   assert.ok(Math.abs(actual[1]-(RESORT.top-wy)/(RESORT.top-RESORT.bottom))<1e-9);
  }
 }
 assert.equal(resortEdgeFade(0),0);assert.equal(resortEdgeFade(.5),1);assert.equal(resortEdgeFade(1),0);
 assert.match(RESORT_VERTEX,/modelViewMatrix/);assert.match(RESORT_FRAGMENT,/discard/);
});
