/* Textured world-space geometry with a depth buffer, independent of GPU. */
const NEAR=.08;
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
export function clipTextured(poly){
 const out=[];
 for(let i=0;i<poly.length;i++){
  const a=poly[(i+poly.length-1)%poly.length],b=poly[i],ai=a[2]>=NEAR,bi=b[2]>=NEAR;
  if(ai!==bi){const t=(NEAR-a[2])/(b[2]-a[2]);out.push(a.map((x,j)=>x+(b[j]-x)*t));}
  if(bi)out.push(b);
 }
 return out;
}
const wrap=(x,mode)=>mode===1000?x-Math.floor(x):mode===1002?1-Math.abs(1-((x%2+2)%2)):clamp(x,0,1);
const white={w:1,h:1,pixels:new Uint8ClampedArray([255,255,255,255]),sx:1001,sy:1001,flip:false};
export function textureMaterial(material,texture=white){
 const c=material?.color;
 // glTF factor is linear; source image pixels are sRGB.
 const gamma=x=>Math.pow(Math.max(0,x),1/2.2);
 return {texture,factor:c?[gamma(c.r),gamma(c.g),gamma(c.b)]:[1,1,1],alpha:material?.alphaTest>0?material.alphaTest:material?.transparent ? .22 : 0,opacity:material?.opacity??1};
}
export function rasterTriangle(target,depth,w,h,us,mat,fov){
 const f=h/(2*Math.tan(fov*Math.PI/360));
 const ps=us.map(v=>{const iz=1/v[2];return [w/2+v[0]*f*iz,h/2-v[1]*f*iz,iz,v[3]*iz,v[4]*iz,v[5]*iz,(v[6]??1)*iz,(v[7]??1)*iz,(v[8]??1)*iz,(v[9]??1)*iz];});
 const [a,b,c]=ps,area=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]);
 if(Math.abs(area)<1e-6)return;
 const x0=Math.max(0,Math.floor(Math.min(a[0],b[0],c[0]))),x1=Math.min(w-1,Math.ceil(Math.max(a[0],b[0],c[0])));
 const y0=Math.max(0,Math.floor(Math.min(a[1],b[1],c[1]))),y1=Math.min(h-1,Math.ceil(Math.max(a[1],b[1],c[1])));
 if(x1<x0||y1<y0)return;
 const t=mat.texture,fac=mat.factor,matrix=t.matrix;
 for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){
  const px=x+.5-a[0],py=y+.5-a[1],v=(px*(c[1]-a[1])-py*(c[0]-a[0]))/area,q=((b[0]-a[0])*py-(b[1]-a[1])*px)/area,u=1-v-q;
  if(u<-.00001||v<-.00001||q<-.00001)continue;
  const iz=u*a[2]+v*b[2]+q*c[2],i=y*w+x;
  if(iz<=depth[i])continue;
  let tx=(u*a[3]+v*b[3]+q*c[3])/iz,ty=(u*a[4]+v*b[4]+q*c[4])/iz;
  if(matrix){const a=tx,b=ty;tx=matrix[0]*a+matrix[3]*b+matrix[6];ty=matrix[1]*a+matrix[4]*b+matrix[7];}
  tx=wrap(tx,t.sx);ty=wrap(ty,t.sy);if(t.flip)ty=1-ty;
  // Bilinear sampling reduces swimming/aliasing as the player moves.
  const fx=tx*(t.w-1),fy=ty*(t.h-1),ix=Math.floor(fx),iy=Math.floor(fy),jx=Math.min(t.w-1,ix+1),jy=Math.min(t.h-1,iy+1),dx=fx-ix,dy=fy-iy;
  const i00=4*(iy*t.w+ix),i10=4*(iy*t.w+jx),i01=4*(jy*t.w+ix),i11=4*(jy*t.w+jx);
  const channel=k=>(t.pixels[i00+k]*(1-dx)+t.pixels[i10+k]*dx)*(1-dy)+(t.pixels[i01+k]*(1-dx)+t.pixels[i11+k]*dx)*dy;
  const opacity=(u*a[6]+v*b[6]+q*c[6])/iz;const alpha=channel(3)/255*mat.opacity*opacity;if(alpha<Math.max(mat.soft ? .025 : .15,mat.alpha))continue;
  if(mat.shadow){target[4*i+3]=Math.max(target[4*i+3],58);depth[i]=iz;continue;}
  const light=(u*a[5]+v*b[5]+q*c[5])/iz,dist=1/iz,fog=1-Math.exp(-Math.pow(dist*.004,2));
  const oldA=target[4*i+3]/255,aa=mat.soft?alpha:1,outA=aa+oldA*(1-aa);
  for(let k=0;k<3;k++){
   const colorFactor=Math.pow(Math.max(0,(u*a[7+k]+v*b[7+k]+q*c[7+k])/iz),1/2.2);
   const value=channel(k)*fac[k]*light*colorFactor*(1-fog)+[196,220,228][k]*fog;
   target[4*i+k]=(value*aa+target[4*i+k]*oldA*(1-aa))/Math.max(.00001,outA);
  }
  target[4*i+3]=Math.round(outA*255);depth[i]=iz;
 }
}

