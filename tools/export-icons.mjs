// node export-icons.mjs путь/к/index.html ..
// Иконка приложения и картинки для страниц магазинов из рисунков самой игры.
import { mkdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { page } from './browser.mjs';
const root = process.argv[3];
const fonts = `@font-face{font-family:Rubik;font-weight:900;src:url(data:font/ttf;base64,${readFileSync(new URL('../Assets/Fonts/Rubik-Black.ttf', import.meta.url)).toString('base64')})}`;
const { browser, page: p } = await page({ width: 1024, height: 1024, fonts });
await p.evaluate(() => { talk = () => {}; const s = document.createElement('style'); s.textContent = 'body>*:not(#st):not(svg:first-of-type){display:none!important}#st{position:fixed;inset:0;z-index:99}#st *{position:absolute}'; document.head.append(s); const d = document.createElement('div'); d.id = 'st'; document.body.append(d); });
const use = (id, x, y, s, r = 0) => `<svg style="left:${x - s / 2}px;top:${y - s / 2}px;width:${s}px;height:${s}px;transform:rotate(${r}deg);filter:drop-shadow(0 ${s * .035}px ${s * .02}px #0a3a1a66)"><use href="#${id}"/></svg>`;
const back = `<div style="inset:0;background:radial-gradient(circle at 50% 46%,#fffbd0 0,#fff3a800 46%),repeating-conic-gradient(from 7.5deg at 50% 46%,#58bdf6 0 15deg,#3fa9ef 15deg 30deg)"></div>`;
// k: масштаб рисунка; для адаптивной иконки всё важное держится в безопасном круге
const fruit = k => { const at = (id, x, y, s, r) => use(id, 512 + (x - 512) * k, 512 + (y - 512) * k, s * k, r); return at('p1', 300, 400, 430, -14) + at('p5', 724, 400, 430, 14) + at('p0', 512, 610, 560, 0); };
const save = async (file, html, w, h, size, clear = false) => {
  await p.setViewportSize({ width: w, height: h });
  await p.evaluate(h => { document.getElementById('st').innerHTML = h; document.documentElement.style.background = document.body.style.background = 'transparent'; }, html);
  const png = await p.screenshot({ omitBackground: clear, clip: { x: 0, y: 0, width: w, height: h } });
  const out = join(root, file); mkdirSync(join(out, '..'), { recursive: true });
  // уменьшаем в самом браузере
  const data = await p.evaluate(async ({ b, w, h, k }) => { const i = new Image(); i.src = 'data:image/png;base64,' + b; await i.decode(); const c = document.createElement('canvas'); c.width = w * k; c.height = h * k; const x = c.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(i, 0, 0, c.width, c.height); return c.toDataURL('image/png').split(',')[1]; }, { b: png.toString('base64'), w, h, k: size / w });
  (await import('node:fs')).writeFileSync(out, Buffer.from(data, 'base64'));
};
await save('Assets/Icons/icon.png', back + fruit(1), 1024, 1024, 1024);
await save('Assets/Icons/icon_background.png', back, 1024, 1024, 432);
await save('Assets/Icons/icon_foreground.png', fruit(.66), 1024, 1024, 432, true);
await save('store/google-play/icon-512.png', back + fruit(1), 1024, 1024, 512);
const title = await p.evaluate(() => { const g = [...document.querySelectorAll('#top > g')].find(g => g.querySelector('text') && !g.classList.contains('pin')); g.removeAttribute('transform'); return g.outerHTML; });
await save('store/google-play/feature-graphic-1024x500.png', `<div style="inset:0;background:linear-gradient(#2f9fee,#9fe0fb 62%,#a7e04a 62.500%,#4fae32)"></div><div style="inset:0;background:radial-gradient(circle at 50% 42%,#fffbd0cc 0,#fff3a800 40%)"></div>`
  + use('p2', 96, 330, 190, -12) + use('p3', 222, 420, 150, 10) + use('p4', 930, 330, 190, 12) + use('p5', 804, 420, 150, -10) + use('p1', 372, 400, 170, -8) + use('p0', 512, 380, 215, 0) + use('sr', 652, 400, 160, 8)
  + `<svg style="left:92px;top:30px;width:840px;height:250px;overflow:visible" viewBox="-170 -78 340 101">${title}</svg>`, 1024, 500, 1024);
await browser.close();
