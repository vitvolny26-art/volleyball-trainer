export function createBall(overrides = {}) {
  return { x: .5, y: .5, vx: .12, vy: .02, radius: .018, ...overrides };
}

export function stepBall(ball, dt, bounds, restitution = .86) {
  const next = { ...ball, x: ball.x + ball.vx * dt, y: ball.y + ball.vy * dt };
  if (next.x > bounds.right || next.x < bounds.left) {
    next.vx *= -restitution;
    next.x = Math.max(bounds.left, Math.min(bounds.right, next.x));
  }
  if (next.y > bounds.bottom || next.y < bounds.top) {
    next.vy *= -restitution;
    next.y = Math.max(bounds.top, Math.min(bounds.bottom, next.y));
  }
  return next;
}

export function collideBallWithHand(ball, hand, power = 1) {
  const distance = Math.hypot(ball.x - hand.x, ball.y - hand.y);
  if (distance > hand.radius) return { hit: false, ball };
  const dx = ball.x - hand.x;
  const dy = ball.y - hand.y;
  const length = Math.hypot(dx, dy) || 1;
  const speed = Math.max(.5, Math.min(1.8, Math.hypot(hand.vx || 0, hand.vy || 0))) * power;
  return { hit: true, ball: { ...ball, vx: dx / length * speed, vy: dy / length * speed } };
}
