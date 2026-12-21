export function createTelemetry() {
  return { frames: 0, dropped: 0, lastCaptureTime: 0, lastReceiveTime: 0, fps: 0, latency: 0, _windowStart: performance?.now?.() ?? 0 };
}

export function recordVideoFrame(metrics, metadata, receiveTime = performance.now()) {
  const captureTime = Number(metadata?.mediaTime ?? metadata?.expectedDisplayTime ?? 0) * 1000;
  metrics.frames += 1;
  metrics.lastCaptureTime = captureTime;
  metrics.lastReceiveTime = receiveTime;
  metrics.latency = captureTime ? Math.max(0, receiveTime - captureTime) : 0;
  if (receiveTime - metrics._windowStart >= 1000) {
    metrics.fps = metrics.frames;
    metrics.frames = 0;
    metrics._windowStart = receiveTime;
  }
  return metrics;
}
