// node make-store-shots.mjs папка_кадров ..
// Картинки для страниц магазинов: подпись сверху, под ней экран игры. Кадры даёт tests/Preview с третьим параметром store.
import { mkdirSync, readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import chromium from '@sparticuz/chromium';
import { chromium as playwright } from 'playwright-core';
const frames = resolve(process.argv[2]), root = resolve(process.argv[3]);
const font = readFileSync(new URL('../Assets/Fonts/Rubik-Black.ttf', import.meta.url)).toString('base64');
const blue = ['#2b95ea', '#8fd9fb'], red = ['#e8432f', '#ffb066'], green = ['#2f9a3c', '#a8e05a'];
const shots = [
  ['level', 'Собирайте<br>три в ряд', blue], ['garden', 'Верните саду<br>краски', green], ['blast', 'Взрывайте<br>целые ряды', red],
  ['hard', 'Каждый уровень<br>со своей загадкой', blue], ['wheel', 'Крутите колесо<br>каждый день', red], ['chests', 'Четыре<br>бонусные игры', green],
];
const sets = [
  { dir: 'store/app-store/iphone-6.9', w: 1320, h: 2868, kind: 'phone', image: 1052, text: 128 },
  { dir: 'store/google-play/phone', w: 1080, h: 1920, kind: 'phone', image: 706, text: 92 },
  { dir: 'store/google-play/tablet', w: 1440, h: 2560, kind: 'tablet', image: 1240, text: 124 },
];
const browser = await playwright.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
await Promise.all(sets.map(async s => {
  const out = join(root, s.dir); mkdirSync(out, { recursive: true });
  const p = await browser.newPage({ viewport: { width: s.w, height: s.h } });
  for (const [i, [name, text, [a, b]]] of shots.entries()) {
    const png = readFileSync(join(frames, `${s.kind}-${name}.png`)).toString('base64');
    await p.setContent(`<style>@font-face{font-family:R;src:url(data:font/ttf;base64,${font})}*{margin:0;box-sizing:border-box}
      body{width:${s.w}px;height:${s.h}px;overflow:hidden;background:linear-gradient(${a},${b});display:flex;flex-direction:column;align-items:center;justify-content:space-evenly}
      h1{font:${s.text}px/1.08 R;color:#fff;text-align:center;-webkit-text-stroke:${s.text * .13}px #4a2413;paint-order:stroke fill;filter:drop-shadow(0 ${s.text * .05}px 0 #4a2413)}
      img{width:${s.image}px;border-radius:${s.image * .075}px;border:${s.image * .018}px solid #fff8e6;box-shadow:0 ${s.image * .02}px ${s.image * .05}px #0005}</style><h1>${text}</h1><img src="data:image/png;base64,${png}">`);
    await p.evaluate(async () => { await document.fonts.ready; await document.querySelector('img').decode(); });
    await p.screenshot({ path: join(out, `${i + 1}-${name}.jpg`), type: 'jpeg', quality: 93 });
  }
}));
await browser.close();
