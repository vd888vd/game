// node export-art.mjs путь/к/index.html ../Assets/Art
// Рисует графику веб-версии в PNG для Unity: 3 пикселя на единицу интерфейса, фишки крупнее.
// Размеры пишет в tools/art.json: поля вокруг картинки (тени и обводки) и границы растягивания; его читает make-unity-assets.py.
import { mkdirSync, writeFileSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { page } from './browser.mjs';

const out = process.argv[3], only = process.argv[4];
const font = n => `data:font/ttf;base64,${readFileSync(new URL(`../Assets/Fonts/${n}.ttf`, import.meta.url)).toString('base64')}`;
const fonts = [['Medium', 500], ['Bold', 700], ['ExtraBold', 800], ['Black', 900]].map(([n, w]) => `@font-face{font-family:Rubik;font-weight:${w};src:url(${font('Rubik-' + n)})}`).join('');
const S = 3;
const { browser, page: p } = await page({ scale: S, width: 1000, height: 900, fonts });
await p.evaluate(() => document.fonts.ready);
const art = only ? JSON.parse(readFileSync(new URL('art.json', import.meta.url), 'utf8')) : {};

await p.evaluate(() => {
  const st = document.createElement('style');
  st.textContent = `html,body{background:transparent!important}
    body>*:not(#stage):not(style){visibility:hidden}
    #stage,#stage *{animation:none!important;transition:none!important}
    #stage{position:fixed;left:0;top:0;width:1000px;height:900px;z-index:999;background:transparent}
    #stage>.box{position:absolute;left:60px;top:60px;margin:0}`;
  document.head.append(st);
  const s = document.createElement('div'); s.id = 'stage'; document.body.append(s);
});

/* снимок: элемент стоит в точке (60, 60), вокруг берём поля pad = [слева, сверху, справа, снизу] */
async function shot(folder, name, html, w, h, pad = [0, 0, 0, 0], border = [0, 0, 0, 0]) {
  if (only && !name.startsWith(only)) return;
  mkdirSync(join(out, folder), { recursive: true });
  await p.evaluate(html => { document.getElementById('stage').innerHTML = html; }, html);
  await p.screenshot({ path: join(out, folder, name + '.png'), omitBackground: true, clip: { x: 60 - pad[0], y: 60 - pad[1], width: w + pad[0] + pad[2], height: h + pad[1] + pad[3] } });
  art[name] = { file: `${folder}/${name}.png`, w, h, pad, border };
}
const box = (w, h, css, cls = '', inner = '') => `<div class="box ${cls}" style="width:${w}px;height:${h}px;${css}">${inner}</div>`;
const symbol = (id, size, extra = '') => `<svg class="box" width="${size}" height="${size}" style="${extra}"><use href="#${id}"/></svg>`;

/* ---------- фишки, препятствия, значки ---------- */
for (const id of ['p0', 'p1', 'p2', 'p3', 'p4', 'p5', 'sh', 'sv', 'sb', 'sr', 'sp']) await shot('Tiles', id, symbol(id, 72), 72, 72);
for (const id of ['crate', 'crate2', 'ice', 'moss', 'pot1', 'pot2', 'pot3', 'pot', 'bramble']) await shot('Tiles', id, symbol(id, 72), 72, 72);
await shot('Tiles', 'moss2', symbol('moss', 72, 'filter:brightness(.68) saturate(1.2)'), 72, 72);
for (const id of ['coin', 'star', 'hammer', 'wind', 'shuffle', 'chest']) await shot('Icons', id, symbol(id, 72), 72, 72);
await shot('Icons', 'check', '<svg class="box" width="30" height="26" viewBox="0 0 30 26"><g fill="none" stroke-linecap="round" stroke-linejoin="round"><path d="M6 13 12 19 24 7" stroke="#5a2a0c" stroke-width="11"/><path d="M6 13 12 19 24 7" stroke="#b6ff7a" stroke-width="5.500"/></g></svg>', 30, 26);

/* ---------- поле ---------- */
for (let m = 0; m < 16; m++) { // какие углы скруглены: 1 левый верхний, 2 правый верхний, 4 правый нижний, 8 левый нижний
  const r = [1, 2, 4, 8].map(b => m & b ? '24px' : '0').join(' ');
  await shot('Board', 'corner' + m, box(56, 56, `background:#fff;border-radius:${r}`), 56, 56, [0, 0, 0, 0], [26, 26, 26, 26]);
}
await shot('Board', 'cell', box(46, 46, 'border-radius:9px;background:#fff3d6;box-shadow:inset 0 2px 0 #fff'), 46, 46);
await shot('Board', 'cell_odd', box(46, 46, 'border-radius:9px;background:#fbe3b4;box-shadow:inset 0 2px 0 #fff'), 46, 46);
await shot('Board', 'tile_shadow', box(40, 12, 'border-radius:50%;background:#7a431038'), 40, 12);
await shot('Board', 'glow', box(72, 72, 'border-radius:50%;background:radial-gradient(#fff 25%,#ffe56bcc 45%,#ffe56b00 70%)'), 72, 72);

/* ---------- эффекты ---------- */
await shot('Fx', 'dot', box(24, 24, 'border-radius:50%;background:#fff'), 24, 24);
await shot('Fx', 'square', box(12, 8, 'background:#fff'), 12, 8);
await shot('Fx', 'ring', box(120, 120, 'border-radius:50%;border:7px solid #fff'), 120, 120);
await shot('Fx', 'beam', box(40, 20, 'border-radius:10px;background:#fff'), 40, 20, [0, 0, 0, 0], [10, 0, 10, 0]);
await shot('Fx', 'light', box(120, 120, 'border-radius:50%;background:radial-gradient(#fff,#fff0 70%)'), 120, 120);

/* ---------- кнопки и панели: те же классы, что в игре ---------- */
const sh = [14, 4, 14, 24];
await shot('Ui', 'btn', box(80, 56, '', 'btn'), 80, 56, sh, [36, 0, 36, 0]);
await shot('Ui', 'btn_alt', box(80, 56, '', 'btn alt'), 80, 56, sh, [36, 0, 36, 0]);
await shot('Ui', 'btn_off', box(80, 56, 'filter:grayscale(.9);opacity:.65', 'btn'), 80, 56, sh, [36, 0, 36, 0]);
await shot('Ui', 'btn_play', box(100, 84, 'border-radius:28px', 'btn'), 100, 84, sh, [44, 0, 44, 0]);
await shot('Ui', 'btn_small', box(60, 44, 'border-radius:14px', 'btn'), 60, 44, sh, [29, 0, 29, 0]);
await shot('Ui', 'btn_small_off', box(60, 44, 'border-radius:14px;filter:grayscale(.9);opacity:.65', 'btn'), 60, 44, sh, [29, 0, 29, 0]);
const icon = d => `<svg viewBox="0 0 24 24"><path d="${d}"/></svg>`;
await shot('Ui', 'round_menu', box(46, 46, '', 'round', icon('M3 5H21M3 12H21M3 19H21')), 46, 46, [2, 2, 2, 6]);
await shot('Ui', 'round_close', box(46, 46, '', 'round', icon('M5 5 19 19M19 5 5 19')), 46, 46, [2, 2, 2, 6]);
await shot('Ui', 'chip', box(60, 36, 'margin:0', 'chip'), 60, 36, [2, 2, 2, 5], [20, 0, 20, 0]);
await shot('Ui', 'side', box(78, 84, '', 'side'), 78, 84, [16, 4, 16, 28]);
for (const [n, c] of [['badge_red', '#e2402a'], ['badge_green', '#2f9a1c'], ['badge_buy', '#a35c00']]) await shot('Ui', n, box(30, 30, `border:3px solid #fff;border-radius:99px;background:${c};box-shadow:0 2px 4px #0005`), 30, 30, [5, 3, 5, 7], [19, 0, 19, 0]);
await shot('Ui', 'goals', box(100, 78, 'margin:0;flex:none', 'goals'), 100, 78, [18, 8, 18, 24], [44, 0, 44, 0]);
await shot('Ui', 'moves', box(78, 78, 'margin:0', 'mv'), 78, 78, [18, 8, 18, 24]);
const tool = on => `<div class="tools box" style="padding:0;margin:0;background:none;box-shadow:none"><button type="button" class="${on}" style="transform:none"></button></div>`;
await shot('Ui', 'tool', tool(''), 74, 70, [2, 2, 2, 7]);
await shot('Ui', 'tool_on', tool('on'), 74, 70, [2, 2, 2, 7]);
await shot('Ui', 'shelf', box(810, 200, 'margin:0;padding:0', 'tools'), 810, 200, [0, 16, 0, 0]);
await shot('Ui', 'sheet', box(200, 200, 'max-width:none', 'sheet'), 200, 200, [40, 12, 40, 54], [82, 54, 82, 96]);
await shot('Ui', 'sheet_head', box(346, 54, 'max-width:none;padding:0;border:0;box-shadow:none;background:none;overflow:visible;border-radius:0', 'sheet', '<h2 style="margin:0;height:54px;border-radius:28px 28px 0 0"></h2>'), 346, 54, [0, 0, 0, 20]);
await shot('Ui', 'pre', box(76, 76, '', 'pre'), 76, 76, [2, 2, 2, 5]);
await shot('Ui', 'pre_on', box(76, 76, '', 'pre on'), 76, 76, [2, 2, 2, 5]);
await shot('Ui', 'say', box(60, 60, 'border:3px solid #5a2a0c;border-radius:20px;background:#fffdf2'), 60, 60, [0, 0, 0, 0], [26, 26, 26, 26]);
await shot('Ui', 'say_tail', box(24, 14, 'overflow:hidden', '', '<div style="position:absolute;left:4px;top:-8px;width:16px;height:16px;border:solid #5a2a0c;border-width:0 3px 3px 0;background:#fffdf2;transform:rotate(45deg)"></div>'), 24, 14);
await shot('Ui', 'pill', box(48, 38, 'border-radius:16px;background:#fffbeaf2;box-shadow:0 3px 0 #0002'), 48, 38, [0, 0, 0, 3], [18, 17, 18, 17]);
await shot('Ui', 'prize', box(60, 60, 'border-radius:22px;background:#fffbea;border:3px solid #5a2a0c'), 60, 60, [0, 0, 0, 0], [26, 26, 26, 26]);

/* ---------- бонусные игры ---------- */
await shot('Bonus', 'bonus_bg', '<div class="box" style="left:0;top:0;width:640px;height:860px;background:radial-gradient(circle at 50% 42%,#ffd76acc,#ffd76a00 60%),repeating-conic-gradient(from 0deg at 50% 42%,#f0573a 0 10deg,#e8432e 10deg 20deg)"></div>', 520, 740, [0, 0, 0, 0]);
await shot('Bonus', 'arena', box(80, 460, 'border-radius:22px;background:linear-gradient(#6cc8f5,#d3f3ff);border:4px solid #5a2a0c'), 80, 460, [0, 0, 0, 0], [28, 0, 28, 0]);
await shot('Bonus', 'card', `<div class="grid box" style="display:block"><button type="button" style="width:100px;height:100px"></button></div>`, 100, 100, [4, 4, 4, 11], [32, 32, 32, 40]);
await shot('Bonus', 'card_open', `<div class="grid box" style="display:block"><button type="button" class="open" style="width:100px;height:100px;transform:none"></button></div>`, 100, 100, [4, 4, 4, 11], [32, 32, 32, 40]);
await shot('Bonus', 'disc', box(300, 300, '', 'disc'), 300, 300, [6, 6, 6, 6]);
await shot('Bonus', 'pointer', box(30, 28, 'background:none', '', '<i style="position:absolute;left:0;top:0;border:15px solid transparent;border-top:28px solid #fff4d8;border-bottom:0"></i>'), 30, 28);

/* ---------- ёжик ---------- */
const hogs = await p.evaluate(() => {
  const svg = (s, keep) => { const d = document.createElement('div'); d.innerHTML = s.replace('<svg class="hog"', '<svg class="box" width="200" height="220"'); const eyes = d.querySelector('.eyes'), arm = d.querySelector('.wave');
    if (keep === 'body') { eyes.remove(); arm.remove(); }
    if (keep === 'eyes' || keep === 'arm') { const n = keep === 'eyes' ? eyes : arm, r = d.firstChild; r.replaceChildren(n); }
    return d.innerHTML; };
  return { hog_joy: svg(hog('joy')), hog_sad: svg(hog('sad')), hog_body: svg(hog('hi'), 'body'), hog_eyes: svg(hog('hi'), 'eyes'), hog_arm: svg(hog('hi'), 'arm') };
});
for (const [n, s] of Object.entries(hogs)) await shot('Garden', n, s, 200, 220);

/* ---------- бабочки: крыло и тело ---------- */
for (const [n, c, d] of [['wing_orange', '#ff9a1f', '#8a3000'], ['wing_blue', '#6bc4ff', '#0a3580'], ['wing_pink', '#ff86c8', '#8a1750']])
  await shot('Garden', n, `<svg class="box" width="32" height="48" viewBox="0 -24 32 48"><path d="M0 0C8-20 28-20 26-6 25 4 12 6 0 0ZM0 0C8 2 20 8 16 18 10 24 2 12 0 0Z" fill="${c}" stroke="${d}" stroke-width="3"/></svg>`, 32, 48);

/* ---------- сад: каждый предмет отдельной картинкой, место записано в art.json ---------- */
await p.setViewportSize({ width: 390, height: 844 });
await p.evaluate(() => { document.getElementById('stage').remove(); talk = () => {}; $('fx').remove(); $('say2').remove(); $('modal').classList.remove('on'); document.querySelectorAll('.bar,.foot').forEach(e => e.remove());
  const st = document.createElement('style'); st.textContent = '*{animation:none!important;transition:none!important}.it{opacity:1!important;transform:none!important}.weed{opacity:1!important}.pin{display:block!important}.pin g{opacity:1!important}body *{visibility:hidden!important}.show,.show *{visibility:visible!important}#home,.lay{background:none!important}.show .skip,.show .skip *{visibility:hidden!important}'; document.head.append(st); });
async function layer(folder, name, find, trim = true) {
  if (only && !name.startsWith(only)) return;
  mkdirSync(join(out, folder), { recursive: true });
  const r = await p.evaluate(({ find, trim }) => {
    document.querySelectorAll('.show,.skip').forEach(e => e.classList.remove('show', 'skip'));
    const e = (0, eval)(find); (Array.isArray(e) ? e : [e]).forEach(x => x.classList.add('show'));
    if (!trim) return { x: 0, y: 0, w: 390, h: 844 };
    let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
    const walk = n => { if (n.children.length && n.tagName !== 'text' && n.tagName !== 'use') return [...n.children].forEach(walk); const b = n.getBoundingClientRect(), w = 14; if (!b.width && !b.height) return; x0 = Math.min(x0, b.left - w); y0 = Math.min(y0, b.top - w); x1 = Math.max(x1, b.right + w); y1 = Math.max(y1, b.bottom + w); };
    (Array.isArray(e) ? e : [e]).forEach(walk);
    x0 = Math.max(0, Math.floor(x0)); y0 = Math.max(0, Math.floor(y0)); x1 = Math.min(390, Math.ceil(x1)); y1 = Math.min(844, Math.ceil(y1));
    return { x: x0, y: y0, w: x1 - x0, h: y1 - y0 };
  }, { find, trim });
  await p.screenshot({ path: join(out, folder, name + '.png'), omitBackground: trim, clip: { x: r.x, y: r.y, width: r.w, height: r.h } });
  art[name] = { file: `${folder}/${name}.png`, w: r.w, h: r.h, pad: [0, 0, 0, 0], border: [0, 0, 0, 0], x: r.x, y: r.y };
}
await layer('Garden', 'garden', `(document.querySelectorAll('#scene .it,#scene .weed').forEach(e=>e.classList.add('x')),[document.getElementById('scene')])`, false).catch(e => { throw e; });
if (!only || 'garden'.startsWith(only)) { // фон без предметов
  await p.evaluate(() => document.querySelectorAll('#scene .it,#scene .weed').forEach(e => e.classList.add('skip')));
  await p.screenshot({ path: join(out, 'Garden', 'garden.png'), clip: { x: 0, y: 0, width: 390, height: 844 } });
}
for (const id of ['path', 'bed', 'bench', 'tree', 'fount', 'lamp', 'green', 'gaz', 'garl', 'ball']) await layer('Garden', 'it_' + id, `document.querySelector('#scene [data-i="${id}"]')`);
for (const id of ['bed', 'bench', 'tree', 'fount', 'green', 'gaz']) await layer('Garden', 'weed_' + id, `document.querySelector('#scene [data-w="${id}"]')`);
for (let i = 0; i < 3; i++) await layer('Garden', 'cloud' + i, `document.querySelectorAll('#air .cl')[${i}]`);
await layer('Garden', 'title', `[...document.querySelectorAll('#top > g')].find(g=>g.querySelector('text')&&!g.classList.contains('pin'))`);
await layer('Garden', 'pin', `(()=>{const e=document.querySelector('#top .pin');e.querySelector('text').classList.add('skip');e.querySelector('text').remove();return e})()`);
await p.evaluate(() => { show('game'); document.querySelectorAll('#gbg .cl').forEach(e => e.remove()); });
await layer('Garden', 'game_bg', `document.getElementById('gbg')`, false);

/* пути бабочек: точки через равные промежутки */
art.flies = await p.evaluate(() => [...document.querySelectorAll('#top animateMotion')].map(m => {
  const path = document.createElementNS('http://www.w3.org/2000/svg', 'path'); path.setAttribute('d', m.getAttribute('path')); const n = path.getTotalLength();
  return { seconds: parseFloat(m.getAttribute('dur')), points: Array.from({ length: 48 }, (_, i) => { const q = path.getPointAtLength(n * i / 48); return [Math.round(q.x), Math.round(q.y)]; }).flat() };
}));
writeFileSync(new URL('art.json', import.meta.url), JSON.stringify(art, null, 1));
await browser.close();
