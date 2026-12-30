// Открывает веб-версию игры в браузере без сети. Путь к её файлу index.html передаётся первым аргументом скрипта.
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import chromium from '@sparticuz/chromium';
import { chromium as playwright } from 'playwright-core';

export const page = async ({ width = 390, height = 844, scale = 1, patch = s => s, fonts = '' } = {}) => {
  const file = process.argv[2];
  if (!file) { console.error('Укажите путь к index.html веб-версии'); process.exit(1); }
  const html = patch(readFileSync(resolve(file), 'utf8').replace(/<link rel="stylesheet" href="https:\/\/fonts[^>]*>/, `<style>${fonts}</style>`));
  const browser = await playwright.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
  const p = await browser.newPage({ viewport: { width, height }, deviceScaleFactor: scale });
  p.on('pageerror', e => { console.error('Ошибка страницы:', e.message); process.exitCode = 1; });
  await p.route('**/*', r => r.request().url() === 'http://game.local/' ? r.fulfill({ contentType: 'text/html; charset=utf-8', body: html }) : r.abort());
  await p.goto('http://game.local/');
  return { browser, page: p };
};
