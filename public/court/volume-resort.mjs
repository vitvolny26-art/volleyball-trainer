// Canonical coordinates, metres; decorative models only. The physical court,
// net, trainer ball, camera movement and marine shoreline retain their own models.
export const MODEL_NAMES=Object.freeze(['villa','palm','palms','cliff','flowers','fern','hill','hotel']);
const prop=(type,x,z,height,angle=0)=>Object.freeze({type,x,z,height,angle});
export const VOLUME_PROPS=Object.freeze([
 // Broad hills surround the land side and taper towards the right-hand ocean.
 prop('hill',-73,78,40,.35), prop('hill',-35,85,54,-.48),
 prop('hill',-39,46,26,.75),prop('hill',-80,25,48,.20),
 prop('hill',-68,-39,36,-.7),prop('cliff',-43,66,21,.14),
 prop('cliff',-63,-3,19,1.15),
 // Three building types and silhouettes, outside the five metre free zone.
 prop('villa',-22,13,9.3,.55),prop('villa',-34,35,10.6,-.38),
 prop('hotel',-13,40,13.8,.22),prop('hotel',.5,53,18.5,-.4),
 prop('villa',12,48,8.5,.20),prop('hotel',-26,53,11.8,.56),
 prop('palm',-13,3,8.4,.46),prop('palms',-16,9,7.2,-.45),
 prop('palm',-12.6,17,9.3,1.5),prop('palms',-15,23,9.1,2.1),
 prop('palm',-22,27,10.2,-.82),prop('palms',-12.9,-8,6.6,2.7),
 ...Array.from({length:9},(_,i)=>prop(i%2?'fern':'flowers',-11.2-(i%3)*1.3,-4+i*3.1,1.15+(i%3)*.32,i*1.17)),
 ...Array.from({length:10},(_,i)=>prop(i%2?'palm':'palms',-24-((i*13)%14),28+i*2.7,5.6+(i%5)*.8,i*1.9)),
 ...Array.from({length:12},(_,i)=>prop(i%2?'fern':'flowers',-18-((i*13)%15),24+i*2.1,1.3+(i%4)*.2,i*1.23))
]);
export function volumePoint(p,x,y,z){
 const cs=Math.cos(p.angle),sn=Math.sin(p.angle);
 return [p.x+(cs*x-sn*z)*p.height,y*p.height,p.z+(sn*x+cs*z)*p.height];
}
// GPU model placement uses identical normalization: glTF Y up, positive
// world canonical Z ahead mapped to negative renderer Z.
export function fitValues(bounds,p){
 const h=bounds.max.y-bounds.min.y;if(!(h>0))throw new Error('Empty model bounds');
 const s=p.height/h;
 return {scale:s,x:-(bounds.min.x+bounds.max.x)/2*s,y:-bounds.min.y*s,z:-(bounds.min.z+bounds.max.z)/2*s};
}
// In software rendering, photo assets remain a high-detail eye-level
// representation. Actual 3D source mesh proxies take over for overview and
// side/back views where a photograph would expose its edge.
export function useVolumeProxy(s){return s.y>=3.2||Math.abs(s.yaw)>.60||s.z>2;}
export function transformedFaces(data){
 const faces=[];
 for(const p of VOLUME_PROPS){
  const m=data[p.type];if(!m?.triangles)throw Error('Missing 3D proxy '+p.type);
  for(const t of m.triangles){
   const v=[0,3,6].map(i=>volumePoint(p,t[i],t[i+1],t[i+2]));
   const a=v[1].map((x,i)=>x-v[0][i]),b=v[2].map((x,i)=>x-v[0][i]),n=[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
   const len=Math.hypot(...n);if(len<1e-8)continue;
   const shade=.77+.23*Math.max(0,(-.45*n[0]+.83*n[1]+.3*n[2])/len);
   faces.push({vertices:v,color:'rgb('+t.slice(9,12).map(x=>Math.max(0,Math.min(255,Math.round(x*shade)))).join(',')+')'});
  }
 }
 return faces;
}
