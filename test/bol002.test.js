import assert from 'node:assert/strict';
import test from 'node:test';
import {BALL,createBall,dragCoefficient,aerodynamicForces,stepBall,collideBallWithPlatform,collideBallWithNet,applyContactProfile,collideBallWithFloor,decaySpin} from '../src/physics/bol002.js';

test('BOL002 uses official-scale SI ball constants',()=>{assert.equal(BALL.mass,.270);assert.equal(BALL.radius,.105);});
test('drag coefficient changes through drag crisis',()=>{assert.ok(dragCoefficient(5)>.45);assert.ok(dragCoefficient(25)<.2);});
test('drag opposes motion and Magnus is perpendicular to velocity',()=>{const f=aerodynamicForces({velocity:{x:15,y:0,z:0},angularVelocity:{x:0,y:0,z:30}});assert.ok(f.drag.x<0);assert.ok(Math.abs(f.magnus.x)<1e-9);});
test('float force is deterministic for the same time and seed',()=>{const s={velocity:{x:12,y:0,z:0},angularVelocity:{x:.5,y:.5,z:.5}};assert.deepEqual(aerodynamicForces(s,{time:1,seed:7}).float,aerodynamicForces(s,{time:1,seed:7}).float);});
test('fixed step changes velocity under gravity and air forces',()=>{const a=stepBall(createBall({velocity:{x:15,y:4,z:0}}),1/120);assert.ok(a.velocity.y<4);assert.ok(a.velocity.x<15);});
test('moving forearm platform reflects descending ball using surface velocity once',()=>{
 const state=createBall({position:{x:0,y:1.04,z:0},velocity:{x:0,y:-4,z:0}});
 const result=collideBallWithPlatform(state,{position:{x:0,y:.9,z:0},velocity:{x:1,y:0,z:0},normal:{x:0,y:1,z:0},radius:.08},1/120);
 assert.equal(result.hit,true);assert.ok(result.state.velocity.y>0);assert.equal(result.state.velocity.x,0);
});
test('platform contact misses when the ball is moving away or outside the sweep',()=>{
 const platform={position:{x:0,y:.9,z:0},velocity:{x:0,y:0,z:0},normal:{x:0,y:1,z:0},radius:.08};
 assert.equal(collideBallWithPlatform(createBall({position:{x:0,y:1.04,z:0},velocity:{x:0,y:2,z:0}}),platform,1/120).hit,false);
 assert.equal(collideBallWithPlatform(createBall({position:{x:2,y:1.04,z:0},velocity:{x:0,y:-4,z:0}}),platform,1/120).hit,false);
});
test('net contact reflects the ball instead of freezing it',()=>{
 const state=createBall({position:{x:0,y:2,z:-.12},velocity:{x:1,y:0,z:8}});
 const result=collideBallWithNet(state,{height:2.43,halfWidth:4.25},1/60);
 assert.equal(result.hit,true);assert.ok(result.state.velocity.z<0);assert.ok(result.state.velocity.x<1);assert.ok(result.state.position.z<0);
});
test('ball above net or outside antennas passes without net collision',()=>{
 const high=createBall({position:{x:0,y:3,z:-.12},velocity:{x:0,y:0,z:8}});
 const wide=createBall({position:{x:5,y:2,z:-.12},velocity:{x:0,y:0,z:8}});
 assert.equal(collideBallWithNet(high,{height:2.43,halfWidth:4.25},1/60).hit,false);
 assert.equal(collideBallWithNet(wide,{height:2.43,halfWidth:4.25},1/60).hit,false);
});
test('contact profiles produce different training outputs',()=>{
 const state=createBall({velocity:{x:0,y:-4,z:0}}), contact={normal:{x:0,y:1,z:0},velocity:{x:0,y:0,z:0},spin:{x:0,y:0,z:20}};
 const bump=applyContactProfile(state,contact,'BUMP'), set=applyContactProfile(state,contact,'SET'), serve=applyContactProfile(state,contact,'SERVE');
 assert.ok(serve.velocity.y>set.velocity.y);assert.ok(set.velocity.y>bump.velocity.y);assert.ok(serve.angularVelocity.z>set.angularVelocity.z);assert.throws(()=>applyContactProfile(state,contact,'UNKNOWN'),RangeError);
});
test('floor collision bounces and loses horizontal energy',()=>{
 const state=createBall({position:{x:0,y:.08,z:0},velocity:{x:4,y:-3,z:2},angularVelocity:{x:0,y:20,z:0}});
 const result=collideBallWithFloor(state,{y:0});
 assert.equal(result.hit,true);assert.equal(result.state.position.y,BALL.radius);assert.ok(result.state.velocity.y>0);assert.ok(result.state.velocity.x<4);assert.ok(result.state.angularVelocity.y<20);
});
test('floor collision ignores ascending or airborne ball',()=>{
 const state=createBall({position:{x:0,y:1,z:0},velocity:{x:0,y:2,z:0}});
 assert.equal(collideBallWithFloor(state).hit,false);
});
test('spin decays exponentially and remains deterministic',()=>{
 const state=createBall({angularVelocity:{x:0,y:20,z:0}}), a=decaySpin(state,1), b=decaySpin(state,1);
 assert.ok(a.angularVelocity.y<20);assert.deepEqual(a,b);
});
