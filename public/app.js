const scene=document.querySelector('#scene'),status=document.querySelector('#status');
const target=document.createElement('div');
target.className='target target-center';
target.setAttribute('aria-label','Цель на дальней половине площадки');
target.innerHTML='<span>ЦЕЛЬ</span>';
target.style.cssText='position:absolute;z-index:1;width:12vw;height:7vh;min-width:72px;min-height:42px;background:rgba(210,24,30,.42);border:3px solid rgba(255,78,78,.95);box-shadow:0 0 18px rgba(180,0,0,.4),inset 0 0 14px rgba(255,70,70,.25);pointer-events:none;color:#fff;font-size:clamp(10px,1.2vw,15px);font-weight:700;text-align:center;padding-top:2vh;text-shadow:0 1px 3px #6f0000;clip-path:polygon(7% 12%,93% 0,100% 88%,0 100%);left:44%;top:35%';
scene.prepend(target);
const backgrounds={left:'/assets/serve-left.png',center:'/assets/serve-center.png',right:'/assets/serve-right.png'};
let selected='center';
function selectPosition(position){selected=position;scene.style.backgroundImage=`url("${backgrounds[position]}")`;const geometry={left:['31%','34%','polygon(9% 9%,94% 0,100% 87%,0 100%)'],center:['44%','35%','polygon(7% 12%,93% 0,100% 88%,0 100%)'],right:['57%','34%','polygon(6% 0,91% 10%,100% 100%,0 87%)']}[position];target.style.left=geometry[0];target.style.top=geometry[1];target.style.clipPath=geometry[2];document.querySelectorAll('.position').forEach(button=>button.classList.toggle('active',button.dataset.position===position));status.textContent=`Подача из ${position==='left'?'левой':position==='right'?'правой':'центральной'} позиции`}
document.querySelectorAll('.position').forEach(button=>button.onclick=()=>selectPosition(button.dataset.position));
document.querySelector('#serve').onclick=()=>{status.textContent=`Подача: ${selected==='left'?'левая':selected==='right'?'правая':'центральная'} позиция`;};
selectPosition(selected);
