export const BUMP0000_ID='BUMP0000';
export function createForearmPlatform({x=0,y=.85,radius=.28,confidence=1}={}){if(![x,y,radius,confidence].every(Number.isFinite)||radius<=0)throw new RangeError('Invalid forearm platform');return{x,y,radius,confidence}}
function distanceToSegment(p,a,b){const dx=b.x-a.x,dy=b.y-a.y,l=dx*dx+dy*dy;if(!l)return Math.hypot(p.x-a.x,p.y-a.y);const t=Math.max(0,Math.min(1,((p.x-a.x)*dx+(p.y-a.y)*dy)/l));return Math.hypot(p.x-(a.x+t*dx),p.y-(a.y+t*dy))}
export function sweptPlatformCollision(a,b,platform,ballRadius=.11){const distance=distanceToSegment(platform,a,b);return{hit:distance<=platform.radius+ballRadius,distance}}
export function classifyBumpContact({collision,platform,ball,minY=.65,maxY=1.15,minConfidence=.55}={}){if(!collision?.hit)return'missed';if(platform.confidence<minConfidence||platform.y<minY||platform.y>maxY||!Number.isFinite(ball?.vy)||ball.vy>=0)return'false';return'true'}
export function createBump0000Session(targetAttempts=10){return{id:BUMP0000_ID,targetAttempts,attempts:0,trueHits:0,missed:0,falseHits:0,complete:false}}
export function registerBumpAttempt(session,result){if(session.complete)return session;const key=result==='true'?'trueHits':result==='missed'?'missed':'falseHits';const next={...session,attempts:session.attempts+1,[key]:session[key]+1};return{...next,complete:next.attempts>=next.targetAttempts}}
