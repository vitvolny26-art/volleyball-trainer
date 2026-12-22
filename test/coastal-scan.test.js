import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {MeshoptDecoder} from 'three/addons/libs/meshopt_decoder.module.js';
import * as T from 'three';
import {HORIZON,horizonMesh,horizonUV} from '../public/court/distant-horizon.mjs';
import {clipTextured,rasterTriangle,textureMaterial} from '../public/court/scan-renderer.mjs';
test('modern villa is a true textured 3D mesh outside the playing zone, no palms or high-rises and no legacy fallback',async()=>{
 globalThis.self=globalThis;globalThis.createImageBitmap=async()=>({width:1,height:1,close(){}});
 const root=new URL('../public/court/models/',import.meta.url),meta=JSON.parse(readFileSync(new URL('modern-villa-garden-source.json',root),'utf8')),b=readFileSync(new URL('modern-villa-garden.glb',root));
 assert.equal(meta.palms,0);assert.equal(meta.highrise_tiles,0);assert.match(meta.source_model,/TripoSR/);assert.equal(meta.texture_resolution,2048);
 assert.equal(b.toString('ascii',0,4),'glTF');assert.equal(b.readUInt32LE(4),2);assert.ok(b.length<12_000_000);
 const gltf=await new GLTFLoader().setMeshoptDecoder(MeshoptDecoder).parseAsync(b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength),'');
 gltf.scene.updateMatrixWorld(true);let tris=0,neural=0,meshes=0,verts=0,villas=0,hills=0,hillTris=0,foundationTop=0,foundationTris=0;
 gltf.scene.traverse(n=>{if(!n.isMesh)return;meshes++;const p=n.geometry.getAttribute('position'),uv=n.geometry.getAttribute('uv'),normal=n.geometry.getAttribute('normal');
  assert.doesNotMatch(n.name,/^(Coast|Palm|Garden_foliage|Vegetation_ground_shadows)/);
  assert.ok(p.count&&(!n.material.map||uv?.count),n.name);const count=(n.geometry.index?.count??p.count)/3;tris+=count;
  if(n.name.startsWith('Villa_neural')){villas++;neural+=count;assert.ok(normal?.count&&n.material.isMeshStandardMaterial&&n.material.map);const bounds=new T.Box3().setFromObject(n,true);assert.ok(bounds.max.z<=-26.8&&bounds.min.z<=-44.8&&bounds.min.y>=3.05&&bounds.max.y<12);const forward=new T.Vector3(0,0,1).applyQuaternion(n.quaternion);assert.ok(forward.x>.98);const q0=new T.Quaternion(0,Math.SQRT1_2,0,Math.SQRT1_2);const localNormal=new T.Vector3(-meta.leveling.raw_plane_slopes[0],1,meta.leveling.raw_plane_slopes[1]).normalize().applyQuaternion(q0.invert());assert.ok(localNormal.applyQuaternion(n.quaternion).distanceTo(new T.Vector3(0,1,0))<1e-6);}
  if(n.name.startsWith('Hillside_terrain')){hills++;hillTris+=count;const bounds=new T.Box3().setFromObject(n);assert.ok(bounds.max.z<=-13.3&&bounds.max.x<=12.0&&bounds.max.y>6);}
  if(n.material.name.includes('Horizontal warm stone terrace')){foundationTop++;for(let i=0;i<p.count;i++){const vv=new T.Vector3().fromBufferAttribute(p,i).applyMatrix4(n.matrixWorld);assert.ok(Math.abs(vv.y-meta.leveling.support_plane_y_m)<1e-5);}}if(n.material.name.includes('stone terrace')||n.material.name.includes('Stone retaining wall'))foundationTris+=count;
  const v=new T.Vector3();for(let i=0;i<p.count;i++){v.fromBufferAttribute(p,i).applyMatrix4(n.matrixWorld);assert.ok(v.x<=-9||Math.abs(v.z)>=13,n.name+' '+JSON.stringify(v.toArray()));assert.ok(Number.isFinite(v.y)&&Number.isFinite(v.z));verts++;}
 });
 assert.equal(foundationTop,1);assert.equal(foundationTris,meta.leveling.foundation_triangles);assert.ok(meta.leveling.corrected_plane_slopes.every(s=>Math.abs(s)<.001));assert.equal(villas,1);assert.equal(hills,1);assert.equal(hillTris,meta.hill_triangles);assert.equal(neural,meta.villa_triangles);assert.equal(tris,meta.triangles);assert.ok(meshes>villas&&verts>20000);
 const scene=readFileSync(new URL('../public/court/scene.mjs',import.meta.url),'utf8');assert.match(scene,/modern-villa-garden\.glb/);assert.doesNotMatch(scene,/mooloolaba-coast\.glb|volume-proxies\.json|LEFT_FILES|VOLUME_PROPS/);assert.match(scene,/software\.setScanAssets\(\[\]\)/);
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
