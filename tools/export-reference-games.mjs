// node export-reference-games.mjs путь/к/index.html > ../tests/Match3.Core.Tests/reference-games.json
// Играет партии в веб-версии с заданным зерном и записывает поле после каждого действия.
// Тест на C# повторяет те же действия с тем же зерном и должен получить то же самое.
import { page } from './browser.mjs';

const patch = s => s
  .replace("const calm = matchMedia('(prefers-reduced-motion:reduce)').matches;", 'const calm = true;')
  .replace('const wait = ms => new Promise(r => setTimeout(r, ms * speed));', 'const wait = () => Promise.resolve();')
  .replace('480 + rand(160)', '480'); // случайность только для картинки, к правилам не относится

const { browser, page: p } = await page({ patch });
const games = await p.evaluate(async () => {
  const rng = seed => { let a = seed >>> 0; const f = () => { a = (a + 0x6D2B79F5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; f.state = () => a; return f; };
  armHint = () => {}; talk = () => {}; tone = () => {}; flyer = async () => {}; music = () => {};
  lose = async () => { over = 'lost'; }; finale = async () => { over = 'won'; };
  let over = '';
  const LETTER = { '': '', h: 'h', v: 'v', b: 'b', r: 'r', p: 'p' };
  // клетка: цвет или буква спецфишки, затем препятствие, мох, лёд
  const snap = r => ({
    cells: grid.map((x, k) => hole[k] ? '#' : (x ? (x.sp ? LETTER[x.sp] : x.t) : '_') + (box[k] ? ({ crate: 'c', pot: 'f', bramble: 'b' })[kind[k]] + box[k] : '') + (moss[k] ? 'm' + moss[k] : '') + (ice[k] ? 'i' : '')).join(' '),
    goals: goals.map(g => g.left).join(','), moves, rng: r.state()
  });
  const playOne = async (level, seed, gifts) => {
    const r = rng(seed), choose = rng(seed ^ 0x5bd1e995); // ходы выбирает отдельный генератор
    Math.random = r; over = '';
    S.level = level; speed = 1;
    L = levelDef(level); goals = L.goals; moves = L.moves;
    const m = [...L.map];
    hole = m.map(x => x === '#'); box = m.map(x => ({ c: 1, C: 2, f: 3, b: 1 })[x] || 0); kind = m.map(x => x === 'f' ? 'pot' : x === 'b' ? 'bramble' : 'crate'); turn = false; moss = m.map(x => x === 'm' ? 1 : x === 'M' ? 2 : 0); ice = m.map(x => x === 'i' ? 1 : 0);
    grid = Array(SIZE).fill(null); buildCells(); flying = 0;
    for (let k = 0; k < SIZE; k++) if (free(k)) put(k, mk(0));
    recolor();
    mix([...grid.keys()].filter(k => typeAt(k) >= 0 && !ice[k])).slice(0, gifts.length).forEach((k, i) => setSp(grid[k], gifts[i]));
    S.inv = { hammer: 99, wind: 99, shuffle: 99, h: 0, b: 0, r: 0 }; inGame = true;
    show('game'); drawGoals();
    const game = { level, seed, gifts: gifts.join(''), start: snap(r), turns: [] };
    const roll = n => Math.floor(choose() * n);
    for (let i = 0; i < 70 && !over; i++) {
      busy = false;
      const swaps = [], specials = [];
      for (let k = 0; k < SIZE; k++) {
        if (grid[k] && grid[k].sp && !ice[k]) specials.push(k);
        for (const j of [col(k) < C - 1 ? k + 1 : -1, row(k) < R - 1 ? k + C : -1]) {
          if (j < 0 || !movable(k) || !movable(j)) continue;
          const a = grid[k], b = grid[j], T = types();
          if (a.sp && b.sp) { swaps.push([k, j], [j, k], [k, j], [j, k], [k, j]); continue; } // пары спецфишек пробуем чаще
          if (a.sp || b.sp) { swaps.push([k, j]); continue; }
          if (a.t === b.t) continue;
          T[k] = b.t; T[j] = a.t; if (groups(T).length) swaps.push([k, j]);
        }
      }
      const dice = roll(20); let act;
      if (dice === 0) { let k; do k = roll(SIZE); while (hole[k]); act = ['hammer', k]; aim = 'hammer'; await useAim(k); }
      else if (dice === 1) { let k; do k = roll(SIZE); while (hole[k]); act = ['wind', k]; aim = 'wind'; await useAim(k); }
      else if (dice === 2) { act = ['shuffle']; recolor(); await resolve(); await after(); }
      else if (dice === 3) { let k, j, n = 0; do { k = roll(SIZE); j = near(k)[roll(near(k).length)]; } while (n++ < 200 && (!movable(k) || !movable(j))); act = ['swap', k, j]; if (movable(k) && movable(j)) await trySwap(k, j); }
      else if (dice < 6 && specials.length) { const k = specials[roll(specials.length)]; act = ['tap', k]; await tapSpecial(k); }
      else { if (!swaps.length) break; const [k, j] = swaps[roll(swaps.length)]; act = ['swap', k, j]; await trySwap(k, j); }
      game.turns.push({ act: act.join(' '), state: over, ...snap(r) });
      if (over === 'lost' && roll(2)) { over = ''; moves += 5; await after(); game.turns.push({ act: 'moves 5', state: over, ...snap(r) }); }
    }
    if (over === 'won') {
      // тот же салют, что в finale(): до 12 ходов становятся спецфишками, затем до трёх волн
      const pool = mix([...grid.keys()].filter(k => typeAt(k) >= 0 && !ice[k])).slice(0, Math.min(moves, 12));
      for (const k of pool) setSp(grid[k], pick(['h', 'v', 'b']));
      moves = 0;
      for (let i = 0; i < 3; i++) { const ks = [...grid.keys()].filter(k => grid[k] && grid[k].sp); if (!ks.length) break; await resolve({ hit: ks, fired: [] }); }
      game.turns.push({ act: 'finale', state: 'won', ...snap(r) });
    }
    return game;
  };
  const games = [];
  for (let level = 1; level <= 60; level++) for (let g = 0; g < 4; g++) games.push(await playOne(level, level * 1000 + g * 77 + 5, [[], ['h'], ['h', 'b', 'r'], ['b', 'r']][g]));
  return games;
});
await browser.close();
process.stdout.write('[\n' + games.map(g => JSON.stringify(g)).join(',\n') + '\n]\n');
console.error(`Партий: ${games.length}, действий: ${games.reduce((n, g) => n + g.turns.length, 0)}, побед: ${games.filter(g => g.turns.some(t => t.state === 'won')).length}`);