export function extractScanSources(T,root,textureReader=readTexture){
 root.updateMatrixWorld(true);const parts=[],cache=new Map();
 root.traverse(node=>{
  if(!node.isMesh)return;
  const g=node.geometry,pos=g.getAttribute('position'),uv=g.getAttribute('uv'),color=g.getAttribute('color');if(!pos||(!uv&&node.material?.map))throw Error('Missing source geometry/UV');
  const v=new T.Vector3(),world=new Float32Array(pos.count*9),lo=[Infinity,Infinity,Infinity],hi=[-Infinity,-Infinity,-Infinity];
  for(let i=0;i<pos.count;i++){
   v.fromBufferAttribute(pos,i).applyMatrix4(node.matrixWorld);const p=[v.x,v.y,-v.z];world.set([...p,uv?.getX(i)??0,uv?.getY(i)??0,color?.itemSize===4?color.getW(i):1,color?color.getX(i):1,color?color.getY(i):1,color?color.getZ(i):1],i*9);
   for(let j=0;j<3;j++){lo[j]=Math.min(lo[j],p[j]);hi[j]=Math.max(hi[j],p[j]);}
  }
  const m=node.material;if(!m)throw Error('Missing material');
  if(m.map&&!cache.has(m.map))cache.set(m.map,textureReader(m.map));
  const indices=g.index?.array??Uint32Array.from({length:pos.count},(_,i)=>i),center=lo.map((x,i)=>(x+hi[i])/2),radius=Math.hypot(...hi.map((x,i)=>(x-lo[i])/2));
  parts.push({worldTerrain:(node.name.startsWith('Natural_continuous_mountain_terrain')||node.parent?.name.startsWith('Natural_continuous_mountain_terrain')),world,indices,center,radius,material:{...textureMaterial(m,m.map?cache.get(m.map):undefined),soft:true,alpha:0}});
 });
 if(!parts.length)throw Error('Empty scan');
 // Draw distant ground first so translucent foreground terrain borders blend onto land, rather than sand or sky.
 return parts.sort((a,b)=>Number(b.worldTerrain)-Number(a.worldTerrain));
}
function readTexture(map){
 const image=map.image;if(!image)throw Error('Missing image');const canvas=document.createElement('canvas');canvas.width=image.width;canvas.height=image.height;
 const c=canvas.getContext('2d',{willReadFrequently:true});c.drawImage(image,0,0);
 map.updateMatrix?.();return {w:canvas.width,h:canvas.height,pixels:c.getImageData(0,0,canvas.width,canvas.height).data,sx:map.wrapS,sy:map.wrapT,flip:map.flipY,matrix:map.matrix?.elements.slice()};
}
export function renderScan(target,w,h,fov,parts,cameraPoint,view){
 const depth=new Float32Array(w*h),tan=Math.tan(fov*Math.PI/360);
 for(const part of parts){
  const cv=cameraPoint(part.center,view),r=part.radius;
  if(cv[2]+r<NEAR||Math.abs(cv[0])>(cv[2]+r)*tan*w/h+r||Math.abs(cv[1])>(cv[2]+r)*tan+r)continue;
  const source=part.world,vertices=[];
  for(let i=0;i<source.length;i+=9){const p=cameraPoint([source[i],source[i+1],source[i+2]],view);vertices.push([p[0],p[1],p[2],source[i+3],source[i+4],1,source[i+5],source[i+6],source[i+7],source[i+8]]);}
  const index=part.indices;
  for(let i=0;i<index.length;i+=3){
   const a=vertices[index[i]],b=vertices[index[i+1]],c=vertices[index[i+2]];
   if(a[2]<NEAR&&b[2]<NEAR&&c[2]<NEAR)continue;
   const shape=a[2]>=NEAR&&b[2]>=NEAR&&c[2]>=NEAR?[a,b,c]:clipTextured([a,b,c]);
   for(let k=1;k+1<shape.length;k++)rasterTriangle(target,depth,w,h,[shape[0],shape[k],shape[k+1]],part.material,fov);
  }
 }
 return depth;
}
