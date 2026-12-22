import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {MeshoptDecoder} from 'three/addons/libs/meshopt_decoder.module.js';
import * as T from 'three';
import {HORIZON,horizonMesh,horizonUV} from '../public/court/distant-horizon.mjs';
import {clipTextured,rasterTriangle,textureMaterial} from '../public/court/scan-renderer.mjs';
test('local photogrammetry crop has original texture, legal clearance, source attribution and exact decoded geometry',async()=>{
 globalThis.self=globalThis;
 // Geometry-only CI fixture: real embedded image decoding is separately checked
 // by the local software render; no GPU or network required here.
 globalThis.createImageBitmap=async()=>({width:1,height:1,close(){}});
 const root=new URL('../public/court/models/',import.meta.url),meta=JSON.parse(readFileSync(new URL('mooloolaba-coast-source.json',root),'utf8')),b=readFileSync(new URL('mooloolaba-coast.glb',root));
 assert.match(meta.license,/CC BY 3\.0/);assert.match(meta.source_item,/401cc0889b464d4bbf99c79a21819c24/);
 assert.equal(b.toString('ascii',0,4),'glTF');assert.equal(b.readUInt32LE(4),2);
 assert.ok(b.length<18_000_000);
 const gltf=await new GLTFLoader().setMeshoptDecoder(MeshoptDecoder).parseAsync(b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength),'');
 gltf.scene.updateMatrixWorld(true);let tris=0,meshes=0,verts=0,tiles=0,scanTriangles=0,bark=0;
 gltf.scene.traverse(n=>{if(!n.isMesh)return;meshes++;const p=n.geometry.getAttribute('position'),uv=n.geometry.getAttribute('uv'),a=n.geometry.getAttribute('color');
  assert.ok(p.count&&uv.count&&a.itemSize===4, n.name); const count=(n.geometry.index?.count??p.count)/3;tris+=count;
  const scan=n.name.startsWith('Coast'),shadow=n.name.includes('shadow');if(scan){tiles++;scanTriangles+=count;assert.ok(n.material.map);}
  if(n.name.includes('trunk')){bark++;assert.ok(n.material.normalMap&&n.geometry.getAttribute('normal'));}
  const v=new T.Vector3();for(let i=0;i<p.count;i++){v.fromBufferAttribute(p,i).applyMatrix4(n.matrixWorld);assert.ok(scan?v.x<=-58.9:shadow?v.y<=.012:v.x<=-9||Math.abs(v.z)>=13,n.name+' '+JSON.stringify(v.toArray()));assert.ok(Number.isFinite(v.y)&&Number.isFinite(v.z));verts++;}
 });
 assert.equal(tiles,meta.tiles.length);assert.equal(scanTriangles,meta.scan_triangles);assert.equal(tris,meta.triangles);assert.equal(bark,15);assert.ok(meshes>tiles);assert.ok(verts>20000);
});
test('photo scan near clipping carries UV and alpha without inventing geometry',()=>{
 const shape=clipTextured([[0,0,.03,0,0,1,.2],[1,0,1,1,0,1,1],[0,1,1,0,1,1,.6]]);
 assert.equal(shape.length,4);assert.ok(shape.every(v=>v[2]>=.08-1e-8&&v.length===7));assert.ok(shape.some(v=>Math.abs(v[2]-.08)<1e-8&&v[6]>.2&&v[6]<1));
});
test('depth test and perspective texture preserve real texture and softly blend the cut',()=>{
 const w=32,h=32,buf=new Uint8ClampedArray(w*h*4),d=new Float32Array(w*h);
 const tex={w:1,h:1,pixels:new Uint8ClampedArray([200,90,30,255]),sx:1001,sy:1001,flip:false};
 const mat={...textureMaterial(null,tex),soft:true};rasterTriangle(buf,d,w,h,[[-.6,-.6,2,0,0,1,.5],[.6,-.6,2,1,0,1,.5],[0,.6,2,.5,1,1,.5]],mat,66);
 const mid=4*(16*w+16);assert.ok(buf[mid+3]>=127&&buf[mid+3]<=128);assert.ok(buf[mid]>=198);
 const before=[...buf.slice(mid,mid+4)];rasterTriangle(buf,d,w,h,[[-.6,-.6,3,0,0,1,1],[.6,-.6,3,1,0,1,1],[0,.6,3,.5,1,1,1]],mat,66);assert.deepEqual([...buf.slice(mid,mid+4)],before);
});

test('distant horizon remains anchored to world coordinates, outside the playing area',()=>{
 const center={x:0,y:1.7,z:0}, uv=horizonUV(center,0,0,1);assert.ok(uv&&uv.every(x=>x>=0&&x<=1));
 assert.equal(horizonUV(center,1,0,0),null);
 assert.equal(horizonUV(center,0,0,-1),null);
 const g=horizonMesh();assert.ok(g.indices.length>0);
 for(let i=0;i<g.p.length;i+=3)assert.ok(Math.abs(Math.hypot(g.p[i],g.p[i+2])-HORIZON.radius)<1e-7);
});
