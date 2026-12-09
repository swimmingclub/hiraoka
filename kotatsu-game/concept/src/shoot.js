const { chromium } = require('playwright');
(async () => {
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const dsf = Number(process.argv[2] || 1);
  for (const s of [1,2,3,4,5]) {
    const p = await b.newPage({ viewport: { width: 1280, height: 720 }, deviceScaleFactor: dsf });
    p.on('console', m => console.log(s, m.text())); p.on('pageerror', e => console.log(s, 'ERR', e.message));
    await p.goto(`http://localhost:8765/index.html?s=${s}`);
    await p.waitForFunction(() => window.done, null, { timeout: 60000 });
    await p.waitForTimeout(300);
    await p.screenshot({ path: `out/concept_${s}.png` });
    await p.close();
  }
  await b.close();
})();
