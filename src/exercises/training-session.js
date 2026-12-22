export const TRAINING_MODES=Object.freeze({
  SERVE:Object.freeze({name:'Подача',contact:'SERVE',timeWindow:.16,moveRequired:0,targetTolerance:.12}),
  SET:Object.freeze({name:'Пас',contact:'SET',timeWindow:.22,moveRequired:0,targetTolerance:.20}),
  BUMP:Object.freeze({name:'Приём',contact:'BUMP',timeWindow:.18,moveRequired:0,targetTolerance:.16}),
});

export const DIFFICULTY=Object.freeze({
  1:Object.freeze({speed:7,positionError:0,moveRequired:0, reaction:1.6}),
  2:Object.freeze({speed:10,positionError:.8,moveRequired:1, reaction:1.1}),
  3:Object.freeze({speed:13,positionError:1.6,moveRequired:2, reaction:.82}),
  4:Object.freeze({speed:17,positionError:2.4,moveRequired:3, reaction:.64}),
  5:Object.freeze({speed:21,positionError:3.2,moveRequired:4, reaction:.48}),
});

const clamp=(v,min,max)=>Math.max(min,Math.min(max,v));

export function createTrainingSession(mode='BUMP',level=1,seed=1){
  if(!TRAINING_MODES[mode]||!DIFFICULTY[level])throw new RangeError('Invalid training configuration');
  return {mode,level,seed,attempts:0,wins:0,losses:0,finished:false,history:[]};
}

export function createAttempt(session,random=()=>.5){
  if(session.finished)throw new Error('Training already finished');
  const difficulty=DIFFICULTY[session.level], mode=TRAINING_MODES[session.mode];
  const offset=(random()-.5)*2*difficulty.positionError;
  const target={x:clamp(offset,-3.6,3.6),z:random()*5+1.5};
  return {target,speed:difficulty.speed,reaction:difficulty.reaction,requiredSteps:difficulty.moveRequired,timeWindow:mode.timeWindow};
}

export function resolveAttempt(session,attempt,input={}){
  if(session.finished)throw new Error('Training already finished');
  const timingError=Math.abs(input.contactTime??Infinity);
  const aimError=Math.hypot((input.aim?.x??99)-attempt.target.x,(input.aim?.z??99)-attempt.target.z);
  const steps=Math.max(0,input.steps??0);
  const strength=clamp(input.holdDuration??0,0,1);
  const timingOk=timingError<=attempt.timeWindow;
  const movementOk=steps>=attempt.requiredSteps;
  const aimOk=aimError<=.9;
  const success=Boolean(input.contact&&timingOk&&movementOk&&aimOk&&strength>=.12);
  const next={...session,attempts:session.attempts+1,wins:session.wins+(success?1:0),losses:session.losses+(success?0:1)};
  next.finished=next.wins>=15||next.losses>=15;
  next.history=[...session.history,{success,timingOk,movementOk,aimOk,aimError,steps,strength}];
  return {success,next,reason:success?'success':!input.contact?'missed_contact':!timingOk?'late_or_early':!movementOk?'wrong_position':!aimOk?'bad_direction':'weak_contact'};
}
