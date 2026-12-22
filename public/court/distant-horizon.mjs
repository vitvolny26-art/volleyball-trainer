// Distant landscape is an environmental horizon, not a near-camera billboard.
// The curved world-anchored arc is hundreds of metres away, never used as
// terrain/collision. Photo texture is from the existing artistic resort atlas.
export const HORIZON=Object.freeze({radius:150,start:-1.96,end:.27,bottom:-1,top:57,textureTopFraction:.76});
export function horizonUV(s,dx,dy,dz){
 const {radius,start,end,bottom,top,textureTopFraction}=HORIZON;
 const a=dx*dx+dz*dz,b=s.x*dx+s.z*dz,c=s.x*s.x+s.z*s.z-radius*radius;
 const det=b*b-a*c;if(a<1e-9||det<0)return null;
 const t=(-b+Math.sqrt(det))/a;if(t<=0)return null;
 const theta=Math.atan2(s.x+t*dx,s.z+t*dz),y=s.y+t*dy;
 if(theta<start||theta>end||y<bottom||y>top)return null;
 return [(theta-start)/(end-start),(top-y)/(top-bottom)*textureTopFraction];
}
export function horizonMesh(segments=96){
 const p=[],uv=[],indices=[];
 const {radius,start,end,bottom,top,textureTopFraction}=HORIZON;
 for(let i=0;i<=segments;i++){
  const u=i/segments,a=start+(end-start)*u,x=radius*Math.sin(a),z=-radius*Math.cos(a);
  p.push(x,bottom,z,x,top,z);uv.push(u,1-textureTopFraction,u,1);
 }
 for(let i=0;i<segments;i++){const a=i*2;indices.push(a,a+2,a+3,a,a+3,a+1);}
 return {p,uv,indices};
}
