// Fixed distant scenery behind the opponent baseline; not a screen overlay.
// Positive canonical Z is towards the far baseline, and +X is the sea.
export const RESORT=Object.freeze({
 file:'resort-mountains.webp',
 left:-112,right:35,depth:95,bottom:-.5,top:48.5
});
export function resortUV(s,screenX,screenY,w,h,fov){
 const focal=h/(2*Math.tan(fov*Math.PI/360));
 const sx=(screenX-w/2)/focal,sy=(h/2-screenY)/focal;
 const sn=Math.sin(s.yaw),cs=Math.cos(s.yaw),sp=Math.sin(s.pitch),cp=Math.cos(s.pitch),f=cp-sy*sp;
 const dx=sx*cs+sn*f,dy=sy*cp+sp,dz=-sx*sn+cs*f;
 if(dz<=1e-6)return null;
 const t=(RESORT.depth-s.z)/dz;if(t<=0)return null;
 const x=s.x+t*dx,y=s.y+t*dy;
 if(x<RESORT.left||x>RESORT.right||y<RESORT.bottom||y>RESORT.top)return null;
 return [(x-RESORT.left)/(RESORT.right-RESORT.left),(RESORT.top-y)/(RESORT.top-RESORT.bottom)];
}
// Shared projected texture row math for the CPU renderer. Calculate trigonometry
// once per row; the perspective division still happens per pixel.
export function resortRayRow(s,screenY,w,h,fov){
 const focal=h/(2*Math.tan(fov*Math.PI/360)),sx=(.5-w/2)/focal,sy=(h/2-screenY)/focal;
 const sn=Math.sin(s.yaw),cs=Math.cos(s.yaw),sp=Math.sin(s.pitch),cp=Math.cos(s.pitch),f=cp-sy*sp;
 return {dx:sx*cs+sn*f,dy:sy*cp+sp,dz:-sx*sn+cs*f,stepX:cs/focal,stepZ:-sn/focal};
}

const smooth=t=>{const q=Math.min(1,Math.max(0,t));return q*q*(3-2*q);};
export function resortEdgeFade(u){return smooth(u/.035)*smooth((1-u)/.055);}
export const RESORT_VERTEX=`varying vec2 vUV;void main(){vUV=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`;
export const RESORT_FRAGMENT=`
uniform sampler2D panorama;varying vec2 vUV;
void main(){
 vec4 col=texture2D(panorama,vUV);
 col.a*=smoothstep(0.,.035,vUV.x)*smoothstep(0.,.055,1.-vUV.x);
 if(col.a<.02)discard;
 gl_FragColor=col;
 #include <colorspace_fragment>
}`;
