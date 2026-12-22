// Shared, metric shoreline model. +X points seaward; +Z along the court.
// The beach is scenery, not a collision surface. No external assets or APIs.
export const SEA=Object.freeze({minX:10,maxX:350,halfLength:350,baseX:14.8,wetWidth:1.2});
const clamp=(v,a=0,b=1)=>Math.max(a,Math.min(b,v));
const smooth=(a,b,v)=>{const q=clamp((v-a)/(b-a));return q*q*(3-2*q);};
const mix=(a,b,q)=>a+(b-a)*q;
export function shoreline(z){
 return SEA.baseX+.85*Math.sin(z*.15)+.48*Math.sin(z*.37+1.6)+.24*Math.sin(z*.79);
}
export function waterline(z,t){
 return shoreline(z)+.38*Math.sin(t*1.12+z*.14)+.12*Math.sin(t*2.1-z*.47);
}
// Shoreward travel: x decreases as t increases. Wave amplitudes are metres.
export function waves(x,z,t){
 const a=x*2.55+z*.38+t*2.05,b=x*4.35-z*1.45+t*2.9,c=x*9.2+z*6.5+t*4.6;
 return {
  height:.07*Math.sin(a)+.027*Math.sin(b)+.008*Math.sin(c),
  dx:.1785*Math.cos(a)+.11745*Math.cos(b)+.0736*Math.cos(c),
  dz:.0266*Math.cos(a)-.03915*Math.cos(b)+.052*Math.cos(c)
 };
}
export function seaSample(x,z,t){
 const d=x-waterline(z,t),wet=smooth(-SEA.wetWidth,-.08,d),cover=smooth(-.10,.20,d);
 const p=2.75*d+t*2.3+.68*Math.sin(z*.46)+.33*Math.sin(z*1.22-t*.53);
 const broken=.57+.23*Math.sin(z*3.8+t*.7)+.20*Math.sin(z*7.9-x*5.3-t*1.2);
 const swash=(1-smooth(.05,.39,Math.abs(d-.025)))*(.67+.25*Math.sin(z*2.3+t*.8));
 const breaker=Math.pow(Math.max(0,Math.cos(p)),13)*smooth(.16,.65,d)*(1-smooth(2.8,6.2,d))*clamp(broken)*.85;
 return {d,wet,cover,foam:clamp(Math.max(swash,breaker)),depth:smooth(.16,10,d),...waves(x,z,t)};
}
// Low-resolution CPU perspective shading: use the same world-space motion,
// shallow/deep gradients, foam and Fresnel sheen as the WebGL material.
export function shadeSea(sample,view,sky,sand,out){
 const {wet,cover,foam,depth,height,dx,dz}=sample, len=Math.hypot(dx,1,dz);
 const nx=-dx/len,ny=1/len,nz=-dz/len;
 const dot=clamp(nx*view[0]+ny*view[1]+nz*view[2]);
 const fresnel=.045+.66*Math.pow(1-dot,4.7);
 const light=clamp(.83+height*.9+.24*(-dx+.25*dz),.62,1.13);
 const shimmer=Math.pow(Math.max(0,1-Math.abs(dx+.12)*2.4),17)*Math.pow(1-dot,2)*.22;
 for(let c=0;c<3;c++){
  const water=mix([98,198,188][c],[18,102,148][c],depth)*light;
  const reflected=mix(water,sky[c],fresnel)+shimmer*[255,245,213][c];
  const wetSand=sand[c]*(1-wet*.40);
  out[c]=Math.round(clamp(mix(mix(wetSand,reflected,cover),[236,247,242][c],foam*.93),0,255));
 }
 return out;
}
export function seaMayBeVisible(s,w,h,fov){
 // Corner rays of the projected horizontal plane are monotonic per row;
 // visibility test can stay conservative (turning towards sea always animates).
 const half=Math.atan(w/h*Math.tan(fov*Math.PI/360));
 return Math.sin(s.yaw)>0 || Math.sin(s.yaw-half)>0 || Math.sin(s.yaw+half)>0 || s.pitch<-.5;
}
export const SEA_VERTEX=`
varying vec3 vWorld;
void main(){vec4 p=modelMatrix*vec4(position,1.);vWorld=p.xyz;gl_Position=projectionMatrix*viewMatrix*p;}
`;
export const SEA_FRAGMENT=`
uniform float seaTime;
uniform sampler2D seaSky;
uniform sampler2D seaSand;
varying vec3 vWorld;
const float PI=3.14159265359;
vec2 skyUV(vec3 r){return vec2(fract(atan(r.z,r.x)/(2.*PI)+.5),asin(clamp(r.y,-1.,1.))/PI+.5);}
void main(){
 float x=vWorld.x,z=-vWorld.z,t=seaTime;
 float shore=14.8+.85*sin(z*.15)+.48*sin(z*.37+1.6)+.24*sin(z*.79);
 float d=x-shore-.38*sin(t*1.12+z*.14)-.12*sin(t*2.1-z*.47);
 if(d < -1.2) discard;
 float wet=smoothstep(-1.2,-.08,d),cover=smoothstep(-.10,.20,d),depth=smoothstep(.16,10.,d);
 float a=x*2.55+z*.38+t*2.05,b=x*4.35-z*1.45+t*2.9,c=x*9.2+z*6.5+t*4.6;
 float height=.07*sin(a)+.027*sin(b)+.008*sin(c);
 float dx=.1785*cos(a)+.11745*cos(b)+.0736*cos(c);
 float dz=.0266*cos(a)-.03915*cos(b)+.052*cos(c);
 vec3 N=normalize(vec3(-dx,1.,dz)),V=normalize(cameraPosition-vWorld);
 float nv=clamp(dot(N,V),0.,1.);
 vec3 reflected=reflect(-V,N);reflected.y=abs(reflected.y);
 vec3 sky=texture2D(seaSky,skyUV(reflected)).rgb;
 float fresnel=.045+.66*pow(1.-nv,4.7);
 float light=clamp(.83+height*.9+.24*(-dx+.25*dz),.62,1.13);
 vec3 water=mix(vec3(.123,.565,.503),vec3(.006,.133,.297),depth)*light;
 float shimmer=pow(max(0.,1.-abs(dx+.12)*2.4),17.)*pow(1.-nv,2.)*.22;
 water=mix(water,sky,fresnel)+shimmer*vec3(1.,.92,.68);
 float p=2.75*d+t*2.3+.68*sin(z*.46)+.33*sin(z*1.22-t*.53);
 float broken=.57+.23*sin(z*3.8+t*.7)+.20*sin(z*7.9-x*5.3-t*1.2);
 float swash=(1.-smoothstep(.05,.39,abs(d-.025)))*(.67+.25*sin(z*2.3+t*.8));
 float breaker=pow(max(0.,cos(p)),13.)*smoothstep(.16,.65,d)*(1.-smoothstep(2.8,6.2,d))*clamp(broken,0.,1.)*.85;
 float foam=clamp(max(swash,breaker),0.,1.);
 vec3 sand=texture2D(seaSand,vec2(fract(x/2.),fract(z/2.))).rgb;
 vec3 color=mix(sand*(1.-wet*.40),water,cover);
 color=mix(color,vec3(.839,.93,.887),foam*.93);
 float fog=1.-exp(-pow(length(cameraPosition-vWorld)*.008,2.));
 color=mix(color,vec3(.54,.72,.76),fog);
 gl_FragColor=vec4(color,1.);
 #include <colorspace_fragment>
}
`;
