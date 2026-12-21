import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { test } from 'node:test';

test('serve backgrounds exist and are complete WebP files', async () => {
  for (const position of ['left', 'center', 'right']) {
    const asset = await readFile(new URL(`../public/assets/serve-${position}.webp`, import.meta.url));
    assert.equal(asset.toString('ascii', 0, 4), 'RIFF', position);
    assert.equal(asset.toString('ascii', 8, 12), 'WEBP', position);
    assert.equal(asset.readUInt32LE(4) + 8, asset.length, position);
  }
});
