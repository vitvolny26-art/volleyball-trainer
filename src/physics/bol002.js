// BOL002: переносимое детерминированное ядро аэродинамики мяча.
// Единицы SI; не зависит от DOM, Canvas или Unity.
export const BALL = Object.freeze({
  mass: 0.270,
  radius: 0.105,
  airDensity: 1.225,
  gravity: 9.81,
  area: Math.PI * 0.105 ** 2,
  viscosity: 1.516e-5,
});

const finite = v => Number.isFinite(v);
const vec = (x=0,y=0,z=0) => ({x,y,z});
const add = (a,b) => vec(a.x+b.x,a.y+b.y,a.z+b.z);
const scale = (a,s) => vec(a.x*s,a.y*s,a.z*s);
const cross = (a,b) => vec(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
const length = a => Math.hypot(a.x,a.y,a.z);
const normalize = a => { const n=length(a)||1; return scale(a,1/n); };
const dot = (a,b) => a.x*b.x+a.y*b.y+a.z*b.z;

export function dragCoefficient(speed, ball=BALL) {
  if(!finite(speed)||speed<0) throw new RangeError('Invalid speed');
  const re=speed*2*ball.radius/ball.viscosity;
  if(re<=1e5)return .50;
  if(re>=2.8e5)return .17;
  const t=(re-1e5)/(1.8e5);
  return .50+(.17-.50)*(t*t*(3-2*t));
}

export function aerodynamicForces(state, params={}) {
  const ball={...BALL,...params};
  const velocity=state.velocity, spin=state.angularVelocity||vec();
  const speed=length(velocity);
  if(![velocity.x,velocity.y,velocity.z,spin.x,spin.y,spin.z].every(finite))throw new RangeError('Invalid ball state');
  if(speed<1e-8)return {drag:vec(),magnus:vec(),float:vec(),total:vec(),speed,cd:dragCoefficient(0,ball)};
  const cd=params.cd??dragCoefficient(speed,ball);
  const drag=scale(velocity,-.5*ball.airDensity*ball.area*cd*speed/ball.mass);
  const spinRate=length(spin), spinRatio=spinRate*ball.radius/speed;
  const cl=Math.min(params.clMax??.25,(params.clSlope??.35)*spinRatio);
  const magnus=spinRate<1e-8?vec():scale(cross(spin,velocity),.5*ball.airDensity*ball.area*cl/(spinRate*ball.mass));
  const float=spinRate<(params.floatSpinThreshold??3)&&speed>3
    ? vec(Math.sin((params.time??0)*2.1+(params.seed??0))*0.15,Math.sin((params.time??0)*1.7+1.3)*0.08,Math.cos((params.time??0)*1.9+(params.seed??0))*0.15)
    : vec();
  return {drag,magnus,float,total:add(add(drag,magnus),float),speed,cd};
}

export function stepBall(state,dt,params={}) {
  if(!state||!finite(dt)||dt<=0)throw new RangeError('Invalid timestep');
  const force=aerodynamicForces(state,{...params,time:(params.time??0)+dt});
  const acceleration=add(vec(0,-BALL.gravity,0),force.total);
  const velocity=add(state.velocity,scale(acceleration,dt));
  return {...state,position:add(state.position,scale(velocity,dt)),velocity,time:(state.time??0)+dt,forces:force};
}

export function createBall(overrides={}) {
  return {position:vec(0,2,0),velocity:vec(),angularVelocity:vec(),time:0,...overrides};
}

// Swept contact against a moving cylindrical forearm platform. The platform
// velocity is used as the contact-surface velocity exactly once.
export function collideBallWithPlatform(state, platform, dt, options={}) {
  if(!state||!platform||!finite(dt)||dt<=0)throw new RangeError('Invalid contact state');
  const normal=normalize(platform.normal??vec(0,1,0));
  const center=platform.position??vec();
  const radius=(platform.radius??.16)+BALL.radius;
  const relativeVelocity=add(state.velocity,scale(platform.velocity??vec(),-1));
  const startOffset=add(state.position,scale(center,-1));
  const endOffset=add(add(state.position,scale(state.velocity,dt)),scale(add(center,scale(platform.velocity??vec(),dt)),-1));
  const nearStart=length(startOffset)<=radius;
  const nearEnd=length(endOffset)<=radius;
  const approaching=dot(relativeVelocity,normal)<0;
  if(!approaching||(!nearStart&&!nearEnd))return {hit:false,state};
  const restitution=options.restitution??.28;
  const surfaceVelocity=platform.velocity??vec();
  const normalRelative=dot(add(state.velocity,scale(surfaceVelocity,-1)),normal);
  const resolvedRelative=add(add(state.velocity,scale(surfaceVelocity,-1)),scale(normal,-(1+restitution)*normalRelative));
  return {hit:true,state:{...state,position:add(center,scale(normal,radius)),velocity:add(resolvedRelative,surfaceVelocity),time:state.time??0}};
}

export function collideBallWithNet(state, net, dt, options={}) {
  if(!state||!net||!finite(dt)||dt<=0)throw new RangeError('Invalid net contact state');
  const radius=BALL.radius, height=net.height??2.43, halfWidth=net.halfWidth??4.25;
  const next=add(state.position,scale(state.velocity,dt));
  const crossing=(state.position.z-radius<=0&&next.z+radius>=0)||(state.position.z+radius>=0&&next.z-radius<=0);
  const nearNet=Math.abs(next.x)<=halfWidth+radius&&next.y<=height+radius&&next.y>=0;
  if(!crossing||!nearNet)return {hit:false,state};
  const restitution=options.restitution??.28;
  const friction=options.friction??.12;
  const velocity={x:state.velocity.x*(1-friction),y:state.velocity.y,z:-state.velocity.z*restitution};
  const side=state.position.z<0?-1:1;
  return {hit:true,state:{...state,position:{...state.position,z:side*(radius+.001)},velocity}};
}

export const CONTACT_PROFILES=Object.freeze({
  SERVE:Object.freeze({restitution:.86,minSpeed:8,maxSpeed:32,spinScale:1.0,verticalBias:.92}),
  SET:Object.freeze({restitution:.62,minSpeed:2.5,maxSpeed:12,spinScale:.35,verticalBias:.72}),
  BUMP:Object.freeze({restitution:.48,minSpeed:3,maxSpeed:16,spinScale:.2,verticalBias:.58}),
});

export function applyContactProfile(state, contact, profile='BUMP', options={}) {
  const config={...CONTACT_PROFILES[profile],...options};
  if(!CONTACT_PROFILES[profile]||!state||!contact)throw new RangeError('Invalid contact profile');
  const normal=normalize(contact.normal??vec(0,1,0));
  const handVelocity=contact.velocity??vec();
  const incoming=add(state.velocity,scale(handVelocity,-1));
  const normalSpeed=Math.max(0,-dot(incoming,normal));
  const requested=Math.max(config.minSpeed,normalSpeed*(1+config.restitution));
  const speed=Math.min(config.maxSpeed,requested);
  const outgoing=add(handVelocity,scale(normal,speed));
  const horizontal=vec(outgoing.x,0,outgoing.z);
  const lifted=add(horizontal,vec(0,speed*config.verticalBias,0));
  return {...state,velocity:scale(normalize(lifted),Math.min(config.maxSpeed,length(lifted))),angularVelocity:scale(contact.spin??vec(),config.spinScale)};
}

export function collideBallWithFloor(state, floor={y:0}, options={}) {
  if(!state||!floor||!finite(floor.y))throw new RangeError('Invalid floor contact state');
  const radius=options.radius??BALL.radius;
  if(state.position.y-radius>floor.y||state.velocity.y>=0)return {hit:false,state};
  const restitution=options.restitution??.58, friction=options.friction??.32;
  const velocity={x:state.velocity.x*(1-friction),y:-state.velocity.y*restitution,z:state.velocity.z*(1-friction)};
  const angularVelocity=scale(state.angularVelocity??vec(),1-(options.spinLoss??.18));
  return {hit:true,state:{...state,position:{...state.position,y:floor.y+radius},velocity,angularVelocity}};
}

export function decaySpin(state,dt,coefficient=.003) {
  if(!state||!finite(dt)||dt<0||!finite(coefficient)||coefficient<0)throw new RangeError('Invalid spin decay');
  return {...state,angularVelocity:scale(state.angularVelocity??vec(),Math.exp(-coefficient*dt))};
}
