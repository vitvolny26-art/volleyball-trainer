(() => {
  const main = document.querySelector('main');
  if (!main) return;
  const panel = document.createElement('div');
  panel.setAttribute('aria-label','BUMP000');
  panel.style.cssText = 'position:absolute;right:12px;top:12px;z-index:20;background:#142333df;border:1px solid #7894a177;border-radius:14px;padding:12px;max-width:260px;color:#fff;font:13px system-ui,sans-serif;box-shadow:0 6px 28px #0003';
  panel.innerHTML = '<strong>BUMP000 · приём</strong><div style="display:flex;gap:6px;margin-top:8px"><button data-mode="2P">2 игрока</button><button data-mode="3P">3 игрока</button></div><div style="display:flex;gap:4px;margin-top:6px"><button data-level="1">L1</button><button data-level="2">L2</button><button data-level="3">L3</button><button data-level="4">L4</button><button data-level="5">L5</button></div><div id="bump-status" style="margin-top:8px">2P · L1 · принимающий слева</div><button id="bump-serve" style="margin-top:8px;width:100%">🏐 Подать мяч</button>';
  main.append(panel);
  const ball = document.createElement('div');
  ball.textContent = '🏐';
  ball.setAttribute('aria-label','BUMP виртуальный мяч');
  ball.style.cssText = 'position:absolute;z-index:19;left:50%;top:18%;font-size:42px;pointer-events:none;filter:drop-shadow(0 5px 5px #0008);transition:left .8s ease,top .8s ease,transform .8s linear';
  main.append(ball);
  const status = panel.querySelector('#bump-status');
  let mode = '2P', level = 1, side = 'left';
  const update = () => { status.textContent = `${mode} · L${level} · принимающий ${side === 'left' ? 'слева' : 'справа'}`; };
  panel.querySelectorAll('[data-mode]').forEach(button => button.onclick = () => { mode = button.dataset.mode; update(); });
  panel.querySelectorAll('[data-level]').forEach(button => button.onclick = () => { level = Number(button.dataset.level); update(); });
  document.querySelectorAll('[data-camera]').forEach(button => button.addEventListener('click', () => { side = button.dataset.camera === 'right' ? 'right' : 'left'; update(); }));
  panel.querySelector('#bump-serve').onclick = () => {
    const x = side === 'left' ? 34 : 66;
    const offset = (level - 1) * 7 * (side === 'left' ? 1 : -1);
    ball.style.left = `${Math.max(18, Math.min(82, x + offset))}%`;
    ball.style.top = `${58 - (level - 1) * 2}%`;
    ball.style.transform = 'scale(1.15) rotate(180deg)';
    status.textContent = `${mode} · L${level} · мяч приближается`;
    window.setTimeout(() => {
      ball.style.left = mode === '3P' ? '50%' : (side === 'left' ? '72%' : '28%');
      ball.style.top = mode === '3P' ? '40%' : '31%';
      ball.style.transform = 'scale(.62) rotate(540deg)';
      status.textContent = `${mode} · L${level} · цель ${mode === '3P' ? 'связующий' : 'партнёр'}`;
    }, 650);
  };
  update();
})();