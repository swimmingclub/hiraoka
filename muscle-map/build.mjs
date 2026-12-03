// src/ を1つの index.html（three.js も同梱）にまとめる
import { build } from 'esbuild';
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';

// 解剖モデル（tools/build-model.mjs で作成）を base64 で埋め込み、1ファイルで動くようにする
const glb = readFileSync('assets/body.glb').toString('base64');
const js = await build({
  entryPoints: ['src/main.js'], bundle: true, minify: true, format: 'iife', write: false, target: 'es2020',
  define: { __BODY_GLB__: JSON.stringify(glb) },
});
const code = js.outputFiles[0].text.replace(/<\/script/g, '<\\/script');
const css = readFileSync('src/style.css', 'utf8');
const html = readFileSync('src/index.html', 'utf8')
  .replace('/*CSS*/', () => css)
  .replace('/*JS*/', () => code);
mkdirSync('dist', { recursive: true });
writeFileSync('dist/index.html', html);
console.log(`dist/index.html ${(html.length / 1024).toFixed(0)} KB`);
