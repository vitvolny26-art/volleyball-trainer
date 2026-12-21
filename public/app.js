const scene=document.querySelector('#scene'),status=document.querySelector('#status');
const target=document.createElement('div');
target.className='target';
target.setAttribute('aria-label','Цель на дальней половине площадки');
target.innerHTML='<span>ЦЕЛЬ</span>';
target.style.cssText='position:absolute;z-index:1;width:7vw;height:4vh;min-width:44px;min-height:26px;background:rgba(210,24,30,.42);border:2px solid rgba(255,78,78,.95);box-shadow:0 0 14px rgba(180,0,0,.4),inset 0 0 10px rgba(255,70,70,.25);pointer-events:none;color:#fff;font-size:clamp(8px,.8vw,12px);font-weight:700;text-align:center;padding-top:1vh;text-shadow:0 1px 3px #6f0000;clip-path:polygon(7% 12%,93% 0,100% 88%,0 100%);left:70%;top:27%';
scene.prepend(target);
const backgrounds={left:'/assets/serve-left.png',center:'/assets/serve-center.png',right:'/assets/serve-right.png'};
const targetPresets={
  farLeft:{left:'18%',top:'27%',clipPath:'polygon(7% 0,93% 12%,100% 88%,0 100%)'},
  farRight:{left:'70%',top:'27%',clipPath:'polygon(7% 12%,93% 0,100% 88%,0 100%)'},
  center:{left:'44%',top:'33%',clipPath:'polygon(7% 12%,93% 0,100% 88%,0 100%)'}
};
const serveTargets={left:'farRight',right:'farLeft',center:'farRight'};
let selected='center';
function selectPosition(position){selected=position;scene.style.backgroundImage=`url("${backgrounds[position]}")`;const preset=targetPresets[serveTargets[position]];target.style.left=preset.left;target.style.top=preset.top;target.style.clipPath=preset.clipPath;document.querySelectorAll('.position').forEach(button=>button.classList.toggle('active',button.dataset.position===position));status.textContent=`Подача из ${position==='left'?'левой':position==='right'?'правой':'центральной'} позиции`}
document.querySelectorAll('.position').forEach(button=>button.onclick=()=>selectPosition(button.dataset.position));
document.querySelector('#serve').onclick=()=>{status.textContent=`Подача: ${selected==='left'?'левая':selected==='right'?'правая':'центральная'} позиция`;};
selectPosition(selected);
