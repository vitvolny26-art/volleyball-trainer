// Fixed 2.5D scenic cutouts on the LEFT of the regulation free zone.
// Real court coordinates and game physics are untouched.
export const LEFT_FILES=Object.freeze({palm:'resort-palm.webp',villa:'resort-villa.webp'});
const prop=(type,x,z,w,h,angle,mirror=false)=>Object.freeze({type,x,z,w,h,angle,mirror});
export const LEFT_PROPS=Object.freeze([
 prop('villa',-18.2,12.7,15.2,8.0,.48),
 prop('palm',-13.4,22,6.6,9.3,.38,true),
 prop('palm',-10.9,17.1,5.6,8.8,.38),
 prop('palm',-15.0,13.8,6.8,10.4,.62,true),
 prop('palm',-10.7,7.0,5.9,9.5,.57),
 prop('palm',-10.8,2.0,5.5,8.7,.74,true)
]);
export const SHADOW=Object.freeze({x:.5,z:-.60,y:.006});
const tangent=p=>[Math.cos(p.angle),Math.sin(p.angle)];
export function propCorners(p,shadow=false){
 const [a,b]=tangent(p),v=(u,h)=>[p.x+u*p.w*a+(shadow?SHADOW.x*h*p.h:0),shadow?SHADOW.y:h*p.h-.025,p.z+u*p.w*b+(shadow?SHADOW.z*h*p.h:0)];
 return [v(-.5,0),v(.5,0),v(.5,1),v(-.5,1)];
}
export function propUV(p,s,dx,dy,dz){
 const [a,b]=tangent(p),nx=-b,nz=a,den=nx*dx+nz*dz;
 if(Math.abs(den)<1e-8)return null;
 const t=(nx*(p.x-s.x)+nz*(p.z-s.z))/den;
 if(t<=0)return null;
 const x=s.x+t*dx-p.x,z=s.z+t*dz-p.z,h=s.y+t*dy+.025;
 let u=(x*a+z*b)/p.w+.5,v=1-h/p.h;
 if(u<0||u>1||v<0||v>1)return null;
 if(p.mirror)u=1-u;
 return [u,v,t];
}
export function shadowUV(p,x,z){
 const [a,b]=tangent(p),ax=a*p.w,az=b*p.w,bx=SHADOW.x*p.h,bz=SHADOW.z*p.h;
 const det=ax*bz-az*bx;if(Math.abs(det)<1e-8)return null;
 const dx=x-p.x,dz=z-p.z;
 let u=(dx*bz-dz*bx)/det+.5;
 const h=(ax*dz-az*dx)/det,v=1-h;
 if(u<0||u>1||v<0||v>1)return null;
 if(p.mirror)u=1-u;
 return [u,v];
}
export function blendPixel(out,i,r,g,b,a){
 if(a<=0)return;
 const old=out[i+3]/255,next=a+old*(1-a);
 out[i]=(r*a+out[i]*old*(1-a))/next;
 out[i+1]=(g*a+out[i+1]*old*(1-a))/next;
 out[i+2]=(b*a+out[i+2]*old*(1-a))/next;
 out[i+3]=255*next;
}
