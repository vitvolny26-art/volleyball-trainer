import assert from 'node:assert/strict';
import test from 'node:test';
import { createTelemetry, recordVideoFrame } from '../src/telemetry/frame-metrics.js';

test('records video frame timing and computes fps window', () => {
  const metrics = createTelemetry();
  metrics._windowStart = 0;
  recordVideoFrame(metrics, { mediaTime: 1 }, 100);
  recordVideoFrame(metrics, { mediaTime: 1.01 }, 1100);
  assert.equal(metrics.lastCaptureTime, 1010);
  assert.equal(metrics.latency, 90);
  assert.equal(metrics.fps, 2);
});
