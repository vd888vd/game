// node export-levels.mjs путь/к/index.html > ../Assets/Data/levels.json
import { page } from './browser.mjs';
const { browser, page: p } = await page();
const data = await p.evaluate(() => ({
  levels: LV.map(([m, want, moves, tip]) => ({ map: MAPS[m], collect: Object.entries(want).map(([c, n]) => ({ color: +c, count: n })), moves, tip: tip || '' })),
  loop: LOOP.map(m => ({ name: m, map: MAPS[m], moves: BASE[m] }))
}));
await browser.close();
const list = a => a.map(x => '    ' + JSON.stringify(x)).join(',\n');
process.stdout.write(`{\n  "levels": [\n${list(data.levels)}\n  ],\n  "loop": [\n${list(data.loop)}\n  ]\n}\n`);
