/* global document, window, devicePixelRatio, ResizeObserver, Image, URL */
import * as T from 'three';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {MeshoptDecoder} from 'three/addons/libs/meshopt_decoder.module.js';
import {MODEL_NAMES,VOLUME_PROPS,fitValues} from './volume-resort.mjs';
import {extractScanSources} from './scan-renderer.mjs';
import {horizonMesh} from './distant-horizon.mjs';
import {COURT,geometry} from './geometry.mjs';
import {cameraPreset,cameraState,moveCamera,renderPose} from './camera.mjs';
import {createSoftwareRenderer} from './software-renderer.mjs';
import {attachMovementKeys} from './controls.mjs';
import {sandTexturePixels,skyTexturePixels} from './visual-style.mjs';
import {SAND_FILES,sandUV} from './sand-material.mjs';
import {reliefPixels,RELIEF_SIZE,RELIEF_METERS} from './sand-relief.mjs';
import {SKY_FILE} from './sky-material.mjs';
import {SEA,SEA_VERTEX,SEA_FRAGMENT,seaMayBeVisible} from './sea-material.mjs';
import {mountTraining} from './training-controls.mjs';
import {netDetails,NET_MATERIALS,fabricPixels} from './net-detail.mjs';
import {RESORT,RESORT_VERTEX,RESORT_FRAGMENT} from './resort-landscape.mjs';
import {LEFT_FILES,LEFT_PROPS,propCorners} from './left-resort.mjs';
let canvas=document.querySelector('canvas');
const status=document.querySelector('#status');
let renderer=null,software=null;
const probe=canvas.getContext('webgl2',{antialias:true,alpha:false});
if(probe){
 try{renderer=new T.WebGLRenderer({canvas,context:probe,antialias:true,alpha:false});}
 catch {renderer=null;}
}
if(renderer){
 renderer.setPixelRatio(Math.min(Math.max(devicePixelRatio,1.25),2));
 renderer.toneMapping=T.ACESFilmicToneMapping;renderer.toneMappingExposure=1.05;
 renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFSoftShadowMap;renderer.shadowMap.autoUpdate=false;
 document.querySelector('#rendererMode').textContent='WebGL 3D';
}else{
 // A failed WebGL initialization may have claimed this canvas; use a clean one.
 const replacement=canvas.cloneNode(false);canvas.replaceWith(replacement);canvas=replacement;
 software=createSoftwareRenderer(canvas,COURT);
 document.querySelector('#rendererMode').textContent='3D · программный рендер';
}
const scene=new T.Scene();
scene.background=new T.Color('#b9dbe9');
scene.fog=new T.FogExp2('#c4dce4',.011);
let skyDome=null,seaMaterial=null,seaSky=null;
const photoScenery=new T.Group();scene.add(photoScenery);
let volumeReady=false,scanReady=false;
const skyAsset=new URL('./court/textures/'+SKY_FILE,document.baseURI).href;
if(renderer){
 // Built-in sphere material avoids custom shader compatibility issues.
 const skyTex=new T.DataTexture(skyTexturePixels(),512,256,T.RGBAFormat);
 skyTex.colorSpace=T.SRGBColorSpace;skyTex.wrapS=T.RepeatWrapping;skyTex.magFilter=skyTex.minFilter=T.LinearFilter;skyTex.needsUpdate=true;seaSky=skyTex;
 skyDome=new T.Mesh(new T.SphereGeometry(280,48,32),new T.MeshBasicMaterial({map:skyTex,side:T.BackSide,depthWrite:false,fog:false,toneMapped:false}));
 skyDome.renderOrder=-10;skyDome.frustumCulled=false;scene.add(skyDome);
 new T.TextureLoader().load(skyAsset,tex=>{
  tex.colorSpace=T.SRGBColorSpace;tex.wrapS=T.RepeatWrapping;tex.wrapT=T.ClampToEdgeWrapping;tex.magFilter=T.LinearFilter;tex.minFilter=T.LinearMipmapLinearFilter;tex.needsUpdate=true;
  const previous=skyDome.material;
  skyDome.material=new T.ShaderMaterial({uniforms:{panorama:{value:tex}},side:T.BackSide,depthWrite:false,fog:false,toneMapped:false,
   vertexShader:`varying vec3 worldDirection;
    void main(){worldDirection=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.0);}`,
   fragmentShader:`uniform sampler2D panorama;varying vec3 worldDirection;
    void main(){vec3 d=normalize(worldDirection);float u=fract(atan(d.z,d.x)/6.28318530718+0.5);float v=asin(clamp(d.y,-1.0,1.0))/3.14159265359+0.5;gl_FragColor=texture2D(panorama,vec2(u,v));
    #include <colorspace_fragment>
    }`});
  previous.dispose();seaSky=tex;if(seaMaterial)seaMaterial.uniforms.seaSky.value=tex;skyTex.dispose();canvas.dataset.skyMaterial='photo-webgl';
 },undefined,()=>{canvas.dataset.skyMaterial='gradient-fallback';});
}
const resortAsset=new URL('./court/textures/'+RESORT.file,document.baseURI).href;
if(renderer){
 new T.TextureLoader().load(resortAsset,tex=>{
  tex.colorSpace=T.SRGBColorSpace;tex.magFilter=T.LinearFilter;tex.minFilter=T.LinearMipmapLinearFilter;tex.anisotropy=Math.min(8,renderer.capabilities.getMaxAnisotropy());tex.needsUpdate=true;
  const mesh=new T.Mesh(new T.PlaneGeometry(RESORT.right-RESORT.left,RESORT.top-RESORT.bottom),new T.ShaderMaterial({uniforms:{panorama:{value:tex}},vertexShader:RESORT_VERTEX,fragmentShader:RESORT_FRAGMENT,transparent:true,side:T.DoubleSide,depthWrite:true,fog:false,toneMapped:false}));
  mesh.position.set((RESORT.left+RESORT.right)/2,(RESORT.bottom+RESORT.top)/2,-RESORT.depth);
  photoScenery.add(mesh);if(!volumeReady)canvas.dataset.resortMaterial='photo-world-webgl';
 },undefined,()=>{canvas.dataset.resortMaterial='unavailable';});
}
function leftAsset(name){return new URL('./court/textures/'+name,document.baseURI).href;}
if(renderer){
 const loader=new T.TextureLoader();
 Promise.all(Object.entries(LEFT_FILES).map(async([name,file])=>[name,await loader.loadAsync(leftAsset(file))])).then(entries=>{
  const textures=Object.fromEntries(entries);
  for(const tex of Object.values(textures)){tex.colorSpace=T.SRGBColorSpace;tex.magFilter=T.LinearFilter;tex.minFilter=T.LinearMipmapLinearFilter;tex.anisotropy=Math.min(8,renderer.capabilities.getMaxAnisotropy());tex.needsUpdate=true;}
  for(const p of LEFT_PROPS){
   const source=textures[p.type],tex=source.clone();
   if(p.mirror){tex.repeat.x=-1;tex.offset.x=1;}
   tex.needsUpdate=true;
   const obj=new T.Mesh(new T.PlaneGeometry(p.w,p.h),new T.MeshBasicMaterial({map:tex,transparent:true,alphaTest:.04,side:T.DoubleSide,depthWrite:true,fog:false,toneMapped:false}));
   obj.position.set(p.x,p.h/2-.025,-p.z);obj.rotation.y=p.angle;photoScenery.add(obj);
   // Sun-projected alpha silhouette on the actual sand plane. Placement is
   // independent of the camera and outside/alongside the free zone.
   const vertices=propCorners(p,true).flatMap(([x,y,z])=>[x,y,-z]),geom=new T.BufferGeometry();
   geom.setAttribute('position',new T.Float32BufferAttribute(vertices,3));
   geom.setAttribute('uv',new T.Float32BufferAttribute(p.mirror?[1,0,0,0,0,1,1,1]:[0,0,1,0,1,1,0,1],2));
   geom.setIndex([0,1,2,0,2,3]);
   const shadow=new T.Mesh(geom,new T.ShaderMaterial({uniforms:{silhouette:{value:source},opacity:{value:p.type.startsWith('palm')?.28:p.type==='garden'?.22:.18}},vertexShader:`varying vec2 vUV;void main(){vUV=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,fragmentShader:`uniform sampler2D silhouette;uniform float opacity;varying vec2 vUV;void main(){float a=texture2D(silhouette,vUV).a*opacity;if(a<.008)discard;gl_FragColor=vec4(.15,.16,.13,a);
 #include <colorspace_fragment>
}`,transparent:true,depthWrite:false,side:T.DoubleSide,toneMapped:false}));
   shadow.renderOrder=1;photoScenery.add(shadow);
  }
  if(!volumeReady)canvas.dataset.leftScenery='photo-cutouts-webgl';
 }).catch(()=>{canvas.dataset.leftScenery='unavailable';});
}
// The downloaded source geometry is loaded locally, atomically, and shared
// between instances. Do not remove the legacy scenery until all models load.
const volumeURL=file=>new URL('./court/models/'+file,document.baseURI).href;
if(renderer){
 const loader=new GLTFLoader().setMeshoptDecoder(MeshoptDecoder);
 loader.loadAsync(volumeURL('mooloolaba-coast.glb')).then(gltf=>{
  const root=gltf.scene;
  new T.TextureLoader().load(resortAsset,tex=>{
    tex.colorSpace=T.SRGBColorSpace;tex.magFilter=T.LinearFilter;tex.minFilter=T.LinearMipmapLinearFilter;
    const a=horizonMesh(),g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(a.p,3));g.setAttribute('uv',new T.Float32BufferAttribute(a.uv,2));g.setIndex(a.indices);
    const m=new T.ShaderMaterial({uniforms:{panorama:{value:tex}},vertexShader:RESORT_VERTEX,fragmentShader:RESORT_FRAGMENT,transparent:true,side:T.DoubleSide,depthWrite:true,fog:false,toneMapped:false});
    const horizon=new T.Mesh(g,m);horizon.renderOrder=-3;scene.add(horizon);canvas.dataset.horizon='curved-world-arc';
  });
  root.traverse(o=>{if(o.isMesh){o.material.toneMapped=Boolean(o.material.isMeshStandardMaterial);o.material.fog=true;if(o.material.map)o.material.map.anisotropy=Math.min(8,renderer.capabilities.getMaxAnisotropy());}});
  scene.add(root);volumeReady=scanReady=true;photoScenery.visible=false;
  canvas.dataset.leftScenery=canvas.dataset.resortMaterial='photogrammetry-webgl';canvas.dataset.scanAssets='ready';
 }).catch(e=>{canvas.dataset.scanAssets='unavailable';console.warn('Scan unavailable; retaining legacy scenery',e);
 return Promise.all(MODEL_NAMES.map(async n=>[n,(await loader.loadAsync(volumeURL(n+'.glb'))).scene])).then(entries=>{
  const sources=Object.fromEntries(entries),root=new T.Group();
  for(const spec of VOLUME_PROPS){
   const original=sources[spec.type],bounds=new T.Box3().setFromObject(original),f=fitValues(bounds,spec);
   const item=original.clone(true);item.scale.setScalar(f.scale);item.position.set(f.x,f.y,f.z);
   item.traverse(o=>{if(o.isMesh){o.castShadow=!['hill','cliff'].includes(spec.type);o.receiveShadow=true;}});
   const placement=new T.Group();placement.add(item);placement.position.set(spec.x,0,-spec.z);placement.rotation.y=spec.angle;root.add(placement);
  }
  scene.add(root);photoScenery.visible=false;volumeReady=true;renderer.shadowMap.needsUpdate=true;
  canvas.dataset.leftScenery='gltf-volume-webgl';canvas.dataset.resortMaterial='gltf-volume-webgl';
 }).catch(e=>{canvas.dataset.volumeError='asset-load';console.warn('COURT volume models unavailable; photo scenery retained',e);});});
}
scene.add(new T.HemisphereLight('#e5f4ff','#ad977a',1.7));
const sun=new T.DirectionalLight('#fff5de',2.25);sun.position.set(-10,20,-12);sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);sun.shadow.bias=-.00015;sun.shadow.normalBias=.018;Object.assign(sun.shadow.camera,{left:-16,right:16,top:18,bottom:-18,near:1,far:55});scene.add(sun);
const camera=new T.PerspectiveCamera(66,1,.05,350);
const mat=(color,roughness=.85)=>new T.MeshStandardMaterial({color,roughness});
const lineMat=mat('#145582');
const netMaterials={};
if(renderer){
 const fabric=new T.DataTexture(fabricPixels(),64,64,T.RGBAFormat);
 fabric.wrapS=fabric.wrapT=T.RepeatWrapping;fabric.repeat.set(48,12);fabric.magFilter=T.LinearFilter;fabric.minFilter=T.LinearMipmapLinearFilter;fabric.generateMipmaps=true;fabric.needsUpdate=true;
 for(const [key,def] of Object.entries(NET_MATERIALS)){
  const {fabric:useFabric,...properties}=def;
  netMaterials[key]=new T.MeshStandardMaterial({...properties,...(useFabric?{bumpMap:fabric,bumpScale:.0008}:{} )});
 }
}
function renderNetDetails(g,model){
 // Instancing keeps the hundreds of separate rope joins, stitches and fasteners
 // cheap. All coordinates converted from canonical +Z to renderer -Z.
 const v=(p)=>new T.Vector3(p[0],p[1],-p[2]),up=new T.Vector3(0,1,0),matrix=new T.Matrix4(),q=new T.Quaternion(),mid=new T.Vector3(),axis=new T.Vector3(),scale=new T.Vector3();
 const rods=new Map(),boxes=new Map(),knots=new Map();
 const collect=(map,key,item)=>{if(!map.has(key))map.set(key,[]);map.get(key).push(item);};
 for(const r of model.rods)collect(rods,r.material,r);
 for(const b of model.boxes)collect(boxes,b.material,b);
 for(const k of model.knots)collect(knots,k.material,k);
 for(const [kind,list] of rods){
  const detail=['cord','stitch'].includes(kind)?8:24,m=new T.InstancedMesh(new T.CylinderGeometry(1,1,1,detail),netMaterials[kind],list.length);
  list.forEach((r,i)=>{const a=v(r.a),b=v(r.b);axis.subVectors(b,a);const h=axis.length();q.setFromUnitVectors(up,axis.normalize());mid.copy(a).add(b).multiplyScalar(.5);matrix.compose(mid,q,scale.set(r.r,h,r.r));m.setMatrixAt(i,matrix);});
  m.castShadow=kind!=='stitch';m.receiveShadow=true;g.add(m);
 }
 for(const [kind,list] of boxes){
  const m=new T.InstancedMesh(new T.BoxGeometry(1,1,1),netMaterials[kind],list.length);
  list.forEach((b,i)=>{matrix.compose(v([b.x,b.y,b.z]),q.identity(),scale.set(b.w,b.h,b.l));m.setMatrixAt(i,matrix);});m.castShadow=true;m.receiveShadow=true;g.add(m);
 }
 for(const [kind,list] of knots){
  const m=new T.InstancedMesh(new T.SphereGeometry(1,8,6),netMaterials[kind],list.length);
  list.forEach((k,i)=>{matrix.compose(v([k.x,k.y,k.z]),q.identity(),scale.setScalar(k.r));m.setMatrixAt(i,matrix);});m.receiveShadow=true;g.add(m);
 }
}

function sandMat(w,l,color){
 const tex=new T.DataTexture(sandTexturePixels(),256,256,T.RGBAFormat);
 tex.colorSpace=T.SRGBColorSpace;tex.wrapS=tex.wrapT=T.RepeatWrapping;
 tex.repeat.set(w/2,l/2);tex.magFilter=T.LinearFilter;tex.minFilter=T.LinearMipmapLinearFilter;tex.generateMipmaps=true;
 tex.anisotropy=renderer?Math.min(8,renderer.capabilities.getMaxAnisotropy()):1;tex.needsUpdate=true;
 return new T.MeshStandardMaterial({color,map:tex,bumpMap:tex,bumpScale:.017,roughness:.98});
}
let groundMaterials=null,reliefTexture=null;
function addRelief(mat){
 if(!reliefTexture){reliefTexture=new T.DataTexture(reliefPixels(),RELIEF_SIZE,RELIEF_SIZE,T.RGBAFormat);reliefTexture.wrapS=reliefTexture.wrapT=T.RepeatWrapping;reliefTexture.magFilter=T.LinearFilter;reliefTexture.minFilter=T.LinearMipmapLinearFilter;reliefTexture.generateMipmaps=true;reliefTexture.needsUpdate=true;}
 mat.onBeforeCompile=shader=>{
  shader.uniforms.courtRelief={value:reliefTexture};
  shader.fragmentShader='uniform sampler2D courtRelief;\n'+shader.fragmentShader.replace('#include <map_fragment>',`#include <map_fragment>
   float reliefValue=texture2D(courtRelief,fract(vMapUv*2.0/${RELIEF_METERS.toFixed(1)}+0.5)).r;
   diffuseColor.rgb*=0.65+reliefValue*0.70;`);
 };
 mat.customProgramCacheKey=()=> 'court-relief-v1';
}

const sandAsset=name=>new URL('./court/textures/'+name,document.baseURI).href;
function loadPhotographicSand(materials,descriptors){
 const loader=new T.TextureLoader();
 Promise.all(Object.values(SAND_FILES).map(name=>loader.loadAsync(sandAsset(name)))).then(([diffuse,normal,rough])=>{
  diffuse.colorSpace=T.SRGBColorSpace;if(seaMaterial)seaMaterial.uniforms.seaSand.value=diffuse;
  for(let i=0;i<materials.length;i++){
   const m=materials[i],uv=sandUV(...descriptors[i]);
   const configure=(source)=>{const tex=source.clone();tex.wrapS=tex.wrapT=T.RepeatWrapping;tex.repeat.set(...uv.repeat);tex.offset.set(...uv.offset);tex.magFilter=T.LinearFilter;tex.minFilter=T.LinearMipmapLinearFilter;tex.anisotropy=Math.min(8,renderer.capabilities.getMaxAnisotropy());tex.needsUpdate=true;return tex;};
   const old=m.map;
   m.map=configure(diffuse);m.normalMap=configure(normal);m.roughnessMap=configure(rough);
   m.color.set('#ffffff');addRelief(m);m.bumpMap=null;m.normalScale.set(.85,.85);m.roughness=1;m.needsUpdate=true;
   old?.dispose();
  }
  document.querySelector('canvas').dataset.sandMaterial='pbr-relief';
 }).catch(()=>{document.querySelector('canvas').dataset.sandMaterial='procedural-fallback';});
}
function loadSoftwareSand(){
 const img=new Image();img.onload=()=>{try{software.setSandImage(img);canvas.dataset.sandMaterial='photo-relief-cpu';drawSoftware();}catch{canvas.dataset.sandMaterial='procedural-fallback';}};
 img.onerror=()=>{canvas.dataset.sandMaterial='procedural-fallback';};img.src=sandAsset(SAND_FILES.diffuse);
}

function ground(g,w,l,y,m,x=0,z=0){const o=new T.Mesh(new T.PlaneGeometry(w,l),m);o.rotation.x=-Math.PI/2;o.position.set(x,y,-z);o.receiveShadow=true;g.add(o);return o;}
let courtGroup;
function box(g,w,h,l,x,y,z,m,shadow=true){const o=new T.Mesh(new T.BoxGeometry(w,h,l),m);o.position.set(x,y,z);o.castShadow=shadow;o.receiveShadow=true;g.add(o);return o;}
function rebuild(category){
 if(courtGroup){scene.remove(courtGroup);courtGroup.traverse(o=>o.geometry?.dispose());}
 courtGroup=new T.Group();scene.add(courtGroup);
 const d=geometry(category), c=COURT,n=d.net;
 if(software){software.setGeometry(d);canvas.dataset.netMaterial='detailed-cpu';document.querySelector('#netValue').textContent=n.top.toFixed(2)+' м';drawSoftware();return;}
 // The surrounding terrain is visual only, the metric free zone is unchanged.
 if(!groundMaterials){
  groundMaterials=[sandMat(137,240,'#e7e2d7'),sandMat(d.ground.width,d.ground.length,'#ffffff')];
  loadPhotographicSand(groundMaterials,[[137,240,-51.5,0],[d.ground.width,d.ground.length,0,0]]);
  const environment=new T.Group();scene.add(environment);
  ground(environment,137,240,-.009,groundMaterials[0],-51.5);
  seaMaterial=new T.ShaderMaterial({uniforms:{seaTime:{value:0},seaSky:{value:seaSky},seaSand:{value:groundMaterials[0].map}},vertexShader:SEA_VERTEX,fragmentShader:SEA_FRAGMENT,fog:false,toneMapped:false});
  ground(environment,SEA.maxX-SEA.minX,SEA.halfLength*2,-.003,seaMaterial,(SEA.maxX+SEA.minX)/2);
  canvas.dataset.seaMaterial='animated-webgl';
 }
 ground(courtGroup,d.ground.width,d.ground.length,0,groundMaterials[1]);
 for(const a of d.lines)box(courtGroup,a.width,.004,a.length,a.x,.002,a.z,lineMat,false);
 renderNetDetails(courtGroup,netDetails(d,c));
 canvas.dataset.netMaterial='detailed-webgl';
 document.querySelector('#netValue').textContent=n.top.toFixed(2)+' м';
 renderer.shadowMap.needsUpdate=true;
}
let state=cameraPreset();
const ballMeshes=renderer?new T.Group():null;
let ring=null;
if(renderer){
 const ball=new T.Mesh(new T.SphereGeometry(.105,24,16),new T.MeshStandardMaterial({color:'#ffe15b',roughness:.5}));
 ballMeshes.add(ball);ballMeshes.visible=false;scene.add(ballMeshes);
 ring=new T.Mesh(new T.RingGeometry(.82,1,48),new T.MeshBasicMaterial({color:'#31d8ff',side:T.DoubleSide,transparent:true,opacity:.8}));
 ring.rotation.x=-Math.PI/2;ring.visible=false;scene.add(ring);
}
function trainingVisual(ball,target){
 if(renderer){
  ballMeshes.visible=!!ball;if(ball)ballMeshes.position.set(ball.x,ball.y,-ball.z);
  ring.visible=!!target;if(target){ring.position.set(target.x,.012,-target.z);ring.scale.setScalar(target.radius);}
 }else{software.setTrainingVisual(ball,target);drawSoftware();}
}

function setCamera(next){
 state=cameraState(state,next);
 // The court model uses +Z forward; the renderer uses -Z forward.
 const pose=renderPose(state);
 camera.position.set(...pose.position);
 if(skyDome)skyDome.position.copy(camera.position);
 camera.lookAt(...pose.lookAt);
 status.textContent='Камера: X '+state.x.toFixed(1)+' · Y '+state.y.toFixed(1)+' · Z '+state.z.toFixed(1)+' м';
 drawSoftware();
}
function reset(pos='center'){setCamera(cameraPreset(pos));}
function move(side,forward){setCamera(moveCamera(state,side,forward));}
for(const b of document.querySelectorAll('[data-camera]'))b.addEventListener('click',()=>reset(b.dataset.camera));
const stepButtons=Array.from(document.querySelectorAll('[data-step]'));for(const b of stepButtons)b.addEventListener('click',()=>{const [a,bv]=b.dataset.step.split(',').map(Number);move(a,bv);});
attachMovementKeys(document,window,stepButtons);
document.querySelector('#category').addEventListener('change',e=>rebuild(e.target.value));
document.querySelector('#fov').addEventListener('input',e=>{camera.fov=+e.target.value;camera.updateProjectionMatrix();document.querySelector('#fovVal').textContent=e.target.value+'°';drawSoftware();});
let last=null;
canvas.addEventListener('pointerdown',e=>{canvas.setPointerCapture(e.pointerId);last=[e.clientX,e.clientY];software?.setMoving(true);canvas.focus();});
canvas.addEventListener('pointermove',e=>{if(!last)return;setCamera({yaw:state.yaw-(e.clientX-last[0])*.005,pitch:state.pitch-(e.clientY-last[1])*.004});last=[e.clientX,e.clientY];});
for(const ev of ['pointerup','pointercancel','lostpointercapture'])canvas.addEventListener(ev,()=>{if(!last)return;last=null;software?.setMoving(false);drawSoftware();});
function drawSoftware(){if(software)software.draw(state,canvas.clientWidth,canvas.clientHeight,camera.fov,Math.min(devicePixelRatio,2),performance.now()/1000);}
function resize(){const {clientWidth:w,clientHeight:h}=canvas;if(w&&h){if(renderer)renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix();drawSoftware();}}
new ResizeObserver(resize).observe(canvas);
rebuild('men');reset('overview');resize();
if(software){
 const loader=new GLTFLoader().setMeshoptDecoder(MeshoptDecoder);
 loader.loadAsync(volumeURL('mooloolaba-coast.glb')).then(gltf=>{
  software.setScanAssets(extractScanSources(T,gltf.scene));scanReady=true;canvas.dataset.scanAssets='ready';
  canvas.dataset.leftScenery=canvas.dataset.resortMaterial='photogrammetry-cpu';drawSoftware();
 }).catch(e=>{canvas.dataset.scanAssets='unavailable';console.warn('Scan unavailable; retaining legacy scenery',e);
 return fetch(volumeURL('volume-proxies.json')).then(r=>{if(!r.ok)throw Error('volume proxy HTTP '+r.status);return r.json();}).then(data=>{software.setVolumeAssets(data);canvas.dataset.volumeAssets='mesh-proxies-ready';drawSoftware();}).catch(()=>{canvas.dataset.volumeAssets='unavailable';});});
 loadSoftwareSand();
 Promise.all(Object.entries(LEFT_FILES).map(([name,file])=>new Promise((resolve,reject)=>{const img=new Image();img.onload=()=>resolve([name,img]);img.onerror=reject;img.src=leftAsset(file);}))).then(entries=>{software.setLeftImages(Object.fromEntries(entries));if(!scanReady)canvas.dataset.leftScenery='photo-cutouts-cpu';drawSoftware();}).catch(()=>{canvas.dataset.leftScenery='unavailable';});
 const resort=new Image();resort.onload=()=>{try{software.setResortImage(resort);if(!scanReady)canvas.dataset.resortMaterial='photo-world-cpu';drawSoftware();}catch{canvas.dataset.resortMaterial='unavailable';}};
 resort.onerror=()=>{canvas.dataset.resortMaterial='unavailable';};resort.src=resortAsset;
 const photo=new Image();photo.onload=()=>{try{software.setSkyImage(photo);canvas.dataset.skyMaterial='photo-cpu';drawSoftware();}catch{canvas.dataset.skyMaterial='gradient-fallback';}};
 photo.onerror=()=>{canvas.dataset.skyMaterial='gradient-fallback';};photo.src=skyAsset;
}
mountTraining({camera:()=>({...state}),position:(p,z)=>setCamera({...cameraPreset(p),z}),visual:trainingVisual,netHeight:()=>geometry(document.querySelector('#category').value).net.top});
if(renderer)renderer.setAnimationLoop(ms=>{if(seaMaterial)seaMaterial.uniforms.seaTime.value=ms/1000;renderer.render(scene,camera);});
else {canvas.dataset.seaMaterial='animated-cpu';let lastSeaFrame=0;const seaLoop=ms=>{if(ms-lastSeaFrame>=100&&seaMayBeVisible(state,canvas.clientWidth,canvas.clientHeight,camera.fov)){lastSeaFrame=ms;drawSoftware();}window.requestAnimationFrame(seaLoop);};window.requestAnimationFrame(seaLoop);}
