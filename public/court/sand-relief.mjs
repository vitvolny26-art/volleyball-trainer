// Visual-only relief: baked from a deterministic height field in world metres.
// No changes to the flat regulation surface or its collision/ball physics.
export const RELIEF_METERS=32;
export const RELIEF_SIZE=1024;
const TAU=Math.PI*2;
const clamp=(a,lo,hi)=>Math.max(lo,Math.min(hi,a));
const wrap=(n,s)=>((n%s)+s)%s;
export function reliefPixels(size=RELIEF_SIZE){
 const height=new Float32Array(size*size),step=RELIEF_METERS/size;
 let seed=549329;
 const rnd=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;};
 // Several wind directions, different scales and curved/irregular ridges.
 for(let y=0;y<size;y++)for(let x=0;x<size;x++){
  const u=x/size*TAU,v=y/size*TAU;
  const variation=.55+.45*Math.sin(u*3-v*2+1.5*Math.sin(v*4));
  const ripples=Math.sin(26*u+31*v+2.4*Math.sin(u*5-v*4)+1.4*Math.sin(v*11));
  const fine=Math.sin(59*u+39*v+1.8*Math.sin(u*7+v*4));
  height[y*size+x]=.017*Math.sin(5*u+3*v+1.9*Math.sin(v*4))+.006*variation*ripples+.0025*fine+.0012*(rnd()-.5);
 }
 // Clusters of worn bare footprints, with rounded toes, heel, arch and raised
 // displaced-sand lips. The relief is small (mm/cm), not geometric holes.
 const stamp=(wx,wz,angle,depth,scale)=>{
  const cx=(wx/RELIEF_METERS+.5)*size,cy=(wz/RELIEF_METERS+.5)*size,r=Math.ceil(.235*scale/step);
  const cs=Math.cos(angle),sn=Math.sin(angle);
  for(let y=Math.floor(cy)-r;y<=Math.floor(cy)+r;y++)for(let x=Math.floor(cx)-r;x<=Math.floor(cx)+r;x++){
   const dx=(x-cx)*step/scale,dz=(y-cy)*step/scale;
   const a=dx*cs-dz*sn,b=dx*sn+dz*cs;
   const heel=Math.hypot(a/.052,(b+.077)/.073);
   const fore=Math.hypot((a+.009)/.063,(b-.057)/.095);
   const arch=Math.hypot((a+.016)/.041,(b+.004)/.073);
   const d=Math.min(heel,fore,arch);
   if(d>1.4)continue;
   const i=wrap(y,size)*size+wrap(x,size);
   const hollow=Math.max(0,1-d*d);
   const rim=Math.exp(-Math.pow((d-1.02)/.19,2));
   height[i]+=depth*(-hollow*.93+rim*.24);
  }
 };
 for(let trail=0;trail<11;trail++){
  let x=-7.2+rnd()*14.4,z=-12+rnd()*24,heading=rnd()*TAU;
  const n=3+Math.floor(rnd()*6);
  for(let i=0;i<n;i++){
   const side=(i%2===0?1:-1)*(.10+rnd()*.035);
   stamp(x+Math.cos(heading)*side,z-Math.sin(heading)*side,heading+(rnd()-.5)*.38,.009+rnd()*.012,.83+rnd()*.31);
   heading+=(rnd()-.5)*.72;x+=Math.sin(heading)*(.42+rnd()*.33);z+=Math.cos(heading)*(.42+rnd()*.33);
  }
 }
 const out=new Uint8Array(size*size*4);
 for(let y=0;y<size;y++)for(let x=0;x<size;x++){
  const h=height[y*size+x],u=x/size*TAU,v=y/size*TAU;
  const dx=(height[y*size+wrap(x+1,size)]-height[y*size+wrap(x-1,size)])/(2*step);
  const dz=(height[wrap(y+1,size)*size+x]-height[wrap(y-1,size)*size+x])/(2*step);
  const light=clamp(1+(.50*dx-.60*dz)*1.12+Math.min(0,h)*2.8+.046*Math.sin(7*u+3*v)+.036*Math.sin(3*u-5*v),.67,1.32);
  const p=4*(y*size+x);
  out[p]=out[p+1]=out[p+2]=Math.round((light-.65)/.70*255);out[p+3]=255;
 }
 return out;
}
export function reliefIndex(x,z,size=RELIEF_SIZE){
 const u=x/RELIEF_METERS+.5,v=z/RELIEF_METERS+.5;
 return 4*(Math.floor((v-Math.floor(v))*size)*size+Math.floor((u-Math.floor(u))*size));
}
export function reliefMultiplier(value){return .65+value/255*.70;}
export function reliefSample(pixels,x,z,size=RELIEF_SIZE){
 const u=x/RELIEF_METERS+.5,v=z/RELIEF_METERS+.5,q=(u-Math.floor(u))*size,r=(v-Math.floor(v))*size;
 const ix=Math.floor(q),iz=Math.floor(r),fx=q-ix,fz=r-iz,jx=(ix+1)%size,jz=(iz+1)%size;
 return (pixels[4*(iz*size+ix)]*(1-fx)+pixels[4*(iz*size+jx)]*fx)*(1-fz)+(pixels[4*(jz*size+ix)]*(1-fx)+pixels[4*(jz*size+jx)]*fx)*fz;
}
