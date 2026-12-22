/* global document, performance, requestAnimationFrame */
import {EXERCISES,targets,serviceFlight,receiveFlight,contactResult,returnFlight,createBump0000Session,registerBumpAttempt} from './training-game.mjs';
export function mountTraining({camera,position,visual,netHeight}){
 const mode=document.querySelector('#exercise-mode'),side=document.querySelector('#exercise-side'),level=document.querySelector('#exercise-level'),power=document.querySelector('#exercise-power'),action=document.querySelector('#exercise-action'),status=document.querySelector('#exercise-status');
 let phase='ready',flight=null,started=0,attempts=0,hits=0,bump=createBump0000Session(),generation=0;
 const target=()=>targets(mode.value,side.value);
 const count=()=>mode.value==='serve'?attempts:bump.attempts;
 const success=()=>mode.value==='serve'?hits:bump.trueHits;
 function update(message='Готово'){
  status.textContent=message+' · '+count()+'/10 · '+success()+' попаданий';
  action.textContent=phase==='incoming'?'Приём (Space)':phase==='flying'?'Мяч в полёте':count()>=10?'Новая серия':mode.value==='serve'?'Подать':'Начать подачу';
  action.disabled=phase==='flying';
  for(const el of [mode,side,level,power])el.disabled=phase!=='ready';
 }
 function configure(){
  generation++;phase='ready';flight=null;attempts=hits=0;bump=createBump0000Session();
  const serve=mode.value==='serve';
  side.querySelector('option[value="center"]').disabled=!serve;if(!serve&&side.value==='center')side.value='left';
  power.hidden=!serve;level.hidden=serve;
  position(side.value,serve?-9:-6);visual(null,target());update();
 }
 function animate(token){
  if(token!==generation||!flight)return;
  const t=(performance.now()-started)/1000;
  visual(flight.at(t),target());
  if(t>=flight.event.time){
   if(phase==='incoming'){bump=registerBumpAttempt(bump,'missed');phase='ready';flight=null;visual(null,target());update('Пропущен');return;}
   if(mode.value==='serve'){if(flight.event.kind==='hit')hits++;updateAfter(flight.event.kind==='hit'?'Цель поражена':flight.event.kind==='in_court'?'В площадке':'Ошибка: '+flight.event.kind);}
   else updateAfter('Мяч у цели');
   return;
  }
  requestAnimationFrame(()=>animate(token));
 }
 function updateAfter(message){phase='ready';flight=null;visual(null,target());update(message);}
 function start(){
  if(phase==='flying')return;
  if(phase==='incoming'){
   const t=(performance.now()-started)/1000,result=contactResult(flight,t,camera());bump=registerBumpAttempt(bump,result);
   if(result==='true'){flight=returnFlight(flight.at(t),target());started=performance.now();phase='flying';update('Приём выполнен');animate(++generation);}
   else {generation++;updateAfter(result==='false'?'Ошибка приёма':'Промах');}
   return;
  }
  if(count()>=10){attempts=hits=0;bump=createBump0000Session();}
  if(mode.value==='serve'){attempts++;flight=serviceFlight(side.value,Number(power.value)/100,netHeight());phase='flying';}
  else {flight=receiveFlight(side.value,Number(level.value),bump.attempts,netHeight());phase='incoming';}
  started=performance.now();update('Мяч в полёте');animate(++generation);
 }
 for(const el of [mode,side])el.addEventListener('change',configure);
 action.addEventListener('click',start);
 document.addEventListener('keydown',e=>{if(e.code==='Space'&&!e.repeat&&!e.ctrlKey&&!e.altKey&&!e.metaKey&&!['INPUT','SELECT','TEXTAREA','BUTTON'].includes(e.target?.tagName)){e.preventDefault();start();}});
 if(!EXERCISES.includes(mode.value))mode.value='serve';
 configure();
}
