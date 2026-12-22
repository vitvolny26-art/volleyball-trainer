import{createBump0000Session,registerBumpAttempt}from'./bump0000.js';
const scene=document.querySelector('#scene');
const panel=document.createElement('section');panel.className='bump0000-panel';panel.innerHTML='<strong>BUMP0000 · Нижний приём</strong><div><button data-bump-mode="twoPlayers">BUMP-2P</button><button data-bump-mode="threePlayers">BUMP-3P</button><select id="bump-level" aria-label="Уровень BUMP"><option>L1</option><option>L2</option><option>L3</option><option>L4</option><option>L5</option></select><button id="bump-launch">Запустить</button></div><small id="bump-state">Выберите режим и запустите серию из 10 приёмов</small>';
scene.append(panel);let session=createBump0000Session(),mode='twoPlayers';const state=panel.querySelector('#bump-state');
panel.querySelectorAll('[data-bump-mode]').forEach(b=>b.onclick=()=>{mode=b.dataset.bumpMode;state.textContent=mode==='twoPlayers'?'BUMP-2P: цель следует за партнёром':'BUMP-3P: цель в зоне связующего'});
panel.querySelector('#bump-launch').onclick=()=>{session=createBump0000Session();state.textContent='BUMP0000 запущен · 0/10 · '+mode+' · '+panel.querySelector('#bump-level').value;};
panel.addEventListener('keydown',e=>{if(e.key==='Enter'&&e.target.matches('button'))panel.querySelector('#bump-launch').click()});
window.bump0000Register=result=>{session=registerBumpAttempt(session,result);state.textContent='BUMP0000 · '+session.attempts+'/10 · попадания '+session.trueHits+' · промахи '+session.missed+' · ошибки '+session.falseHits;return session};
