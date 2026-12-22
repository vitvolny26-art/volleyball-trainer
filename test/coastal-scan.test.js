import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {MeshoptDecoder} from 'three/addons/libs/meshopt_decoder.module.js';
import * as T from 'three';
import {HORIZON,horizonMesh,horizonUV} from '../public/court/distant-horizon.mjs';
import {clipTextured,rasterTriangle,textureMaterial} from '../public/court/scan-renderer.mjs';
test('architectural villa uses straight metric volumes, textured facades, horizontal pool and embedded retaining walls',async()=>{
 globalThis.self=globalThis;globalThis.createImageBitmap=async()=>({width:1,height:1,close(){}});
 const root=new URL('../public/court/models/',import.meta.url),meta=JSON.parse(readFileSync(new URL('modern-villa-garden-source.json',root),'utf8')),b=readFileSync(new URL('modern-villa-garden.glb',root));
 assert.equal(meta.palms,6);assert.equal(meta.highrise_tiles,0);assert.match(meta.source_model,/architectural mesh/);assert.equal(meta.placement.rotation_relative_to_court_degrees,90);
 assert.equal(b.toString('ascii',0,4),'glTF');assert.equal(b.readUInt32LE(4),2);assert.ok(b.length<12_000_000);
 const gltf=await new GLTFLoader().setMeshoptDecoder(MeshoptDecoder).parseAsync(b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength),'');
 gltf.scene.updateMatrixWorld(true);let tris=0,architecture=0,meshes=0,verts=0,hills=0,hillTris=0,pool=0,poolTop=-Infinity,foundations=0,glass=0;
 const groups=new Set(),vec=new T.Vector3(),pv=new T.Vector3();
 gltf.scene.traverse(n=>{if(!n.isMesh)return;meshes++;const p=n.geometry.getAttribute('position'),uv=n.geometry.getAttribute('uv'),normal=n.geometry.getAttribute('normal');
  assert.doesNotMatch(n.name,/^(Coast|Palm|Garden_foliage|Vegetation_ground_shadows|Villa_neural|Level_villa_foundation)/);
  assert.ok(p.count&&(!n.material.map||uv?.count),n.name);const count=(n.geometry.index?.count??p.count)/3;tris+=count;
  const mat=n.material.name??'',parent=n.parent?.name??'',name=n.name;
  if(name.startsWith('Architectural')||parent.startsWith('Architectural')){architecture+=count;groups.add(parent.startsWith('Architectural')?parent:name);assert.ok(normal?.count&&n.material.isMeshStandardMaterial);const bounds=new T.Box3().setFromObject(n,true);assert.ok(bounds.max.z<-20&&bounds.min.z>-50&&bounds.min.y>1.5&&bounds.max.y<12,name+JSON.stringify(bounds));}
  if(mat.includes('photographically textured glazing')){glass++;assert.ok(n.material.map);}
  if(mat==='Villa infinity pool water'){pool++;assert.ok(n.material.map);for(let i=0;i<p.count;i++){vec.fromBufferAttribute(p,i).applyMatrix4(n.matrixWorld);poolTop=Math.max(poolTop,vec.y);}}
  if(name.includes('foundation')||parent.includes('foundation')){foundations++;const ys=new Map();for(let i=0;i<p.count;i++){vec.fromBufferAttribute(p,i).applyMatrix4(n.matrixWorld);pv.fromBufferAttribute(normal,i);if(pv.y>.99){let k=Math.round(vec.y*1000);ys.set(k,(ys.get(k)??0)+1)}}assert.ok(ys.size>0);}
  if(name.startsWith('Hillside_terrain')){hills++;hillTris+=count;const bounds=new T.Box3().setFromObject(n);assert.ok(bounds.max.z<=-13.3&&bounds.max.x<=12.0&&bounds.max.y>6);}
  for(let i=0;i<p.count;i++){vec.fromBufferAttribute(p,i).applyMatrix4(n.matrixWorld);assert.ok(vec.x<=-9||Math.abs(vec.z)>=13,name+' '+JSON.stringify(vec.toArray()));assert.ok(Number.isFinite(vec.y)&&Number.isFinite(vec.z));verts++;}
 });
 assert.equal(pool,1);assert.ok(Math.abs(poolTop-meta.building_levels.pool_water_top_m)<1e-5);assert.ok(glass>=8&&foundations>=2);assert.equal(groups.size,meta.architectural_mesh_groups);assert.equal(hills,1);assert.equal(hillTris,meta.hill_triangles);assert.equal(architecture,meta.villa_triangles);assert.equal(tris,meta.triangles);assert.ok(meshes>groups.size&&verts>20000);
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

test('reference material refinement embeds a 2048 × 4096 hillside texture and textured planter meshes',()=>{
 const root=new URL('../public/court/models/',import.meta.url),meta=JSON.parse(readFileSync(new URL('modern-villa-garden-source.json',root),'utf8')),b=readFileSync(new URL('modern-villa-garden.glb',root));
 const len=b.readUInt32LE(12),j=JSON.parse(b.toString('utf8',20,20+len));
 const material=name=>j.materials.find(m=>m.name===name);
 const rawTexture=m=>{const tex=j.textures[m.pbrMetallicRoughness.baseColorTexture.index],image=j.images[tex.extensions.EXT_texture_webp.source],view=j.bufferViews[image.bufferView],offset=28+len+(view.byteOffset??0);return b.subarray(offset,offset+view.byteLength);};
 const hill=rawTexture(material('Hillside grass and rock atlas'));
 assert.equal(hill.toString('ascii',8,16),'WEBPVP8 ');assert.equal(hill.readUInt16LE(26)&0x3fff,2048);assert.equal(hill.readUInt16LE(28)&0x3fff,4096);
 assert.deepEqual(meta.material_refinement.hill_texture_px,[2048,4096]);
 for(const name of ['Villa sculptural garden foliage','Villa coastal shrubs']){const m=material(name);assert.ok(rawTexture(m).length>1000);for(const mesh of j.meshes)for(const p of mesh.primitives)if(j.materials[p.material]===m)assert.ok(Number.isInteger(p.attributes.TEXCOORD_0));}
 assert.equal(meta.material_refinement.total_triangles,meta.landscape_refinement.base_triangles);
 assert.equal(meta.landscape_refinement.base_triangles+meta.landscape_refinement.added_triangles,meta.horizon_refinement.base_triangles);
 assert.equal(meta.horizon_refinement.base_triangles+meta.horizon_refinement.added_triangles,meta.triangles);
});


test('six diverse 3D palms and 28 other plants are grounded outside the volleyball free zone',async()=>{
 globalThis.self=globalThis;globalThis.createImageBitmap=async()=>({width:1,height:1,close(){}});const p=new URL('../public/court/models/',import.meta.url),meta=JSON.parse(readFileSync(new URL('modern-villa-garden-source.json',p),'utf8')),b=readFileSync(new URL('modern-villa-garden.glb',p));
 const gltf=await new GLTFLoader().setMeshoptDecoder(MeshoptDecoder).parseAsync(b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength),'');gltf.scene.updateMatrixWorld(true);
 const l=meta.landscape_refinement,ground=[],palms=[];gltf.scene.traverse(n=>{if(n.isMesh&&/Hillside_terrain|Seamless_coastal_garden|Continuous_ground/.test(n.name)){n.material.side=T.DoubleSide;ground.push(n)}if(n.name.startsWith('Resort_organic_palm_')&&!n.isMesh)palms.push(n);});
 assert.equal(l.placements.length,34);assert.equal(palms.length,6);assert.equal(new Set(l.placements.filter(x=>x.type.includes('palm')).map(x=>x.type)).size,3);
 for(const p of l.placements){const ray=new T.Raycaster(new T.Vector3(p.x,30,-p.z),new T.Vector3(0,-1,0)),hit=ray.intersectObjects(ground,false)[0];assert.ok(hit);assert.ok(Math.abs((p.y+.035)-hit.point.y)<.01);assert.ok(p.x<=-9||Math.abs(p.z)>=13)}
 assert.ok(l.plants_decorative_only);
});


