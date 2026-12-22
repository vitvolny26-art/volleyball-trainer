import assert from 'node:assert/strict';
import test from 'node:test';
import {BALL,createBall,dragCoefficient,aerodynamicForces,stepBall} from '../src/physics/bol002.js';

test('BOL002 uses official-scale SI ball constants',()=>{assert.equal(BALL.mass,.270);assert.equal(BALL.radius,.105);});
test('drag coefficient changes through drag crisis',()=>{assert.ok(dragCoefficient(5)>.45);assert.ok(dragCoefficient(25)<.2);});
test('drag opposes motion and Magnus is perpendicular to velocity',()=>{const f=aerodynamicForces({velocity:{x:15,y:0,z:0},angularVelocity:{x:0,y:0,z:30}});assert.ok(f.drag.x<0);assert.ok(Math.abs(f.magnus.x)<1e-9);});
test('float force is deterministic for the same time and seed',()=>{const s={velocity:{x:12,y:0,z:0},angularVelocity:{x:.5,y:.5,z:.5}};assert.deepEqual(aerodynamicForces(s,{time:1,seed:7}).float,aerodynamicForces(s,{time:1,seed:7}).float);});
test('fixed step changes velocity under gravity and air forces',()=>{const a=stepBall(createBall({velocity:{x:15,y:4,z:0}}),1/120);assert.ok(a.velocity.y<4);assert.ok(a.velocity.x<15);});
