import {createServe,GRAVITY,BALL_RADIUS,BEACH_COURT} from '../serve-physics.mjs';
import {launchVector} from '../court-view.mjs';
import {createForearmPlatform,sweptPlatformCollision,classifyBumpContact,createBump0000Session,registerBumpAttempt} from '../bump0000.js';
export {createBump0000Session,registerBumpAttempt};
export const EXERCISES=['serve','bump2','bump3'];
export const playerX=p=>({left:-2.8,center:0,right:2.8}[p]??0);
export function targets(mode,side){
 const x=playerX(side);
 if(mode==='serve')return {x:x>0?-2.5:2.5,z:6.5,radius:1.05};
 if(mode==='bump2')return {x:x>0?-2.4:2.4,z:-4.4,radius:.8};
 return {x:0,z:-2.1,radius:.8};
}
const targetPolygon=t=>Array.from({length:48},(_,i)=>{const a=i*Math.PI/24;return[t.x+Math.cos(a)*t.radius,t.z+Math.sin(a)*t.radius];});
export function serviceFlight(side,power,netHeight){
 const target=targets('serve',side),start={x:playerX(side),y:2.35,z:-8.5};
 return createServe({...start,...launchVector(start,target,power),target:targetPolygon(target),court:{...BEACH_COURT,netHeight}});
}
export function receiveFlight(side,level,attempt,netHeight){
 const player=playerX(side),difficulty=Math.max(1,Math.min(5,level)),offset=[0,.25,.8,1.3,1.9][difficulty-1]*(attempt%2?1:-1);
 const start={x:0,y:2.35,z:-7.5},aim={x:Math.max(-3.55,Math.min(3.55,player+offset)),y:.95,z:5.4};
 // Same validated net/ground physics as SERVE, reverse only the Z axis.
 const time=[1.85,1.7,1.55,1.42,1.32][difficulty-1],lift=(aim.y-start.y+.5*GRAVITY*time*time)/time;
 const f=createServe({...start,vx:(aim.x-start.x)/time,vy:lift,vz:(aim.z-start.z)/time,court:{...BEACH_COURT,netHeight}});
 return {event:f.event,velocityY:t=>lift-GRAVITY*t,at(t){const p=f.at(t);return {...p,z:-p.z};}};
}
export function contactResult(f,t,player){
 if(t<0||t>f.event.time)return 'missed';
 const a=f.at(Math.max(0,t-.07)),b=f.at(t),p={x:player.x+Math.sin(player.yaw??0)*.6,y:.95,z:player.z+Math.cos(player.yaw??0)*.6};
 const plat=createForearmPlatform({x:p.x,y:p.y,radius:.32,confidence:1});
 const xy=sweptPlatformCollision(a,b,plat,BALL_RADIUS);
 const d={x:b.x-a.x,y:b.y-a.y,z:b.z-a.z},l=d.x*d.x+d.y*d.y+d.z*d.z;
 const tau=l?Math.max(0,Math.min(1,((p.x-a.x)*d.x+(p.y-a.y)*d.y+(p.z-a.z)*d.z)/l)):0;
 const distance=Math.hypot(a.x+d.x*tau-p.x,a.y+d.y*tau-p.y,a.z+d.z*tau-p.z);
 return classifyBumpContact({collision:{hit:xy.hit&&distance<=plat.radius+BALL_RADIUS},platform:plat,ball:{vy:f.velocityY(t)}});
}
export function returnFlight(start,target){
 const t=1.05,y=1.35,vx=(target.x-start.x)/t,vz=(target.z-start.z)/t,vy=(y-start.y+.5*GRAVITY*t*t)/t;
 return {event:{kind:'hit',time:t},at(s){s=Math.min(t,Math.max(0,s));return{x:start.x+vx*s,y:start.y+vy*s-.5*GRAVITY*s*s,z:start.z+vz*s};}};
}
