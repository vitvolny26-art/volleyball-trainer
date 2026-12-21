import assert from 'node:assert/strict';
import { createTenHitSession, registerHit, registerMiss, sessionAccuracy } from '../src/exercises/ten-hit-session.js';

let session = createTenHitSession();
for (let i = 0; i < 9; i++) session = registerHit(session);
assert.equal(session.complete, false);
session = registerMiss(session);
assert.equal(session.misses, 1);
session = registerHit(session);
assert.equal(session.complete, true);
assert.equal(session.hits, 10);
assert.equal(session.attempts, 11);
assert.equal(sessionAccuracy(session), 10 / 11);
assert.deepEqual(registerHit(session), session, 'completed session must be immutable');
console.log('ten-hit session tests PASS');
