import assert from 'node:assert/strict';
import test from 'node:test';
import {BALL,createBall,dragCoefficient,aerodynamicForces,stepBall,collideBallWithPlatform} from '../src/physics/bol002.js';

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
