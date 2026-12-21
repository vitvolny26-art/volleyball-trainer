// Pure ten-hit exercise state. No DOM, camera, or rendering dependencies.
export function createTenHitSession(targetHits = 10) {
  if (!Number.isInteger(targetHits) || targetHits < 1) throw new RangeError('targetHits must be a positive integer');
  return { targetHits, hits: 0, misses: 0, attempts: 0, complete: false };
}

export function registerHit(session) {
  if (session.complete) return session;
  const next = { ...session, hits: session.hits + 1, attempts: session.attempts + 1 };
  return { ...next, complete: next.hits >= next.targetHits };
}

export function registerMiss(session) {
  if (session.complete) return session;
  return { ...session, misses: session.misses + 1, attempts: session.attempts + 1 };
}

export function sessionAccuracy(session) {
  return session.attempts === 0 ? 0 : session.hits / session.attempts;
}