test('old resort panorama is not loaded by either active renderer; mountains are true 3D terrain',async()=>{
 globalThis.self=globalThis;globalThis.createImageBitmap=async()=>({width:1,height:1,close(){}});let p=new URL('../public/court/models/',import.meta.url),meta=JSON.parse(readFileSync(new URL('modern-villa-garden-source.json',p),'utf8')),b=readFileSync(new URL('modern-villa-garden.glb',p));
 const gltf=await new GLTFLoader().setMeshoptDecoder(MeshoptDecoder).parseAsync(b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength),'');gltf.scene.updateMatrixWorld(true);
 let n=0,tris=0,maxY=0;gltf.scene.traverse(m=>{if(!m.isMesh||!(m.name.startsWith('Natural_continuous_mountain_terrain')||m.parent?.name.startsWith('Natural_continuous_mountain_terrain')))return;n++;tris+=(m.geometry.index?.count??m.geometry.attributes.position.count)/3;maxY=Math.max(maxY,new T.Box3().setFromObject(m).max.y);assert.ok(m.material.map);});
 assert.equal(n,3);assert.equal(tris,meta.horizon_refinement.added_triangles);assert.ok(maxY>50);assert.equal(meta.horizon_refinement.old_horizon_active,false);
 const scene=readFileSync(new URL('../public/court/scene.mjs',import.meta.url),'utf8'),cpu=readFileSync(new URL('../public/court/software-renderer.mjs',import.meta.url),'utf8');assert.doesNotMatch(scene,/resort-hillside-villa\.webp|horizonMesh\(|resortAsset/);assert.doesNotMatch(cpu,/if\(scanParts\)drawDistantHorizon/);assert.match(scene,/continuous-world-terrain/);
});
