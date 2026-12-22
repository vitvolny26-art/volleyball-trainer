/* global document */
import {sandGrains} from './visual-style.mjs';
import {SEA,seaSample,shadeSea,seaMayBeVisible} from './sea-material.mjs';
import {sandRayRow,sandPixelIndex} from './sand-material.mjs';
import {reliefPixels,reliefSample,reliefMultiplier} from './sand-relief.mjs';
import {skyUV} from './sky-material.mjs';
import {netDetails,NET_MATERIALS} from './net-detail.mjs';
import {RESORT,resortRayRow,resortEdgeFade} from './resort-landscape.mjs';
import {LEFT_PROPS,propCorners,propUV,shadowUV,blendPixel} from './left-resort.mjs';
import {transformedFaces,useVolumeProxy} from './volume-resort.mjs';
import {renderScan} from './scan-renderer.mjs';
import {horizonUV} from './distant-horizon.mjs';
/** Software perspective renderer for browsers without GPU WebGL support.
 * Uses the same world coordinates in metres, not a pre-rendered picture.
 */
export const NEAR=.08;
export function cameraPoint(p,s){
 const dx=p[0]-s.x,dy=p[1]-s.y,dz=p[2]-s.z;
 const sy=Math.sin(s.yaw),cy=Math.cos(s.yaw),sp=Math.sin(s.pitch),cp=Math.cos(s.pitch);
 return [dx*cy-dz*sy,-dx*sy*sp+dy*cp-dz*cy*sp,dx*sy*cp+dy*sp+dz*cy*cp];
}
export function clipNear(poly,near=NEAR){
 if(!poly.length)return [];
 const out=[];
 for(let i=0;i<poly.length;i++){
  const a=poly[(i+poly.length-1)%poly.length],b=poly[i],ai=a[2]>=near,bi=b[2]>=near;
  if(ai!==bi){const t=(near-a[2])/(b[2]-a[2]);out.push([a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,near]);}
  if(bi)out.push(b);
 }
 return out;
}
export function projectView(p,width,height,fov){
 if(p[2]<NEAR-1e-10)return null;
 const f=height/(2*Math.tan(fov*Math.PI/360));
 return [width/2+p[0]*f/p[2],height/2-p[1]*f/p[2],f/p[2]];
}
const quad=(x,z,w,l,y=0)=>[[x-w/2,y,z-l/2],[x+w/2,y,z-l/2],[x+w/2,y,z+l/2],[x-w/2,y,z+l/2]];
const norm=v=>{const l=Math.hypot(...v);return v.map(n=>n/l);};
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((n,x,i)=>n+x*b[i],0);
const light=norm([-.45,.83,.30]),viewLight=norm([-.36,.6,-.56]);
function shade(material,normal){
 const {color,metalness=0}=NET_MATERIALS[material];
 const l=Math.max(0,dot(normal,light));
 const shine=metalness*.24*Math.pow(Math.max(0,dot(normal,viewLight)),7);
 const k=.79+.21*l;
 const rgb=[1,3,5].map(i=>Math.round(Math.min(255,parseInt(color.slice(i,i+2),16)*k+shine*255)));
 return 'rgb('+rgb.join(',')+')';
}
function box(x,y,z,w,h,l,material){
 const v=[[x-w/2,y-h/2,z-l/2],[x+w/2,y-h/2,z-l/2],[x+w/2,y+h/2,z-l/2],[x-w/2,y+h/2,z-l/2],[x-w/2,y-h/2,z+l/2],[x+w/2,y-h/2,z+l/2],[x+w/2,y+h/2,z+l/2],[x-w/2,y+h/2,z+l/2]];
 const fs=[[0,1,2,3],[4,7,6,5],[0,4,5,1],[3,2,6,7],[0,3,7,4],[1,5,6,2]];
 const ns=[[0,0,-1],[0,0,1],[0,-1,0],[0,1,0],[-1,0,0],[1,0,0]];
 return fs.map((f,i)=>({vertices:f.map(i=>v[i]),color:shade(material,ns[i])}));
}
function cylinderFaces(r){
 const normal=norm(r.b.map((n,i)=>n-r.a[i]));
 const u=norm(cross(normal,Math.abs(normal[1])>.9?[0,0,1]:[0,1,0])),v=cross(normal,u);
 const sides=r.r>.10?20:12,ring=p=>Array.from({length:sides},(_,i)=>{
  const t=2*Math.PI*i/sides;return p.map((x,j)=>x+r.r*(u[j]*Math.cos(t)+v[j]*Math.sin(t)));
 });
 const top=ring(r.b),bottom=ring(r.a),faces=[];
 for(let i=0;i<sides;i++){
  const next=(i+1)%sides,t=2*Math.PI*(i+.5)/sides,n=u.map((x,j)=>x*Math.cos(t)+v[j]*Math.sin(t));
  faces.push({vertices:[bottom[i],bottom[next],top[next],top[i]],color:shade(r.material,n)});
 }
 faces.push({vertices:top,color:shade(r.material,normal)},{vertices:bottom,color:shade(r.material,normal.map(n=>-n))});
 return faces;
}
export function courtPrimitives(d,c){
 const floor=[{vertices:quad(-166.5,0,367,700,-.009),color:'#c9b797'},{vertices:quad(0,0,d.ground.width,d.ground.length,0),color:'#dcc5a0'},...d.lines.map(a=>({vertices:quad(a.x,a.z,a.width,a.length,.002),color:'#175580'}))];
 const solids=[],wires=[],model=netDetails(d,c);
 for(const r of model.rods){
  if(r.r>=.016)solids.push(...cylinderFaces(r));
  else wires.push({a:r.a,b:r.b,color:NET_MATERIALS[r.material].color,size:r.r*2,kind:r.kind});
 }
 for(const b of model.boxes)solids.push(...box(b.x,b.y,b.z,b.w,b.h,b.l,b.material));
 // Join knots drawn as tiny strokes where screen resolution allows it.
 for(const k of model.knots)wires.push({a:[k.x-k.r,k.y,0],b:[k.x+k.r,k.y,0],color:NET_MATERIALS.knot.color,size:k.r*2,kind:'knot'});
 const shadows=d.posts.map(p=>({vertices:[[p.x-.12,.001,0],[p.x+.12,.001,0],[p.x+.12+.48*p.height,.001,-.55*p.height],[p.x-.12+.48*p.height,.001,-.55*p.height]],color:'rgba(81,74,55,.16)'}));
 const shadowWires=model.rods.filter(r=>r.kind==='mesh-v'||r.kind==='mesh-h').map(r=>({
  a:[r.a[0]+r.a[1]*.5,.006,-r.a[1]*.60],
  b:[r.b[0]+r.b[1]*.5,.006,-r.b[1]*.60],size:.009
 }));
 for(const tape of model.boxes.filter(b=>b.kind==='tape')){
  const a=tape.y-tape.h/2,b=tape.y+tape.h/2,l=-tape.w/2,r=tape.w/2;
  shadows.push({vertices:[[l+.5*a,.006,-.60*a],[r+.5*a,.006,-.60*a],[r+.5*b,.006,-.60*b],[l+.5*b,.006,-.60*b]],color:'rgba(67,59,43,.28)'});
 }
 const sea=[]; // water is ray-projected separately, not flat coloured stripes
 return {floor,sea,solids,wires,shadows,shadowWires,grains:sandGrains()};
}
function clippedSegment(a,b){
 if(a[2]<NEAR&&b[2]<NEAR)return null;
 if(a[2]<NEAR){const t=(NEAR-a[2])/(b[2]-a[2]);a=[a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,NEAR];}
 if(b[2]<NEAR){const t=(NEAR-b[2])/(a[2]-b[2]);b=[b[0]+(a[0]-b[0])*t,b[1]+(a[1]-b[1])*t,NEAR];}
 return [a,b];
}
export function createSoftwareRenderer(canvas,c){
 const relief=reliefPixels();
 const ctx=canvas.getContext('2d',{alpha:false});if(!ctx)throw new Error('Canvas 2D unavailable');
 let volumeFaces=null,volumeRaster=null,volumeKey=null,scanParts=null,scanRaster=null,scanKey=null,moving=false;
 let model=null,photo=null,raster=null,skyPhoto=null,skyRaster=null,skyCacheKey=null,landCacheKey=null,resortPhoto=null,resortRaster=null,resortCacheKey=null,leftPhoto=null,leftRaster=null,shadowRaster=null,leftCacheKey=null,seaRaster=null,seaCacheKey=null,trainingBall=null,trainingTarget=null;
 function drawSkyPhoto(s,w,h,fov){
  const scale=Math.min(1,1440/w,900/h),rw=Math.max(1,Math.round(w*scale)),rh=Math.max(1,Math.round(h*scale));
  if(!skyRaster)skyRaster=document.createElement('canvas');
  const key=[rw,rh,s.yaw,s.pitch,fov].join(':');
  if(skyCacheKey!==key){
   if(skyRaster.width!==rw||skyRaster.height!==rh){skyRaster.width=rw;skyRaster.height=rh;}
   const rc=skyRaster.getContext('2d'),frame=rc.createImageData(rw,rh),out=frame.data;
   const f=rh/(2*Math.tan(fov*Math.PI/360)),sp=Math.sin(s.pitch),cp=Math.cos(s.pitch),sn=Math.sin(s.yaw),cs=Math.cos(s.yaw);
   const dx=cs/f,dz=sn/f,sx=(.5-rw/2)/f;
   for(let y=0;y<rh;y++){
    const sy=(rh/2-y-.5)/f,forward=cp-sy*sp,dy=sy*cp+sp;
    let vx=sx*cs+sn*forward,vz=sx*sn-cs*forward;
    for(let x=0;x<rw;x++,vx+=dx,vz+=dz){
     const [u,v]=skyUV(vx,dy,vz);
     const i=4*(Math.min(skyPhoto.h-1,Math.floor(v*skyPhoto.h))*skyPhoto.w+Math.floor(u*skyPhoto.w)),j=4*(y*rw+x);
     out[j]=skyPhoto.pixels[i];out[j+1]=skyPhoto.pixels[i+1];out[j+2]=skyPhoto.pixels[i+2];out[j+3]=255;
    }
   }
   rc.putImageData(frame,0,0);skyCacheKey=key;
  }
  ctx.drawImage(skyRaster,0,0,w,h);
 }

 function drawResort(s,w,h,fov){
  if(!resortPhoto)return;
  const scale=Math.min(1,1100/w,800/h),rw=Math.max(1,Math.round(w*scale)),rh=Math.max(1,Math.round(h*scale));
  const key=[rw,rh,s.x,s.y,s.z,s.yaw,s.pitch,fov].join(':');
  if(!resortRaster)resortRaster=document.createElement('canvas');
  if(resortCacheKey!==key){
   if(resortRaster.width!==rw||resortRaster.height!==rh){resortRaster.width=rw;resortRaster.height=rh;}
   const rc=resortRaster.getContext('2d'),frame=rc.createImageData(rw,rh),out=frame.data,dist=RESORT.depth-s.z;
   for(let y=0;y<rh;y++){
    const row=resortRayRow(s,y+.5,rw,rh,fov);
    let dx=row.dx,dz=row.dz;
    for(let x=0;x<rw;x++,dx+=row.stepX,dz+=row.stepZ){
     if(dz<=1e-6)continue;
     const t=dist/dz,wx=s.x+t*dx,wy=s.y+t*row.dy;
     if(wx<RESORT.left||wx>RESORT.right||wy<RESORT.bottom||wy>RESORT.top)continue;
     const u=(wx-RESORT.left)/(RESORT.right-RESORT.left),v=(RESORT.top-wy)/(RESORT.top-RESORT.bottom);
     const k=4*(Math.min(resortPhoto.h-1,Math.floor(v*resortPhoto.h))*resortPhoto.w+Math.min(resortPhoto.w-1,Math.floor(u*resortPhoto.w))),j=4*(y*rw+x);
     out[j]=resortPhoto.pixels[k];out[j+1]=resortPhoto.pixels[k+1];out[j+2]=resortPhoto.pixels[k+2];out[j+3]=Math.round(resortPhoto.pixels[k+3]*resortEdgeFade(u));
    }
   }
   rc.putImageData(frame,0,0);resortCacheKey=key;
  }
  ctx.drawImage(resortRaster,0,0,w,h);
 }
 function drawDistantHorizon(s,w,h,fov){
  if(!resortPhoto)return;
  const scale=Math.min(1,1440/w,900/h),rw=Math.max(1,Math.round(w*scale)),rh=Math.max(1,Math.round(h*scale));
  const key=['arc',rw,rh,s.x,s.y,s.z,s.yaw,s.pitch,fov].join(':');
  if(!resortRaster)resortRaster=document.createElement('canvas');
  if(resortCacheKey!==key){
   if(resortRaster.width!==rw||resortRaster.height!==rh){resortRaster.width=rw;resortRaster.height=rh;}
   const c=resortRaster.getContext('2d'),frame=c.createImageData(rw,rh),out=frame.data;
   for(let y=0;y<rh;y++){
    const row=resortRayRow(s,y+.5,rw,rh,fov);let dx=row.dx,dz=row.dz;
    for(let x=0;x<rw;x++,dx+=row.stepX,dz+=row.stepZ){
     const uv=horizonUV(s,dx,row.dy,dz);if(!uv)continue;
     const [u,v]=uv,k=4*(Math.min(resortPhoto.h-1,Math.floor(v*resortPhoto.h))*resortPhoto.w+Math.min(resortPhoto.w-1,Math.floor(u*resortPhoto.w))),j=4*(y*rw+x);
     // subtle aerial haze matches the source buildings at distance.
     for(let c=0;c<3;c++)out[j+c]=resortPhoto.pixels[k+c]*.84+[184,210,224][c]*.16;
     out[j+3]=Math.round(resortPhoto.pixels[k+3]*resortEdgeFade(u));
    }
   }
   c.putImageData(frame,0,0);resortCacheKey=key;
  }
  ctx.drawImage(resortRaster,0,0,w,h);
 }
 function drawLeft(s,w,h,fov){
  if(!leftPhoto)return;
  const scale=Math.min(1,1000/w,740/h),rw=Math.max(1,Math.round(w*scale)),rh=Math.max(1,Math.round(h*scale));
  const key=[rw,rh,s.x,s.y,s.z,s.yaw,s.pitch,fov].join(':');
  if(!leftRaster){leftRaster=document.createElement('canvas');shadowRaster=document.createElement('canvas');}
  if(leftCacheKey!==key){
   for(const c of [leftRaster,shadowRaster]){if(c.width!==rw||c.height!==rh){c.width=rw;c.height=rh;}}
   const rc=leftRaster.getContext('2d'),sc=shadowRaster.getContext('2d'),frame=rc.createImageData(rw,rh),shade=sc.createImageData(rw,rh);
   const getBounds=(p,shadow)=>{
    const pts=clipNear(propCorners(p,shadow).map(v=>cameraPoint(v,s))).map(v=>projectView(v,rw,rh,fov));if(pts.length<3)return null;
    const minX=Math.max(0,Math.floor(Math.min(...pts.map(v=>v[0])))),maxX=Math.min(rw-1,Math.ceil(Math.max(...pts.map(v=>v[0]))));
    const minY=Math.max(0,Math.floor(Math.min(...pts.map(v=>v[1])))),maxY=Math.min(rh-1,Math.ceil(Math.max(...pts.map(v=>v[1]))));
    return minX<=maxX&&minY<=maxY?{minX,maxX,minY,maxY}:null;
   };
   const list=[...LEFT_PROPS].sort((a,b)=>Math.hypot(b.x-s.x,b.z-s.z)-Math.hypot(a.x-s.x,a.z-s.z));
   const sample=(img,u,v)=>4*(Math.min(img.h-1,Math.floor(v*img.h))*img.w+Math.min(img.w-1,Math.floor(u*img.w)));
   for(const p of list){
    const img=leftPhoto[p.type],rect=getBounds(p,false);
    if(rect)for(let y=rect.minY;y<=rect.maxY;y++){
     const row=resortRayRow(s,y+.5,rw,rh,fov);let dx=row.dx+row.stepX*rect.minX,dz=row.dz+row.stepZ*rect.minX;
     for(let x=rect.minX;x<=rect.maxX;x++,dx+=row.stepX,dz+=row.stepZ){
      const uv=propUV(p,s,dx,row.dy,dz);if(!uv)continue;
      const i=sample(img,uv[0],uv[1]),j=4*(y*rw+x);
      blendPixel(frame.data,j,img.pixels[i],img.pixels[i+1],img.pixels[i+2],img.pixels[i+3]/255);
     }
    }
    const sh=getBounds(p,true);
    if(sh)for(let y=sh.minY;y<=sh.maxY;y++){
     const row=sandRayRow(s,y+.5,rw,rh,fov);if(!row)continue;
     let wx=row.x+row.dx*sh.minX,wz=row.z+row.dz*sh.minX;
     for(let x=sh.minX;x<=sh.maxX;x++,wx+=row.dx,wz+=row.dz){
      const uv=shadowUV(p,wx,wz);if(!uv)continue;
      const i=sample(img,uv[0],uv[1]),j=4*(y*rw+x);
      blendPixel(shade.data,j,47,45,38,img.pixels[i+3]/255*(p.type.startsWith('palm')?.28:p.type==='garden'?.22:.18));
     }
    }
   }
   rc.putImageData(frame,0,0);sc.putImageData(shade,0,0);leftCacheKey=key;
  }
  ctx.drawImage(shadowRaster,0,0,w,h);ctx.drawImage(leftRaster,0,0,w,h);
 }
 function drawVolume(s,w,h,fov){
  if(!volumeFaces)return;
  const scale=Math.min(1,1280/w,900/h),rw=Math.max(1,Math.round(w*scale)),rh=Math.max(1,Math.round(h*scale));
  const key=[rw,rh,s.x,s.y,s.z,s.yaw,s.pitch,fov].join(':');
  if(!volumeRaster)volumeRaster=document.createElement('canvas');
  if(volumeKey!==key){
   if(volumeRaster.width!==rw||volumeRaster.height!==rh){volumeRaster.width=rw;volumeRaster.height=rh;}
   const c=volumeRaster.getContext('2d');c.clearRect(0,0,rw,rh);
   const q=[];
   for(const face of volumeFaces){
    const pts=clipNear(face.vertices.map(v=>cameraPoint(v,s)));if(pts.length<3)continue;
    const points=pts.map(p=>projectView(p,rw,rh,fov));if(points.every(p=>p[0]<0)||points.every(p=>p[0]>rw)||points.every(p=>p[1]<0)||points.every(p=>p[1]>rh))continue;
    q.push({points,color:face.color,depth:pts.reduce((a,p)=>a+p[2],0)/pts.length});
   }
   q.sort((a,b)=>b.depth-a.depth);
   for(const p of q){c.beginPath();p.points.forEach((v,i)=>i?c.lineTo(v[0],v[1]):c.moveTo(v[0],v[1]));c.closePath();c.fillStyle=p.color;c.fill();}
   volumeKey=key;
  }
  ctx.drawImage(volumeRaster,0,0,w,h);
 }
 function drawScan(s,w,h,fov){
  if(!scanParts)return;
  const scale=Math.min(moving?1:1.45,(moving?720:1856)/w,(moving?480:1160)/h),rw=Math.max(1,Math.round(w*scale)),rh=Math.max(1,Math.round(h*scale));
  const key=[rw,rh,s.x,s.y,s.z,s.yaw,s.pitch,fov].join(':');
  if(!scanRaster)scanRaster=document.createElement('canvas');
  if(key!==scanKey){
   if(scanRaster.width!==rw||scanRaster.height!==rh){scanRaster.width=rw;scanRaster.height=rh;}
   const c=scanRaster.getContext('2d'),frame=c.createImageData(rw,rh);
   renderScan(frame.data,rw,rh,fov,scanParts,cameraPoint,s);c.putImageData(frame,0,0);scanKey=key;
  }
  ctx.drawImage(scanRaster,0,0,w,h);
 }
 function drawPhoto(s,w,h,fov){
  const scale=Math.min(1,1440/w,900/h),rw=Math.max(1,Math.round(w*scale)),rh=Math.max(1,Math.round(h*scale));
  if(!raster)raster=document.createElement('canvas');
  const key=[rw,rh,s.x,s.y,s.z,s.yaw,s.pitch,fov].join(':');
  if(landCacheKey===key){ctx.drawImage(raster,0,0,w,h);return;}
  if(raster.width!==rw||raster.height!==rh){raster.width=rw;raster.height=rh;}
  const rc=raster.getContext('2d'),frame=rc.createImageData(rw,rh),out=frame.data;
  for(let y=0;y<rh;y++){
   const row=sandRayRow(s,y+.5,rw,rh,fov);if(!row)continue;
   let x=row.x,z=row.z;const fade=Math.min(.92,Math.max(0,(row.t-16)/95));
   for(let col=0;col<rw;col++,x+=row.dx,z+=row.dz){
    if(x<-350||x>17||Math.abs(z)>350)continue;
    const i=sandPixelIndex(x,z,photo.size),j=4*(y*rw+col);
    const l=1+(reliefMultiplier(reliefSample(relief,x,z))-1)*(1-fade);
    for(let c=0;c<3;c++)out[j+c]=Math.min(255,Math.round((photo.pixels[i+c]*(1-fade)+photo.mean[c]*fade)*1.37*l*(1-Math.min(.85,Math.max(0,(row.t-100)/220)))+[194,219,224][c]*Math.min(.85,Math.max(0,(row.t-100)/220))));
    out[j+3]=255;
   }
  }
  rc.putImageData(frame,0,0);landCacheKey=key;ctx.drawImage(raster,0,0,w,h);
 }
 function drawSea(s,w,h,fov,time){
  if(typeof document==='undefined'||!seaMayBeVisible(s,w,h,fov))return;
  const scale=Math.min(1,560/w,380/h),rw=Math.max(1,Math.round(w*scale)),rh=Math.max(1,Math.round(h*scale));
  const tick=Math.floor(time*10),key=[rw,rh,s.x,s.y,s.z,s.yaw,s.pitch,fov,tick,!!photo,!!skyPhoto].join(':');
  if(!seaRaster)seaRaster=document.createElement('canvas');
  if(key!==seaCacheKey){
   if(seaRaster.width!==rw||seaRaster.height!==rh){seaRaster.width=rw;seaRaster.height=rh;}
   const rc=seaRaster.getContext('2d'),frame=rc.createImageData(rw,rh),out=frame.data;
   const color=[0,0,0],sand=[210,188,149],sky=[163,200,220],view=[0,0,0];
   for(let y=0;y<rh;y++){
    const row=sandRayRow(s,y+.5,rw,rh,fov);if(!row)continue;
    let x=row.x,z=row.z;if(Math.max(x,x+row.dx*rw)<SEA.minX)continue;
    for(let i=0;i<rw;i++,x+=row.dx,z+=row.dz){
     if(x<SEA.minX||x>SEA.maxX||Math.abs(z)>SEA.halfLength)continue;
     const q=seaSample(x,z,tick/10);if(q.d < -SEA.wetWidth)continue;
     const len=Math.hypot(s.x-x,s.y,s.z-z);view[0]=(s.x-x)/len;view[1]=s.y/len;view[2]=(s.z-z)/len;
     if(photo){const p=sandPixelIndex(x,z,photo.size);for(let c=0;c<3;c++)sand[c]=Math.min(255,photo.pixels[p+c]*1.37);}
     if(skyPhoto){
      const n=Math.hypot(q.dx,1,q.dz),nx=-q.dx/n,ny=1/n,nz=-q.dz/n,dot=nx*view[0]+ny*view[1]+nz*view[2];
      const [u,v]=skyUV(2*dot*nx-view[0],Math.abs(2*dot*ny-view[1]),-(2*dot*nz-view[2]));
      const k=4*(Math.min(skyPhoto.h-1,Math.floor(v*skyPhoto.h))*skyPhoto.w+Math.floor(u*skyPhoto.w));
      for(let c=0;c<3;c++)sky[c]=skyPhoto.pixels[k+c];
     }
     shadeSea(q,view,sky,sand,color);const j=4*(y*rw+i),fade=1-Math.exp(-Math.pow(len*.008,2));
     for(let c=0;c<3;c++)out[j+c]=color[c]*(1-fade)+[194,219,224][c]*fade;
     out[j+3]=Math.round(255*Math.min(1,(q.d+SEA.wetWidth)/.24)*(1-Math.max(0,(row.t-225)/75)));
    }
   }
   rc.putImageData(frame,0,0);seaCacheKey=key;
  }
  ctx.drawImage(seaRaster,0,0,w,h);
 }
 return {setScanAssets(data){scanParts=data;scanKey=null;},setMoving(active){if(active!==moving){moving=active;scanKey=null;}},setVolumeAssets(data){volumeFaces=transformedFaces(data);volumeKey=null;},setTrainingVisual(ball,target){trainingBall=ball;trainingTarget=target;},setLeftImages(images){
  leftPhoto={};for(const [name,img] of Object.entries(images)){const c=document.createElement('canvas');c.width=img.naturalWidth||img.width;c.height=img.naturalHeight||img.height;const r=c.getContext('2d',{willReadFrequently:true});r.drawImage(img,0,0,c.width,c.height);leftPhoto[name]={w:c.width,h:c.height,pixels:r.getImageData(0,0,c.width,c.height).data};}leftCacheKey=null;
 },setResortImage(img){
  const c=document.createElement('canvas');c.width=img.naturalWidth||img.width;c.height=img.naturalHeight||img.height;
  const r=c.getContext('2d',{willReadFrequently:true});r.drawImage(img,0,0,c.width,c.height);resortPhoto={w:c.width,h:c.height,pixels:r.getImageData(0,0,c.width,c.height).data};resortCacheKey=null;
 },setSkyImage(img){
  const c=document.createElement('canvas');c.width=2048;c.height=1024;
  const r=c.getContext('2d',{willReadFrequently:true});r.drawImage(img,0,0,c.width,c.height);
  skyPhoto={w:c.width,h:c.height,pixels:r.getImageData(0,0,c.width,c.height).data};skyCacheKey=null;seaCacheKey=null;
 },setSandImage(img){
  const c=document.createElement('canvas');c.width=c.height=512;
  const r=c.getContext('2d',{willReadFrequently:true});r.drawImage(img,0,0,512,512);
  const pixels=r.getImageData(0,0,512,512).data,mean=[0,0,0];
  for(let i=0;i<pixels.length;i+=4)for(let j=0;j<3;j++)mean[j]+=pixels[i+j];
  for(let j=0;j<3;j++)mean[j]/=512*512;
  photo={pixels,size:512,mean};landCacheKey=null;seaCacheKey=null;
 },setGeometry(d){model=courtPrimitives(d,c);},draw(s,w,h,fov,dpr=1,time=0){
  if(!model||w<=0||h<=0)return;
  const bw=Math.round(w*dpr),bh=Math.round(h*dpr);if(canvas.width!==bw||canvas.height!==bh){canvas.width=bw;canvas.height=bh;}
  ctx.setTransform(dpr,0,0,dpr,0,0);
  const sky=ctx.createLinearGradient(0,0,0,h);sky.addColorStop(0,'#5a9ed0');sky.addColorStop(.60,'#d7e8eb');sky.addColorStop(1,'#e5e9e3');ctx.fillStyle=sky;ctx.fillRect(0,0,w,h);
  if(skyPhoto)drawSkyPhoto(s,w,h,fov);
  const meshMode=!scanParts&&!!volumeFaces&&useVolumeProxy(s);if(!scanParts&&!meshMode)drawResort(s,w,h,fov);
  if(canvas.dataset)canvas.dataset.volumeView=scanParts?'textured-world-mesh-cpu':meshMode?'mesh-proxy-cpu':'photo-eye-level-cpu';
  const pr=p=>projectView(p,w,h,fov),view=p=>cameraPoint(p,s);
  const polygon=item=>{const points=clipNear(item.vertices.map(view));if(points.length<3)return null;return {points:points.map(pr),color:item.color,depth:points.reduce((a,p)=>a+p[2],0)/points.length};};
  const paint=p=>{ctx.beginPath();p.points.forEach((v,i)=>{if(i===0)ctx.moveTo(v[0],v[1]);else ctx.lineTo(v[0],v[1]);});ctx.closePath();ctx.fillStyle=p.color;ctx.fill();};
  const land=polygon(model.floor[0]);if(land)paint(land);
  if(photo)drawPhoto(s,w,h,fov);
  if(!photo){const p=polygon(model.floor[1]);if(p)paint(p);}
  drawSea(s,w,h,fov,time);
  if(scanParts)drawScan(s,w,h,fov);
  if(!scanParts){if(meshMode)drawVolume(s,w,h,fov);else drawLeft(s,w,h,fov);}
  // World-anchored grains change size and location with camera perspective.
  for(const light of [false,true]){ctx.beginPath();
   for(const g of model.grains){if(g.light!==light)continue;const p=pr(view([g.x,.001,g.z]));if(!p||p[0]<0||p[0]>w||p[1]<0||p[1]>h)continue;const size=Math.min(3,g.diameter*p[2]);if(size<.35)continue;ctx.rect(p[0],p[1],size,size*.65);}
   ctx.fillStyle=light?'rgba(255,251,233,.28)':'rgba(94,71,44,.12)';ctx.fill();
  }
  for(const item of model.shadows){const p=polygon(item);if(p)paint(p);}
  ctx.strokeStyle='rgba(52,49,36,.13)';
  for(const e of model.shadowWires){const seg=clippedSegment(view(e.a),view(e.b));if(!seg)continue;const [a,b]=seg.map(pr);ctx.beginPath();ctx.moveTo(a[0],a[1]);ctx.lineTo(b[0],b[1]);ctx.lineWidth=Math.max(.35,Math.min(3,e.size*(a[2]+b[2])/2));ctx.stroke();}

  for(const item of model.floor.slice(2)){const p=polygon(item);if(p)paint(p);}
  if(trainingTarget){
   const t=trainingTarget,polygonPoints=Array.from({length:48},(_,i)=>{const a=i*Math.PI/24;return[t.x+Math.cos(a)*t.radius,.013,t.z+Math.sin(a)*t.radius]});
   const clipped=clipNear(polygonPoints.map(view));if(clipped.length>2){ctx.beginPath();clipped.map(pr).forEach(([x,y],i)=>i?ctx.lineTo(x,y):ctx.moveTo(x,y));ctx.closePath();ctx.strokeStyle='#31d8ff';ctx.lineWidth=3;ctx.stroke();}
  }
  const queue=model.solids.map(polygon).filter(Boolean).map(p=>({...p,kind:'poly'}));
  if(trainingBall){const v=view([trainingBall.x,trainingBall.y,trainingBall.z]),p=pr(v);if(p)queue.push({kind:'ball',p,depth:v[2]});}

  for(const e of model.wires){const seg=clippedSegment(view(e.a),view(e.b));if(!seg)continue;const [a,b]=seg.map(pr);if((e.kind==='knot'||e.kind==='stitch')&&e.size*(a[2]+b[2])/2<.65)continue;queue.push({kind:'wire',a,b,color:e.color,width:Math.max(e.kind==='stitch'?.12:.30,Math.min(8,e.size*(a[2]+b[2])/2)),depth:(seg[0][2]+seg[1][2])/2});}
  queue.sort((a,b)=>b.depth-a.depth);
  for(const p of queue){if(p.kind==='poly')paint(p);else if(p.kind==='ball'){ctx.beginPath();ctx.arc(p.p[0],p.p[1],Math.max(1,.105*p.p[2]),0,2*Math.PI);ctx.fillStyle='#ffe15b';ctx.fill();ctx.strokeStyle='#155785';ctx.lineWidth=1;ctx.stroke();}else{ctx.beginPath();ctx.moveTo(p.a[0],p.a[1]);ctx.lineTo(p.b[0],p.b[1]);ctx.strokeStyle=p.color;ctx.lineWidth=p.width;ctx.stroke();}}
 }};
}
