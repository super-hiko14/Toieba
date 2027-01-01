import { firefox, webkit } from 'playwright'; import fs from 'fs'; import http from 'http'; import path from 'path';
const types = { '.html': 'text/html; charset=utf-8', '.css': 'text/css', '.js': 'text/javascript', '.json': 'application/json', '.png': 'image/png', '.svg': 'image/svg+xml', '.woff2': 'font/woff2', '.ico': 'image/x-icon' };
http.createServer((q, r) => { let f = '.web' + decodeURIComponent(q.url.split(/[?#]/)[0]); if (f.endsWith('/')) f += 'index.html'; fs.readFile(f, (e, d) => { r.writeHead(e ? 404 : 200, { 'content-type': types[path.extname(f)] || 'application/octet-stream' }); r.end(d); }); }).listen(8097);
const name = process.argv[2], eng = { firefox, webkit }[name], tag = process.platform + '-' + name, out = 'out/browsers/'; fs.mkdirSync(out, { recursive: true });
const b = await eng.launch(), log = []; const say = (...a) => { console.log(...a); log.push(a.join(' ')); };
say(tag, b.version());
const mk = async (w, o = {}) => { const c = await b.newContext({ viewport: { width: w, height: 900 }, locale: 'ja-JP', ...o }); const p = await c.newPage(); p.on('pageerror', e => say('エラー', e)); return p; };
const over = p => p.evaluate(() => { const W = document.documentElement.clientWidth, out = []; for (const e of document.querySelectorAll('body *')) { if (e.closest('svg') || e.closest('.toast') || !e.getClientRects().length) continue; const q = e.getBoundingClientRect(); if (q.right > W + 1 || q.left < -1) out.push(e.tagName + '.' + e.className + ' ' + Math.round(q.left) + '-' + Math.round(q.right)); } return [...new Set(out)].slice(0, 5); });
for (const u of ['toieba/', 'toieba/changelog/', 'monooki/toieba-app/', 'monooki/toieba-windows/']) {
  const p = await mk(1280); await p.goto('http://127.0.0.1:8097/' + u, { waitUntil: 'networkidle' }); let n = 0;
  for (const f of u === 'toieba/' ? ['std', 'round', 'serif', 'dot'] : ['']) {
    if (f) { await p.click(`[data-set=face] [data-v=${f}]`); await p.waitForTimeout(1500); await p.evaluate(() => document.fonts.ready); }
    for (const w of [320, 360, 390, 430, 600, 768, 900, 980, 1000, 1100, 1280, 1440]) { await p.setViewportSize({ width: w, height: 900 }); await p.waitForTimeout(120); const r = await over(p); if (r.length) { n++; say('はみ出し', u, f, w, r.join(' | ')); } }
    if (f) { await p.setViewportSize({ width: 1280, height: 900 }); await p.waitForTimeout(300); say(f, await p.evaluate(() => { const B = (a, s) => Math.round(document.querySelector(a + ' ' + s).getBoundingClientRect().bottom), d = (...x) => Math.max(...x) - Math.min(...x); return ['底のズレ 計算', d(B('.calc', '.text'), B('.calc', '.tool')), 'ToDo', d(B('.todo', '.text'), B('.todo', '.lists')), '色とパスワード', d(B('.paint', '.can') * 0 + Math.round(document.querySelector('.paint').getBoundingClientRect().bottom), B('.pass', '.tool')), 'ボタン', [...document.querySelectorAll('.enter a')].map(e => Math.round(e.getBoundingClientRect().height))].join(' '); })); }
  }
  say(u, 'はみ出し', n); await p.context().close();
}
{ // はじめかた
  const p = await mk(1280); await p.goto('http://127.0.0.1:8097/toieba/', { waitUntil: 'networkidle' });
  const st = () => p.evaluate(() => [...document.querySelectorAll('.steps button')].findIndex(x => x.classList.contains('on')) + 1);
  const watch = async ms => { let s = ''; const t = Date.now(); while (Date.now() - t < ms) { const x = String(await st()); if (!s.endsWith(x)) s += x; await p.waitForTimeout(80); } return s; };
  await p.evaluate(() => document.querySelector('.stage').scrollIntoView({ block: 'center', behavior: 'instant' })); say('見えてから20秒', await watch(20000));
  await p.click('.steps li:nth-child(2) button'); await p.waitForTimeout(6000); say('2を押して6秒後', await st());
  await p.evaluate(() => scrollTo({ top: 99999, behavior: 'instant' })); await p.waitForTimeout(700); const a = await st(); await p.waitForTimeout(3000); say('離れているあいだ', a, await st());
  await p.evaluate(() => document.querySelector('.stage').scrollIntoView({ block: 'center', behavior: 'instant' })); say('戻って10秒', await watch(10000)); await p.context().close();
}
for (const [n, u, w, o] of [['pc', 'toieba/', 1280, {}], ['dark', 'toieba/', 1280, { colorScheme: 'dark' }], ['sp', 'toieba/', 390, {}], ['log', 'toieba/changelog/', 1280, {}], ['dl', 'monooki/toieba-app/#mac', 390, {}]]) {
  const p = await mk(w, o); await p.goto('http://127.0.0.1:8097/' + u, { waitUntil: 'networkidle' }); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(800);
  await p.screenshot({ path: out + tag + '-' + n + '.jpg', type: 'jpeg', quality: 70, fullPage: true }); await p.context().close();
}
fs.writeFileSync(out + tag + '.txt', log.join('\n') + '\n'); await b.close(); process.exit(0);
