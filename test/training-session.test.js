import assert from 'node:assert/strict';
import test from 'node:test';
import {createTrainingSession,createAttempt,resolveAttempt} from '../src/exercises/training-session.js';

test('training creates deterministic attempt configuration',()=>{
 const session=createTrainingSession('BUMP',3,7), a=createAttempt(session,()=>.5);
 assert.equal(a.speed,13);assert.equal(a.requiredSteps,2);assert.deepEqual(a.target,{x:0,z:4});
});
test('successful contact requires timing, position, aim and strength',()=>{
 const session=createTrainingSession('SET',1), attempt=createAttempt(session,()=>.5);
 const result=resolveAttempt(session,attempt,{contact:true,contactTime:.05,steps:0,aim:attempt.target,holdDuration:.6});
 assert.equal(result.success,true);assert.equal(result.next.wins,1);
});
test('missed contact and wrong position are scored as losses',()=>{
 const session=createTrainingSession('BUMP',3), attempt=createAttempt(session,()=>.5);
 const miss=resolveAttempt(session,attempt,{contact:false});
 assert.equal(miss.reason,'missed_contact');assert.equal(miss.next.losses,1);
 const wrong=resolveAttempt(session,attempt,{contact:true,contactTime:0,steps:0,aim:attempt.target,holdDuration:1});
 assert.equal(wrong.reason,'wrong_position');
});
test('session ends at 15 wins or 15 losses',()=>{
 let session=createTrainingSession('SERVE',1),attempt=createAttempt(session,()=>.5);
 for(let i=0;i<15;i++)session=resolveAttempt(session,attempt,{contact:true,contactTime:0,steps:0,aim:attempt.target,holdDuration:1}).next;
 assert.equal(session.wins,15);assert.equal(session.finished,true);assert.throws(()=>createAttempt(session),/already finished/);
});
