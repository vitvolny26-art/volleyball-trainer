import test from 'node:test';import assert from 'node:assert/strict';
import {EXERCISES,serviceFlight,receiveFlight,contactResult,targets,returnFlight,createBump0000Session,registerBumpAttempt} from '../public/court/training-game.mjs';
test('three exercises share physical COURT geometry and service hits nominal target',()=>{
 assert.deepEqual(EXERCISES,['serve','bump2','bump3']);
 for(const side of ['left','center','right'])for(const net of [2.24,2.43]){
  const f=serviceFlight(side,1,net);assert.equal(f.event.kind,'hit');assert.ok(f.crossing.clearance>0);
 }
 assert.notEqual(serviceFlight('left',.65,2.43).event.kind,'hit');
});
test('reception requires timed 3D contact and player alignment',()=>{
 for(const side of ['left','right']){
  const f=receiveFlight(side,1,0,2.43),p={x:side==='left'?-2.8:2.8,z:-6};
  assert.equal(contactResult(f,0,p),'missed');assert.equal(contactResult(f,1.85,p),'true');
  assert.equal(contactResult(f,1.85,{...p,z:-10}),'missed');
  const high=receiveFlight(side,5,0,2.43);assert.equal(contactResult(high,1.32,p),'missed');
 }
});
test('2-player and 3-player goals differ and successful return follows a ballistic arc',()=>{
 const two=targets('bump2','left'),three=targets('bump3','left');
 assert.notDeepEqual(two,three);assert.equal(three.x,0);
 const start={x:-2.8,y:.95,z:-5.4},f=returnFlight(start,two);
 assert.deepEqual(f.at(0),start);assert.ok(f.at(.5).y>start.y);
 const end=f.at(f.event.time);assert.ok(Math.abs(end.x-two.x)<1e-9&&Math.abs(end.z-two.z)<1e-9);
});
test('ten-attempt BUMP session counts real contacts and misses separately',()=>{
 let s=createBump0000Session();for(let i=0;i<10;i++)s=registerBumpAttempt(s,i%2?'true':'missed');
 assert.equal(s.attempts,10);assert.equal(s.trueHits,5);assert.equal(s.missed,5);assert.equal(s.complete,true);
 assert.deepEqual(registerBumpAttempt(s,'true'),s);
});
