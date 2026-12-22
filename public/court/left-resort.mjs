// Fixed 2.5D scenic cutouts on the LEFT of the regulation free zone.
// Real court coordinates and game physics are untouched.
export const LEFT_FILES=Object.freeze({palm:'resort-palm.webp',villa:'resort-villa.webp',palmCoconut:'resort-coconut-v2.webp',palmDate:'resort-date-v2.webp',palmFan:'resort-fan-v2.webp',garden:'resort-garden-v2.webp'});
const prop=(type,x,z,w,h,angle,mirror=false)=>Object.freeze({type,x,z,w,h,angle,mirror});
export const LEFT_PROPS=Object.freeze([
 prop('villa',-18.2,12.7,15.2,8.0,.48),
 prop('palmCoconut',-13.9,23.5,5.3,10.0,.38),
 prop('palm',-13.4,16.8,5.7,8.7,.55,true),
 prop('palmDate',-12.9,12.8,5.7,6.8,.25),
 prop('palmCoconut',-11.8,6.4,4.3,8.2,.60,true),
 prop('palmFan',-12.2,2.8,4.0,5.25,.65),
 prop('palmDate',-18.5,21.2,6.5,7.75,.48,true),
 // Layered living borders are all fixed outside the five-metre free zone.
 prop('garden',-11.9,2.9,3.6,2.42,.42),
 prop('garden',-12.6,7.6,4.1,2.76,.55,true),
 prop('garden',-11.7,12.7,4.0,2.69,.70),
 prop('garden',-12.4,17.7,4.5,3.03,.38,true),
 prop('garden',-16.2,10.3,5.0,3.37,.52,true),
 prop('garden',-12.8,23.4,4.2,2.83,.54)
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
