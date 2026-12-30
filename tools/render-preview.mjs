// node render-preview.mjs папка_кадров [начало имени]: снимает HTML-кадры tests/Preview в PNG.
import { readdirSync, readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import chromium from '@sparticuz/chromium';
import { chromium as playwright } from 'playwright-core';
const dir = resolve(process.argv[2]), only = process.argv[3] || '';
const browser = await playwright.launch({ executablePath: await chromium.executablePath(), args: [...chromium.args, '--allow-file-access-from-files'], headless: true });
const files = readdirSync(dir).filter(f => f.endsWith('.html') && f.startsWith(only));
await Promise.all([0, 1, 2, 3].map(async n => {
  for (let i = n; i < files.length; i += 4) {
    const f = join(dir, files[i]), [, w, h] = readFileSync(f, 'utf8').match(/body\{margin:0;width:(\d+)px;height:(\d+)px/);
    const p = await browser.newPage({ viewport: { width: +w, height: +h } });
    await p.goto('file://' + f); await p.evaluate(() => document.fonts.ready);
    await p.screenshot({ path: f.replace(/html$/, 'png') });
    await p.close();
  }
}));
await browser.close();
