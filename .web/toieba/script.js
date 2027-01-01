(function () {
'use strict';
const $ = (s, el) => (el || document).querySelector(s), $$ = (s, el) => [...(el || document).querySelectorAll(s)];
const root = document.documentElement;
const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
const wait = ms => new Promise(ok => setTimeout(ok, ms));
const read = q => Toieba.interpret(q, { lang: 'ja' });
const esc = s => String(s).replace(/[&<>"']/g, c => '&#' + c.charCodeAt(0) + ';');
const art = (r, q, w) => { const [name, value] = tool(r, q, {}); return sprite(name, value, w); };
const label = r => String(r.label || '').replace(/\s*[(（]Enter ?で確定[)）]/, '');
const size = s => { const n = [...s].reduce((a, c) => a + (c > '\u0fff' ? 2 : 1), 0); return n > 24 ? ' long' : n > 12 ? ' mid' : ''; };
// 絵が跳ねる動き。トイエバと同じ
const hop = el => { if (el && !calm) el.animate([{ transform: 'translateY(7px)' }, { transform: 'translateY(-3px)', offset: .55 }, { transform: 'none' }], { duration: 260, easing: 'cubic-bezier(.2, .8, .2, 1)' }); };

const CROSS = '<svg viewBox="0 0 24 24" width="17" height="17" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18"/></svg>';
const AGAIN = '<svg viewBox="0 0 24 24" width="17" height="17" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M21 12a9 9 0 1 1-2.6-6.4"/><path d="M21 3v6h-6"/></svg>';

let toastTimer;
function toast(s, undo) {
  const t = $('.toast');
  t.textContent = s;
  if (undo) {
    const b = document.createElement('button');
    b.type = 'button'; b.textContent = '元に戻す';
    b.onclick = () => { undo(); t.classList.remove('on'); };
    t.append(b);
  }
  t.classList.add('on');
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => t.classList.remove('on'), undo ? 5000 : 2000);
}

function card(r, q, w, max) {
  const big = String(r.big || label(r));
  return '<div class="one"><div class="art" aria-hidden="true">' + art(r, q, w) + '</div><div>' +
    (r.big ? '<p class="label">' + esc(label(r)) + '</p>' : '') +
    '<button class="big' + size(big) + '" type="button">' + (r.swatch ? '<i style="background:' + esc(r.swatch) + '"></i>' : '') + esc(big) + '</button></div>' +
    '<div class="rows">' + (r.rows || []).slice(0, max).map(x => '<p><span>' + esc(x[0]) + '</span><b>' + esc(x[1]) + '</b></p>').join('') + '</div></div>';
}

// Enter か、答えを押したとき
function use(r, t) {
  if (!r) return;
  const a = r.action;
  if (a && a.type === 'theme') return set.theme(a.value === 'light' ? 'light' : 'dark');
  if (a && a.type === 'accent') return color(a.value || FIRST);
  if (a && a.type === 'todoAdd') { todos.push({ text: a.text }); drawTodos(); return toast('ToDo に追加しました'); }
  if (a && a.type === 'timerAdd') { timers.push({ text: a.label, ms: a.ms, end: Date.now() + a.ms }); drawTimers(); return toast('タイマーを始めました'); }
  if (a || r.panel) return toast('ブラウザ版かアプリ版で使えます');
  navigator.clipboard.writeText(r.copy || r.big).then(() => toast('コピーしました'), () => toast('コピーできませんでした'));
}

// トイエバの窓。div.tool の中に入力欄と答えを作る
const tools = new Map();
function make(el) {
  const main = el.classList.contains('main');
  el.innerHTML = '<div class="ask"><input type="text" aria-label="トイエバを試す" autocomplete="off" autocapitalize="off" spellcheck="false" enterkeyhint="done"><button class="again" type="button" aria-label="作り直す">' + AGAIN + '</button><button class="clear" type="button" aria-label="消す">' + CROSS + '</button></div><div class="answer"></div>';
  const q = $('input', el), box = $('.answer', el), block = el.closest('.block');
  let now = [], clock, kind = '', typing = 0;
  function draw() {
    box.innerHTML = now.length > 1 ? '<div class="both">' + now.slice(0, 2).map(r => card(r, q.value, 96, 0)).join('') + '</div>' : now[0] ? card(now[0], q.value, main ? 128 : 96, 3) : '';
    $$('.big', box).forEach((b, i) => { b.onclick = () => use(now[i]); });
  }
  function show(jump) {
    clearInterval(clock);
    now = read(q.value);
    $('.clear', el).hidden = !q.value;
    $('.again', el).hidden = !(now[0] && now[0].regen);
    draw();
    const k = now.map(r => r.id).join();
    if (jump || k !== kind) $$('.art svg', box).forEach(hop);
    kind = k;
    if (now[0] && now[0].refresh) clock = setInterval(() => { Object.assign(now[0], now[0].refresh()); draw(); }, 1000);
    if (block) $$('.try', block).forEach(b => b.setAttribute('aria-pressed', b.textContent === q.value));
  }
  const put = s => { typing++; q.value = s; show(); };
  async function type(s) {
    const me = ++typing;
    if (calm) return put(s);
    for (let i = 1; i <= s.length; i++) {
      q.value = s.slice(0, i); show();
      await wait(45);
      if (me !== typing) return;
    }
  }
  q.oninput = () => { typing++; show(); };
  q.onfocus = () => q.select();
  q.onkeydown = e => {
    if (e.isComposing) return;
    if (e.key === 'Enter') use(now[0]);
    if (e.key === 'Escape') put('');
  };
  $('.clear', el).onclick = () => { put(''); q.focus(); };
  $('.again', el).onclick = () => show(true);
  tools.set(el, { put, type });
  put(el.dataset.q);
}

// ToDo とタイマーの見本
const todos = [{ text: 'レポートを出す' }, { text: '歯医者を予約する' }, { text: '図書館に本を返す', done: true }], timers = [{ text: '集中', ms: 1500000, end: Date.now() + 1122000 }];
const left = x => Math.max(0, x.end - Date.now());
const mmss = ms => { const s = Math.ceil(ms / 1000); return (s >= 3600 ? Math.floor(s / 3600) + ':' : '') + String(Math.floor(s / 60) % 60).padStart(2, '0') + ':' + String(s % 60).padStart(2, '0'); };
function remove(list, i, draw) {
  const x = list.splice(i, 1)[0];
  draw();
  toast(x.text + ' を消しました', () => { list.splice(i, 0, x); draw(); });
}
function drawTodos() {
  $('.todos').innerHTML = todos.map(x => '<li class="' + (x.done ? 'done' : '') + '"><button class="check" type="button" aria-label="完了" aria-pressed="' + !!x.done + '"></button><span>' + esc(x.text) + '</span><button class="del" type="button" aria-label="消す">' + CROSS + '</button></li>').join('');
  $$('.todos li').forEach((li, i) => {
    $('.check', li).onclick = () => { todos[i].done = !todos[i].done; drawTodos(); $$('.todos .check')[i].focus(); };
    $('.del', li).onclick = () => remove(todos, i, drawTodos);
  });
}
function drawTimers() {
  $('.timers').innerHTML = timers.map(x => '<li><span>' + esc(x.text) + '</span><time></time><button class="del" type="button" aria-label="消す">' + CROSS + '</button></li>').join('');
  $$('.timers .del').forEach((b, i) => { b.onclick = () => remove(timers, i, drawTimers); });
  tick();
}
function tick() {
  $$('.timers li').forEach((li, i) => {
    const x = timers[i], ms = left(x);
    $('time', li).textContent = ms ? mmss(ms) : '終了';
    li.style.setProperty('--left', ms / x.ms);
    if (!ms && !x.rang) { x.rang = true; toast(x.text + ' の時間です'); }
  });
}
setInterval(tick, 500);

// 見た目
const COLORS = { '#95af9d': '緑', '#d97757': 'オレンジ', '#5b8fd9': '青', '#c9a243': '黄', '#9a6fb0': '紫', '#d9708f': 'ピンク', '#4fa3a5': '青緑', '#7d7f86': 'グレー' }, FIRST = '#95af9d';
const FACES = { round: 'Zen+Maru+Gothic:wght@400;500;700', serif: 'Shippori+Mincho:wght@400;500;700', dot: 'DotGothic16' };
const press = (box, v) => $$('button', box).forEach(b => b.setAttribute('aria-pressed', b.dataset.v === v));
function color(c) { c = c.toLowerCase(); root.style.setProperty('--accent', c); artTheme(c); press($('.colors'), c); }
const set = {
  theme(v) { root.dataset.theme = v; press($('[data-set=theme]'), v); },
  round(v) { root.dataset.round = v; press($('[data-set=round]'), v); },
  face(v) {
    if (FACES[v]) {
      const l = document.createElement('link');
      l.rel = 'stylesheet'; l.href = 'https://fonts.googleapis.com/css2?family=' + FACES[v] + '&display=swap';
      document.head.append(l);
      delete FACES[v];
    }
    root.dataset.face = v; press($('[data-set=face]'), v);
  },
};
$('.colors').innerHTML = Object.keys(COLORS).map(c => '<button type="button" data-v="' + c + '" style="--c:' + c + '" aria-label="' + COLORS[c] + '"></button>').join('');
$('.colors').onclick = e => { const b = e.target.closest('button'); if (b) { color(b.dataset.v); $$('.scene svg').forEach(hop); } };
$$('[data-set]').forEach(box => { box.onclick = e => { const b = e.target.closest('button'); if (b) set[box.dataset.set](b.dataset.v); }; });
// 棚の上の段と下の段。[入力, 幅]
const SHELF = [[['1+1', 128], ['設定', 96], ['3割引 5000', 128]], [['pass 16', 128], ['使い方', 96], ['5分タイマー', 128]]];
$('.scene').innerHTML = SHELF.map(a => '<div>' + a.map(x => art(read(x[0])[0], x[0], x[1])).join('') + '</div>').join('');

// 窓と、押せる例
$$('.tool').forEach(make);
$$('.things button').forEach(b => {
  const s = b.dataset.put;
  b.type = 'button';
  b.setAttribute('aria-label', s);
  b.innerHTML = art(read(s)[0], s, 32 * b.dataset.w);
  b.onclick = () => { hop(b.firstChild); tools.get($('.main')).type(s); };
});
// 日付: 大きな日めくりと答え
const day = $('.panel');
let dayClock;
function date(s) {
  clearInterval(dayClock);
  const r = read(s)[0];
  const draw = () => {
    const big = String(r.big);
    day.innerHTML = art(r, s, 160) + '<div><p class="label">' + esc(label(r)) + '</p><p class="big' + size(big) + '">' + esc(big) + '</p><div class="rows">' + r.rows.slice(0, 3).map(x => '<p><span>' + esc(x[0]) + '</span><b>' + esc(x[1]) + '</b></p>').join('') + '</div></div>';
  };
  draw();
  hop(day.firstChild);
  if (r.refresh) dayClock = setInterval(() => { Object.assign(r, r.refresh()); draw(); }, 1000);
  $$('.try', day.parentNode).forEach(b => b.setAttribute('aria-pressed', b.textContent === s));
}
tools.set(day, { type: date });
// 単位
$$('.pairs li').forEach(li => {
  const s = li.textContent.trim(), r = read(s)[0];
  li.innerHTML = art(r, s, 64) + '<span>' + esc(s) + '</span><b>' + esc(r.big) + '</b>';
});
$$('.block ul li').forEach(li => {
  const s = li.textContent.trim(), t = tools.get($('.tool, .panel', li.closest('.block')));
  if (!t || li.closest('.lists')) return;
  li.innerHTML = '<button class="try" type="button">' + esc(s) + '</button>';
  li.firstChild.onclick = () => t.type(s);
});
$$('.try').forEach(b => b.setAttribute('aria-pressed', b.textContent === $('.tool, .panel', b.closest('.block')).dataset.q));
date(day.dataset.q);
drawTodos();
drawTimers();

// 運まかせ
$$('[data-roll]').forEach(b => {
  const s = b.dataset.roll;
  const roll = () => { const r = read(s)[0]; b.innerHTML = art(r, s, 128) + '<b>' + esc(r.big) + '</b><span>' + esc(s) + '</span>'; };
  roll();
  b.onclick = () => { roll(); hop(b.firstChild); };
});

// 色あいとパスワードの長さ
const hex = h => { const f = n => { const k = (n + h / 30) % 12; return Math.round(255 * (.604 - .247 * Math.max(-1, Math.min(k - 3, 9 - k, 1)))).toString(16).padStart(2, '0'); }; return '#' + f(0) + f(8) + f(4); };
const paint = $('.paint');
function dye(s) {
  const r = read(s)[0], [x, y, z] = [1, 3, 5].map(i => parseInt(r.swatch.slice(i, i + 2), 16));
  paint.style.setProperty('--c', r.swatch);
  paint.style.color = x * .299 + y * .587 + z * .114 > 140 ? '#2E2C28' : '#FBFAF7';
  paint.innerHTML = '<div class="can">' + sprite('color', { c: r.swatch }, 160) + '</div><button class="big" type="button">' + esc(r.big) + '</button>' + [0, 2].map(i => '<p>' + esc(r.rows[i][1]) + '</p>').join('');
  $('.big', paint).onclick = () => use(r);
}
dye(paint.dataset.q);
$('.hue').oninput = e => dye(hex(+e.target.value));
$('.len input').oninput = e => { $('.len output').textContent = e.target.value; tools.get($('.pass .tool')).put('pass ' + e.target.value); };

// アプリ版の画面 (見本は Windows のもの)
const found = (q, k, kind, name, sub, also) => '<div class="line">' + esc(q) + '</div><div class="found"><div class="art">' + art({ kind: k }, '', 64) + '</div><div><p class="label">' + kind + '</p><p class="big">' + name + '</p><small>' + sub + '</small></div><em>Enter で開く</em></div><div class="also">ほかに ' + also.map(x => '<span>' + art({ kind: x[0] }, '', 32) + esc(x[1]) + '</span>').join('') + '</div>';
$('[data-launch=setting]').innerHTML = found('ディスプレイ', 'setting', '設定', '<mark>ディスプレイ</mark>', 'Windows の設定', [['web', 'Googleで「ディスプレイ」を検索']]);
$('[data-launch=path]').innerHTML = found('path=C:\\書類 請求書', 'file', 'ファイル', '<mark>請求書</mark>_12月.pdf', 'C:\\書類\\2026\\12月', [['file', '請求書_11月.pdf'], ['folder', '請求書の控え']]);

// 料金とデータの絵
$$('[data-art]').forEach(el => el.insertAdjacentHTML('afterbegin', sprite(el.dataset.art, { up: true }, el.closest('li') ? 64 : 160)));

// 入れかた。見ている人のパソコンのものを、はじめに出す
const install = $('.install'), ua = navigator.userAgent;
const pick = os => {
  $$('[data-os]', install).forEach(b => b.setAttribute('aria-pressed', b.dataset.os === os));
  $$('[data-for]', install).forEach(x => { x.hidden = x.dataset.for !== os; });
  $('.go', install).href = '/monooki/toieba-app/#' + os;
};
$$('[data-os]', install).forEach(b => { b.onclick = () => pick(b.dataset.os); });
const mac = /Mac/.test(ua) && !/Mobile/.test(ua);
pick(mac ? 'mac' : /Linux|X11/.test(ua) && !/Android/.test(ua) ? 'linux' : 'windows');

// はじめかた。Mac で見ているときは、Mac のキーの名前にする
if (mac) $$('#start kbd').forEach(k => { k.textContent = { Alt: '⌥', Space: 'space', Enter: 'return' }[k.textContent]; });
const stage = $('.stage'), steps = $$('.steps button'), typed = $('.typed'), paste = $('.paste'), DEMO = '3980円の2割引';
const key = async k => { const el = $('[data-k=' + k + ']'); el.classList.add('down'); await wait(180); el.classList.remove('down'); };
$('.stage .answer').innerHTML = card(read(DEMO)[0], DEMO, 96, 0);
$('.stage .big').tabIndex = -1;
let run = 0;
function still(i) {   // i 番目の手順が終わったところ
  steps.forEach((b, j) => b.classList.toggle('on', i === j));
  stage.classList.toggle('open', i < 2);
  stage.classList.toggle('typed', i === 1);
  typed.textContent = i === 1 ? DEMO : '';
  paste.classList.remove('gone');
  paste.textContent = i === 2 ? read(DEMO)[0].big + '円' : '';
}
// from 番目の手順から始めて、最後まで行ったら、少し止まってくり返す。hold は最初の手順のあとで止まる長さ
async function play(from, hold) {
  const me = ++run, go = () => me === run;
  if (calm) return still(from);
  for (let i = from; ; i = (i + 1) % 3) {
    if (i === 0 && paste.textContent) { paste.classList.add('gone'); await wait(400); if (!go()) return; }   // 貼ったものを消してから、もう一度
    if (i === 0) { still(0); stage.classList.remove('open'); await wait(500); if (!go()) return; key('alt'); await key('space'); if (!go()) return; stage.classList.add('open'); await wait(1100); }
    if (i === 1) {
      still(0); steps.forEach((b, j) => b.classList.toggle('on', j === 1));
      for (let n = 1; n <= DEMO.length; n++) { typed.textContent = DEMO.slice(0, n); if (n === 4) { stage.classList.add('typed'); hop($('.stage .art svg')); } await wait(110); if (!go()) return; }
      await wait(1300);
    }
    if (i === 2) { still(1); steps.forEach((b, j) => b.classList.toggle('on', j === 2)); await wait(300); if (!go()) return; await key('enter'); if (!go()) return; stage.classList.remove('open', 'typed'); await wait(600); if (!go()) return; still(2); }
    if (!go()) return;
    await wait(hold || (i === 2 ? 3600 : 0)); hold = 0;
    if (!go()) return;
  }
}
steps.forEach((b, i) => { b.onclick = () => play(i, 5000); });
still(calm ? 1 : 0);
// 見えているあいだだけ動かす。戻ってきたら、はじめから
if (!calm) {
  let seen = false;
  const look = () => { if (seen && !document.hidden) play(0); else run++; };
  new IntersectionObserver(e => { const v = e[e.length - 1].isIntersecting; if (v !== seen) { seen = v; look(); } }, { threshold: .4 }).observe(stage);
  document.addEventListener('visibilitychange', look);
}

color(FIRST); set.theme(root.dataset.theme); set.round('round'); set.face('std');

// 今の版
fetch('/monooki/toieba-app/version.json').then(r => r.json()).then(v => {
  $$('.ver').forEach(el => { el.textContent = 'v' + v.version; });
}).catch(() => {});
})();
