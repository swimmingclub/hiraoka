// プレビューのスクリーンショットを撮る。ファイルは Playwright のルーティングで直接返す（サーバー不要）。
//   node tools/preview/shot.cjs <出力フォルダ>
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');
const ROOT = path.resolve(__dirname, '../..');
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.glb': 'model/gltf-binary' };

(async () => {
  const out = process.argv[2];
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const p = await b.newPage({ viewport: { width: 900, height: 900 } });
  const errs = [];
  p.on('pageerror', (e) => errs.push(e.message));
  await p.route('http://app.local/**', (route) => {
    const rel = new URL(route.request().url()).pathname;
    const file = path.join(ROOT, rel);
    if (!file.startsWith(ROOT) || !fs.existsSync(file)) return route.fulfill({ status: 404, body: 'not found' });
    route.fulfill({ status: 200, body: fs.readFileSync(file), contentType: TYPES[path.extname(file)] || 'application/octet-stream' });
  });
  await p.goto('http://app.local/tools/preview/index.html');
  await p.waitForFunction(() => window.ready || window.loadError, null, { timeout: 90000 });
  const views = [['front', 0, 1, 0.9], ['back', Math.PI, 1, 0.9], ['torsoF', 0, 2.2, 1.2], ['torsoB', Math.PI, 2.2, 1.2]];
  for (const [n, az, z, y] of views) {
    await p.evaluate(([a, zz, yy]) => window.show(a, zz, yy), [az, z, y]);
    await p.screenshot({ path: path.join(out, `pv_${n}.png`) });
  }
  console.log({ errs, loadError: await p.evaluate(() => window.loadError || null) });
  await b.close();
})();
