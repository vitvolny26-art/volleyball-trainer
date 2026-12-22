import { build } from 'esbuild';
import { readFile } from 'node:fs/promises';
import { fileURLToPath, URL } from 'node:url';
const root=new URL('../',import.meta.url);
const license=await readFile(new URL('node_modules/three/LICENSE',root),'utf8');
await build({
  entryPoints:[fileURLToPath(new URL('public/court/scene.mjs',root))],
  outfile:fileURLToPath(new URL('public/court/scene.bundle.js',root)),
  bundle:true, minify:true, format:'iife',platform:'browser',target:'es2020',
  banner:{js:'/*! Three.js MIT license:\n'+license.replaceAll('*/','* /')+'\n*/'}
});
