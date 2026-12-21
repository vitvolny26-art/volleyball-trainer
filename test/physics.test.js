import assert from 'node:assert/strict';
import { createBall, stepBall, collideBallWithHand } from '../src/physics/ball.js';

const bounds = { left: .04, right: .96, top: .05, bottom: .95 };
let ball = stepBall(createBall({ x: .95, vx: .2 }), .1, bounds);
assert.equal(ball.x, .96);
assert.ok(ball.vx < 0, 'wall collision must reverse horizontal velocity');

const hit = collideBallWithHand(createBall({ x: .52, y: .5 }), { x: .5, y: .5, radius: .1, vx: 1, vy: 0 });
assert.equal(hit.hit, true);
assert.ok(hit.ball.vx > 0, 'hand collision must produce outgoing velocity');

const miss = collideBallWithHand(createBall(), { x: .9, y: .9, radius: .01, vx: 1, vy: 0 });
assert.equal(miss.hit, false);
console.log('physics tests PASS');
