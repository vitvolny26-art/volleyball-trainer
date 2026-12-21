import './transport.js';
import { EXERCISES } from './exercises.js';

const canvas=document.querySelector('#game'),ctx=canvas.getContext('2d');
const status=document.querySelector('#status'),score=document.querySelector('#score');
const mode=document.querySelector('#mode'),exercise=document.createElement('select');
exercise.id='exercise';mode.parentElement.insertAdjacentHTML('afterend','<label>Упражнение</label>');mode.parentElement.nextElementSibling.append(exercise);
const position=document.createElement('select');position.id='playerPosition';document.querySelector('aside').insertAdjacentHTML('beforeend','<label>Игровая позиция</label>');document.querySelector('aside').append(position);
const distanceHud=document.createElement('span');distanceHud.id='distanceHud';document.querySelector('.hud').append(distanceHud);
const positions={serve:{name:'Подача — задняя линия',distance:9},receive:{name:'Приём — центр площадки',distance:6},front:{name:'Передняя линия — блок/атака',distance:2.5}};
let selected=localStorage.getItem('volleyball-position')||'receive',yaw=0,pitch=0,paused=false,last=performance.now();
for(const [id,p] of Object.entries(positions))position.add(new Option(p.name,id));position.value=selected;
function current(){return positions[position.value]}
function updatePosition(){selected=position.value;localStorage.setItem('volleyball-position',selected);distanceHud.textContent=`До сетки: ${current().distance.toFixed(1)} м`;status.textContent=`${current().name}. Вид от первого лица.`}
function fillExercises(){exercise.innerHTML='';for(const e of EXERCISES[mode.value]||[])exercise.add(new Option(`${e[0]} — ${e[1]}`,e[0]))}
function perspectivePoint(x,z,w,h,eye,scale){const dz=z-eye;if(dz<=.1)return null;const f=h*.82;return{x:w/2+(x-yaw)*f/dz,y:h*.48+(pitch*h/2)*f/dz,depth:dz}}
function line(x1,z1,x2,z2){const a=perspectivePoint(x1,z1,canvas.width,canvas.height,current().distance,.9),b=perspectivePoint(x2,z2,canvas.width,canvas.height,current().distance,.9);if(!a||!b)return;ctx.beginPath();ctx.moveTo(a.x,a.y);ctx.lineTo(b.x,b.y);ctx.stroke()}
function drawFirstPerson(){const w=canvas.width,h=canvas.height,d=current().distance;ctx.fillStyle='#87c9e8';ctx.fillRect(0,0,w,h*.52);ctx.fillStyle='#397f42';ctx.fillRect(0,h*.52,w,h*.48);const netZ=d,netL=perspectivePoint(-4.5,netZ,w,h,d,.9),netR=perspectivePoint(4.5,netZ,w,h,d,.9);if(netL&&netR){const netTop=h*.43+(pitch*h/2),netBottom=h*.67+(pitch*h/2);ctx.fillStyle='rgba(245,245,245,.88)';ctx.fillRect(netL.x,netTop,netR.x-netL.x,netBottom-netTop);ctx.strokeStyle='#fff';ctx.lineWidth=4;ctx.strokeRect(netL.x,netTop,netR.x-netL.x,netBottom-netTop);ctx.fillStyle='#ffe36b';ctx.font='bold 14px Arial';ctx.fillText('СЕТКА',w/2-25,netTop-12)}
ctx.strokeStyle='rgba(255,255,255,.8)';ctx.lineWidth=3;line(-4.5,0,-4.5,netZ);line(4.5,0,4.5,netZ);line(-4.5,3,-4.5,netZ);line(4.5,3,4.5,netZ);line(-4.5,3,4.5,3);line(-4.5,6,-4.5,netZ);line(4.5,6,4.5,netZ);line(-4.5,6,4.5,6);line(0,0,0,netZ);ctx.fillStyle='rgba(255,255,255,.7)';ctx.font='14px Arial';ctx.fillText('Вид игрока',18,32);ctx.fillText(`Позиция: ${current().name}`,18,54);
const handY=h*.78,handX=w/2+(-yaw)*w*.15;ctx.fillStyle='#d88d68';ctx.beginPath();ctx.ellipse(handX-w*.15,handY,34,22,-.25,0,Math.PI*2);ctx.ellipse(handX+w*.15,handY,34,22,.25,0,Math.PI*2);ctx.fill();ctx.fillStyle='#222';ctx.fillRect(w*.38,h*.96,w*.08,h*.04);ctx.fillRect(w*.54,h*.96,w*.08,h*.04)}
function loop(now){const dt=Math.min((now-last)/1000,.04);last=now;void dt;canvas.width=canvas.clientWidth;canvas.height=canvas.clientHeight;ctx.clearRect(0,0,canvas.width,canvas.height);drawFirstPerson();requestAnimationFrame(loop)}
canvas.addEventListener('pointermove',e=>{const r=canvas.getBoundingClientRect();yaw=(e.clientX-r.left)/r.width-.5;pitch=((e.clientY-r.top)/r.height-.5)*.35});
window.addEventListener('keydown',e=>{if(e.key==='ArrowLeft'||e.key==='a')yaw=Math.max(-.45,yaw-.04);if(e.key==='ArrowRight'||e.key==='d')yaw=Math.min(.45,yaw+.04);if(e.key==='ArrowUp'||e.key==='w')pitch=Math.max(-.25,pitch-.03);if(e.key==='ArrowDown'||e.key==='s')pitch=Math.min(.25,pitch+.03)});
position.onchange=updatePosition;mode.onchange=fillExercises;document.querySelector('#reset').onclick=()=>{yaw=0;pitch=0;updatePosition()};document.querySelector('#start').onclick=()=>{paused=false;status.textContent='Camera-free вид от первого лица активен'};document.querySelector('#projector').onclick=()=>document.documentElement.requestFullscreen();document.querySelector('#calibrate').style.display='none';document.querySelector('#start').textContent='Запустить тренировку';fillExercises();updatePosition();requestAnimationFrame(loop);

