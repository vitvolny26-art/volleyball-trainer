import { createHash } from 'node:crypto';
import { cp, mkdir, mkdtemp, readFile, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFileSync } from 'node:child_process';

const zipName = 'Volleyball-Trainer-WebGL-423202e.zip';
const expected = '4b560ccfe786d9ee06e51f905ad0bee88d2d357bf56c5328b85dc952e48d73d5';
const url = `https://github.com/vitvolny26-art/volleyball-trainer/releases/download/webgl-423202e/${zipName}`;
const root = fileURLToPath(new URL('../', import.meta.url));
const temp = await mkdtemp(join(tmpdir(), 'volleyball-webgl-'));
const zip = join(temp, zipName);
const source = process.env.WEBGL_ARTIFACT_PATH;
const response = source ? null : await fetch(url, { signal: AbortSignal.timeout(120_000) });
if (response && !response.ok) throw new Error(`WebGL archive HTTP ${response.status}`);
const bytes = source ? await readFile(resolve(source)) : Buffer.from(await response.arrayBuffer());
if (createHash('sha256').update(bytes).digest('hex') !== expected) throw new Error('WebGL archive checksum mismatch');
await writeFile(zip, bytes);
if (process.platform === 'win32') execFileSync('tar.exe', ['-xf', zip, '-C', temp]);
else execFileSync('unzip', ['-q', zip, '-d', temp]);
const extracted = temp; // This immutable release archive has its files at the ZIP root.
const output = join(root, 'public', 'unity-webgl');
await mkdir(output, { recursive: true });
await mkdir(join(output, 'Build'), { recursive: true });
await cp(join(extracted, 'TemplateData'), join(output, 'TemplateData'), { recursive: true });
const assetStem = 'Volleyball-Trainer-WebGL-423202e';
// Version filenames at the serving boundary to keep immutable caching safe.
for (const suffix of ['loader.js','data.br','framework.js.br','wasm.br']) {
  await cp(join(extracted, 'Build', 'WebGLRelease.' + suffix), join(output, 'Build', assetStem + '.' + suffix));
}
const html = await readFile(join(extracted, 'index.html'), 'utf8');
if (!html.includes('<head>') || !html.includes('WebGLRelease.wasm.br')) throw new Error('Unexpected Unity page');
await writeFile(join(output, 'index.html'), html.replaceAll('WebGLRelease.', assetStem + '.').replace('<head>', '<head>\n    <base href="/training/">\n    <meta name="trainer-build" content="423202e">'));
console.log('Verified Unity WebGL release 423202e; generated public/unity-webgl');