/* ===================== トイエバ 答えの左のドット絵 =====================
 * 32x28 のマスに四角を置いて描く。皿と影はトイエバのアイコンと同じ作り。
 *   window.sprite(名前, 値, 幅px) -> SVG の文字列
 *   window.artTheme('#rrggbb')  絵の色をテーマカラーに合わせる (出ている絵もすぐ変わる)
 *   window.tool(答え, 入力, { todos, timers }) -> [名前, 値]  どの答えにどの絵を出すか */
(() => {
const DIG = {'0':'111101101101111','1':'010110010010111','2':'111001111100111','3':'111001011001111','4':'101101111001001','5':'111100111001111','6':'111100111101111','7':'111001001010010','8':'111101111101111','9':'111101111001111',':':'000010000010000','%':'101001010100101','-':'000000111000000','?':'111001011000010'};
// テーマカラーで変わる色。初期の色 (下の緑) のときは、ここに書いた値そのまま。
//   g gd gl k = 本体・影・明るい面・濃い線   q qd ql = 本体と並べて見分ける相手の色   s = 本体の上の小さな黄色
//   t td tl = 値札と使い方の本。初期の色では赤、ほかの色を選んだら本体と同じ色
const BASE = { g:'#95af9d', gd:'#728b7b', gl:'#bccfc2', k:'#38443c', q:'#cf8166', qd:'#a9624b', ql:'#e3a58f', s:'#dcb865', t:'#cf8166', td:'#a9624b', tl:'#e3a58f' };
// 変わらない色 (紙の白、差し色の赤と黄、水の青)。鳥居や温度計の赤のように、色に意味があるものはこちら
const C = { w:'#fbfaf7', w2:'#e6e4dd', w3:'#cbcac6', r:'#cf8166', rd:'#a9624b', y:'#dcb865', yd:'#b8944a', b:'#a9c4cf' };
for (const k in BASE) C[k] = 'var(--art-' + k + ',' + BASE[k] + ')';
// 明るさ・鮮やかさ・色合いに分けて (OKLCH)、元の緑と同じ段差で影と明るい面を作る
const lin = v => (v /= 255) <= .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4, gam = v => v <= .0031308 ? v * 12.92 : 1.055 * v ** (1 / 2.4) - .055;
function toLab(hex) {
  const [r, g, b] = [1, 3, 5].map(i => lin(parseInt(hex.slice(i, i + 2), 16)));
  const l = Math.cbrt(.4122214708 * r + .5363325363 * g + .0514459929 * b), m = Math.cbrt(.2119034982 * r + .6806995451 * g + .1073969566 * b), s = Math.cbrt(.0883024619 * r + .2817188376 * g + .6299787005 * b);
  return [.2104542553 * l + .793617785 * m - .0040720468 * s, 1.9779984951 * l - 2.428592205 * m + .4505937099 * s, .0259040371 * l + .7827717662 * m - .808675766 * s];
}
function toHex(L, a, b) {   // 画面に出せない鮮やかさなら、出せるところまで落とす
  for (let i = 0; ; i++, a *= .94, b *= .94) {
    const l = (L + .3963377774 * a + .2158037573 * b) ** 3, m = (L - .1055613458 * a - .0638541728 * b) ** 3, s = (L - .0894841775 * a - 1.291485548 * b) ** 3;
    const c = [4.0767416621 * l - 3.3077115913 * m + .2309699292 * s, -1.2684380046 * l + 2.6097574011 * m - .3413193965 * s, -.0041960863 * l - .7034186147 * m + 1.707614701 * s];
    if (i > 80 || c.every(v => v > -.002 && v < 1.002)) return '#' + c.map(v => Math.round(Math.max(0, Math.min(1, gam(Math.max(0, v)))) * 255).toString(16).padStart(2, '0')).join('');
  }
}
const gap = (x, y) => { const a = toLab(x), b = toLab(y); return Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]); };
function shades(hex) {
  hex = String(hex).toLowerCase();
  if (!/^#[0-9a-f]{6}$/.test(hex) || hex === BASE.g) return BASE;
  const [l, a, b] = toLab(hex), L = Math.max(.54, Math.min(.82, l));   // 明るすぎ・暗すぎの色は、影と白い部分が見分けられる明るさに寄せる
  const o = Object.assign({}, BASE), n = Math.min(1, .03 / (Math.hypot(a, b) || 1));
  o.g = L === l ? hex : toHex(L, a, b);
  o.gd = toHex(L - .117, a * .95, b * .95);
  o.gl = toHex(L + .107 * (L > .729 ? (.93 - L) / .201 : 1), a * .7, b * .7);
  o.k = toHex(Math.min(.373, L - .237), a * n, b * n);
  const q = toLab(BASE.q), turn = Math.abs(Math.atan2(a * q[2] - b * q[1], a * q[1] + b * q[2])) * 57.3;   // 赤との色合いの差 (度)
  if (gap(o.g, BASE.q) < .09 || Math.hypot(a, b) > .06 && turn < 40) { o.q = BASE.g; o.qd = BASE.gd; o.ql = BASE.gl; }   // 本体が赤に近いときは、相手を元の緑にする
  if (gap(o.g, BASE.s) < .09) o.s = C.w;
  o.t = o.g; o.td = o.gd; o.tl = o.gl;
  return o;
}
let themed = '';
window.artTheme = hex => { if (hex === themed) return; themed = hex; const o = shades(hex); for (const k in o) document.documentElement.style.setProperty('--art-' + k, o[k]); };
window.artTheme.shades = shades;
function canvas() {
  const R = [];
  const p = (c, x, y, w = 1, h = 1) => { if (w > 0 && h > 0) R.push('<rect x="' + x + '" y="' + y + '" width="' + w + '" height="' + h + (c[0] === 'v' ? '" style="fill:' : '" fill="') + c + '"/>'); };
  const num = (s, x, y, c, k = 1) => { for (const ch of String(s)) { const d = DIG[ch]; if (d) { for (let i = 0; i < 15; i++) if (d[i] === '1') p(c, x + (i % 3) * k, y + (i / 3 | 0) * k, k, k); } x += 4 * k; } };
  const disc = (cx, cy, r, c) => { for (let y = -r; y < r; y++) { const w = Math.round(Math.sqrt(r * r - (y + .5) * (y + .5))); p(c, cx - w, cy + y, w * 2, 1); } };
  const box = (x, y, w, h, f, t, s) => { p(t, x + 1, y - 2, w, 2); p(s, x + w, y - 1, 2, h); p(f, x, y, w, h); };
  const line = (x0, y0, x1, y1, c) => { const n = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0), 1); for (let i = 0; i <= n; i++) p(c, Math.round(x0 + (x1 - x0) * i / n), Math.round(y0 + (y1 - y0) * i / n)); };
  return { R, p, num, disc, box, line };
}
function plate(p) {
  p(C.w, 6, 18, 20); p(C.w, 3, 19, 26); p(C.w, 2, 20, 28, 4); p(C.w, 3, 24, 26);
  p(C.w3, 2, 24); p(C.w3, 29, 24); p(C.w3, 3, 25, 26); p(C.w3, 5, 26, 22);
  p(C.w2, 5, 22, 22);
}
const S = {
  calc({ p, box }) { box(8, 4, 15, 18, C.g, C.gl, C.gd); p(C.k, 10, 6, 11, 4); p(C.gl, 17, 7, 3); for (let j = 0; j < 3; j++) for (let i = 0; i < 3; i++) p(i === 2 && j === 2 ? C.q : C.w, 10 + i * 4, 12 + j * 3, 3, 2); },
  percent({ p, box, num }, o) { box(4, 9, 23, 13, C.t, C.tl, C.td); p(C.w, 6, 11, 2, 2); p(C.gd, 6, 5, 1, 7); p(C.gd, 7, 4, 6); p(C.gd, 13, 5, 1, 3); const s = (o.n == null ? '' : o.n) + '%', w = s.length * 4 - 1; num(s, Math.round(4 + (23 - w) / 2), 14, C.w); },
  clock({ p, disc, line }, o) { p(C.gd, 9, 20, 3, 3); p(C.gd, 20, 20, 3, 3); disc(16, 13, 10, C.gd); disc(16, 12, 10, C.g); disc(16, 12, 8, C.w); for (const [x, y] of [[15, 5], [15, 18], [9, 11], [22, 11]]) p(C.g, x, y, x === 15 ? 2 : 1, x === 15 ? 1 : 2);
    const a = (o.h % 12 + o.m / 60) / 12 * 6.2832, b = o.m / 60 * 6.2832; line(16, 12, 16 + Math.sin(b) * 6, 12 - Math.cos(b) * 6, C.g); line(16, 12, 16 + Math.sin(a) * 4, 12 - Math.cos(a) * 4, C.k); p(C.r, 15, 11, 2, 2); },
  timer({ p }, o) { const f = Math.max(0, Math.min(1, o.f)); p(C.gl, 8, 1, 16); p(C.g, 8, 2, 16, 2); p(C.g, 8, 20, 16, 2); p(C.gd, 8, 22, 16, 1); p(C.gd, 9, 4, 1, 16); p(C.gd, 22, 4, 1, 16);
    const half = [10, 10, 10, 8, 6, 4, 2, 2]; half.forEach((w, i) => { p('#dbe7ea', 16 - w / 2, 4 + i, w); p('#dbe7ea', 16 - w / 2, 19 - i, w); });
    const up = Math.round(f * 7), dn = 7 - up; for (let i = 8 - up; i < 8; i++) p(C.y, 16 - half[i] / 2, 4 + i, half[i]); for (let i = 0; i < dn; i++) p(C.y, 16 - half[i] / 2, 19 - i, half[i]); if (f > 0 && f < 1) p(C.y, 15, 12, 1, 7); },
  date({ p, box, num }, o) { box(7, 4, 18, 18, C.w, C.w2, C.w3); p(C.r, 7, 4, 18, 5); p('#e3a58f', 8, 2, 18, 2); p(C.rd, 25, 3, 2, 6); p(C.k, 11, 2, 1, 3); p(C.k, 20, 2, 1, 3); p(C.w3, 7, 21, 18); const s = String(o.d); num(s, s.length > 1 ? 9 : 13, 10, C.k, 2); },
  weight({ p, disc, box, line }) { p(C.w, 6, 3, 20, 2); p(C.w3, 6, 5, 20); p(C.gd, 14, 6, 4, 2); box(8, 9, 16, 13, C.g, C.gl, C.gd); disc(16, 15, 5, C.w); line(16, 15, 19, 12, C.r); p(C.k, 15, 14, 2, 2); },
  length({ p, box }) { box(2, 12, 26, 9, C.y, '#ecd395', C.yd); for (let i = 0; i < 12; i++) p(C.k, 4 + i * 2, 12, 1, i % 4 ? 2 : 4); p(C.yd, 4, 18, 8); },
  temp({ p, disc }, o) { disc(17, 17, 5, C.w3); disc(16, 17, 5, C.w); p(C.w, 13, 1, 6, 13); p(C.w3, 19, 2, 1, 10); disc(16, 17, 3, C.r); const h = Math.round(2 + 9 * Math.max(0, Math.min(1, o.f))); p(C.r, 15, 14 - h, 2, h + 1); for (let i = 0; i < 4; i++) p(C.gd, 21, 3 + i * 3, 2); },
  data({ p, box }) { box(7, 5, 17, 17, C.g, C.gl, C.gd); p(C.w3, 11, 5, 9, 5); p(C.k, 16, 6, 2, 3); p(C.w, 9, 13, 13, 9); p(C.w3, 11, 15, 9); p(C.w3, 11, 18, 7); },
  cup({ p }) { p(C.w, 8, 3, 15, 19); p(C.w3, 23, 4, 1, 17); p(C.b, 9, 10, 13, 11); p('#c9dce3', 9, 10, 13, 1); for (let i = 0; i < 4; i++) p(C.gd, 9, 7 + i * 4, i % 2 ? 3 : 5); p(C.w, 24, 8, 3, 2); p(C.w, 26, 10, 2, 5); p(C.w, 24, 15, 3, 2); },
  pass({ p, box }) { p(C.w3, 10, 3, 12, 3); p(C.w3, 10, 4, 3, 7); p(C.w3, 19, 4, 3, 7); p(C.w2, 11, 2, 10, 1); box(7, 11, 17, 11, C.g, C.gl, C.gd); p(C.k, 14, 13, 4, 4); p(C.k, 15, 17, 2, 3); },
  dice({ p, box, num }, o) { const pip = (n, x, y) => { const q = { 1: [4], 2: [0, 8], 3: [0, 4, 8], 4: [0, 2, 6, 8], 5: [0, 2, 4, 6, 8], 6: [0, 2, 3, 5, 6, 8] }[n]; if (q) q.forEach(i => p(n === 1 ? C.r : C.k, x + (i % 3) * 4, y + (i / 3 | 0) * 4, 2, 2)); };
    if (o.v && o.v.length > 1) { const one = (n, x, y) => { box(x, y, 12, 12, C.w, C.w2, C.w3); p(C.w2, x, y + 11, 12); pip(n, x + 1, y + 1); }; one(o.v[0], 2, 7); one(o.v[1], 17, 10); }
    else if (o.v) { box(9, 9, 12, 12, C.w, C.w2, C.w3); p(C.w2, 9, 20, 12); pip(o.v[0], 10, 10); }
    else { box(7, 6, 16, 16, C.w, C.w2, C.w3); p(C.w2, 7, 21, 16); const t = String(o.n), k = t.length < 2 ? 2 : 1, w = (t.length * 4 - 1) * k; num(t, 7 + Math.round((16 - w) / 2), k > 1 ? 9 : 11, C.k, k); } },
  coin({ p, disc }, o) { disc(16, 13, 10, C.yd); disc(16, 12, 10, C.y); disc(16, 12, 8, '#ecd395'); if (o.up) { p(C.yd, 15, 7, 2, 10); p(C.yd, 11, 11, 10, 2); p(C.yd, 13, 9, 6, 6); p('#ecd395', 15, 11, 2, 2); } else { p(C.yd, 15, 7, 2, 10); p(C.yd, 13, 8, 2, 2); p(C.yd, 13, 16, 6, 1); } },
  color({ p }, o) { p(C.w3, 8, 7, 16, 14); p(C.w2, 8, 7, 12, 14); p(C.w3, 9, 21, 14, 1); p(C.gd, 7, 4, 18, 3); p(o.c, 9, 4, 14, 2); p(o.c, 10, 6, 4, 8); p(o.c, 16, 6, 3, 4); p(o.c, 11, 14, 2, 2); p(o.c, 21, 21, 7, 2); p(o.c, 22, 20, 4, 1); },
  note({ p, box }, o) { box(8, 4, 16, 18, C.w, C.w2, C.w3); p(C.g, 8, 4, 16, 3); p(C.w3, 8, 21, 16); for (let i = 0; i < 4; i++) { const on = i < o.total, dn = i < o.done; if (!on) continue; const y = 9 + i * 3; p(dn ? C.g : C.w3, 10, y, 2, 2); p(dn ? C.w3 : C.k, 14, y, 8 - i % 2 * 2, 1); } },
  text({ p, box, line }) { box(5, 5, 16, 17, C.w, C.w2, C.w3); p(C.w3, 5, 21, 16); for (let i = 0; i < 4; i++) p(C.gd, 7, 8 + i * 3, 12 - i % 2 * 4); for (let i = 0; i < 3; i++) line(27 - i, 6 + i * 0, 19 - i, 17, i === 1 ? C.y : C.yd); p(C.k, 17, 18, 1, 2); p(C.r, 25, 4, 3, 2); },
  app({ p, box }, o) { box(5, 5, 21, 17, C.w, C.w2, C.w3); p(o && o.c || C.g, 5, 5, 21, 4); p(C.w, 22, 6, 2, 2); p(C.w3, 5, 21, 21); p(C.gl, 7, 11, 5, 8); p(C.w3, 14, 11, 10); p(C.w3, 14, 14, 8); p(C.w3, 14, 17, 9); },
  id({ p, box }) { box(4, 7, 23, 15, C.w, C.w2, C.w3); p(C.g, 4, 7, 23, 3); p(C.w3, 4, 21, 23); [1, 2, 1, 1, 2, 1, 1, 1, 1].reduce((x, w) => (p(C.k, x, 12, w, 7), x + w + 1), 5); },
  receipt({ p, num }, o) { p(C.w, 8, 1, 15, 20); p(C.w3, 23, 2, 1, 19); for (let i = 0; i < 15; i += 2) p(C.w2, 8 + i, 21); p(C.gd, 11, 4, 9, 1); p(C.w3, 10, 7, 7); p(C.w3, 19, 7, 2); p(C.w3, 10, 9, 5); p(C.w3, 19, 9, 2); p(C.r, 10, 12, 11, 1); if (o.n != null) num(o.n + '%', o.n > 9 ? 10 : 12, 14, C.k); },
  pie({ p }, o) { const f = Math.max(0, Math.min(1, o.f)); for (let y = -10; y < 10; y++) for (let x = -10; x < 10; x++) { const dx = x + .5, dy = y + .5; if (dx * dx + dy * dy > 100) continue; let a = Math.atan2(dx, -dy) / 6.28319; if (a < 0) a++; p(a < f ? C.r : C.gl, 16 + x, 11 + y); } for (let x = -9; x < 9; x++) p(C.gd, 16 + x, 21 - (Math.abs(x + .5) > 6 ? 2 : Math.abs(x + .5) > 3 ? 1 : 0), 1, 2); },
  watch({ p, disc, line }) { p(C.gd, 14, 0, 4, 2); p(C.g, 15, 2, 2, 2); p(C.gd, 24, 4, 2, 2); disc(16, 13, 10, C.gd); disc(16, 12, 9, C.g); disc(16, 12, 7, C.w); line(16, 12, 19, 8, C.r); p(C.k, 15, 11, 2, 2); p(C.g, 15, 6, 2); p(C.g, 21, 11, 1, 2); p(C.g, 10, 11, 1, 2); },
  torii({ p }) { p(C.rd, 4, 4, 24, 2); p(C.r, 3, 2, 26, 2); p(C.k, 4, 1, 24); p(C.r, 6, 9, 20, 2); p(C.rd, 6, 11, 20); p(C.r, 9, 6, 3, 16); p(C.rd, 12, 6, 1, 16); p(C.r, 20, 6, 3, 16); p(C.rd, 23, 6, 1, 16); p(C.k, 15, 6, 2, 3); p(C.k, 8, 21, 5); p(C.k, 19, 21, 5); },
  tatami({ p }) { p(C.yd, 4, 9, 24, 13); const m = (x, y, w, h, c) => { p(C.gd, x, y, w, h); p(c, x + 1, y, w - 2, h); }; m(4, 7, 16, 6, '#c9cf9a'); m(4, 14, 16, 6, '#d5dab0'); p(C.gd, 21, 7, 7, 13); p('#c9cf9a', 21, 8, 7, 11); for (const y of [9, 11, 16, 18]) p('#b7bd86', 6, y, 12); for (const x of [23, 25]) p('#b7bd86', x, 9, 1, 9); },
  car({ p, disc }) { p(C.gl, 10, 6, 11, 1); p(C.g, 9, 7, 13, 6); p('#dbe7ea', 11, 8, 4, 4); p('#dbe7ea', 16, 8, 5, 4); p(C.g, 4, 12, 24, 7); p(C.gl, 5, 11, 4); p(C.gl, 22, 11, 5); p(C.gd, 4, 18, 24, 2); p(C.s, 26, 14, 2, 2); p(C.r, 4, 14, 1, 2); disc(10, 19, 3, C.k); disc(22, 19, 3, C.k); p(C.w3, 9, 18, 2, 2); p(C.w3, 21, 18, 2, 2); },
  cake({ p, box }) { p(C.y, 15, 1, 2, 2); p(C.r, 15, 3, 2); p(C.b, 15, 4, 2, 5); p(C.w, 7, 9, 18, 4); p(C.w2, 7, 8, 18); p(C.y, 7, 13, 18, 9); p(C.yd, 7, 17, 18, 1); p(C.yd, 25, 10, 1, 12); for (const [x, h] of [[8, 2], [12, 3], [16, 2], [20, 3]]) p(C.w, x, 13, 3, h); p(C.r, 9, 7, 2, 2); p(C.r, 21, 7, 2, 2); },
  base({ box, num }) { box(3, 10, 11, 12, C.g, C.gl, C.gd); num('0', 6, 11, C.w, 2); box(17, 7, 11, 15, C.q, C.ql, C.qd); num('1', 20, 10, C.w, 2); },
  ball({ p, disc, num }, o) { disc(16, 12, 10, C.gd); disc(16, 11, 10, C.g); p(C.gl, 10, 4, 4, 1); p(C.gl, 9, 5, 2, 2); disc(16, 12, 6, C.w); const t = String(o.n == null ? '?' : o.n), s = t.length > 2 ? '?' : t; num(s, 16 - Math.floor((s.length * 4 - 1) / 2), 10, C.k); },
  lot({ p, box }) { p(C.w, 13, 0, 5, 9); p(C.w3, 18, 1, 1, 8); p(C.r, 13, 0, 5, 2); p(C.gd, 15, 3, 1, 4); box(6, 9, 19, 13, C.g, C.gl, C.gd); p(C.k, 11, 8, 9, 1); p(C.w, 12, 12, 8, 7); p(C.r, 15, 13, 2, 3); p(C.r, 15, 17, 2, 1); },
  abacus({ p }) { p(C.yd, 3, 5, 26, 17); p('#f0ead9', 5, 7, 22, 12); p(C.yd, 5, 11, 22, 1); p('#8f7238', 3, 21, 26); for (let i = 0; i < 5; i++) { const x = 6 + i * 4; p(C.gd, x + 1, 7, 1, 12); p(C.r, x, i % 2 ? 9 : 7, 3, 2); for (let j = 0; j < 3; j++) p(C.k, x, 12 + j * 2 + (j >= (i * 2) % 4 ? 1 : 0), 3, 1); } },
  unix({ p, box }) { box(5, 3, 20, 15, C.w2, C.w, C.w3); p(C.k, 7, 5, 16, 11); p(C.gl, 9, 7); p(C.gl, 10, 8); p(C.gl, 9, 9); p(C.gl, 12, 10, 4); p(C.gd, 9, 13, 9); p(C.w3, 12, 18, 7, 2); p(C.w2, 9, 20, 13, 2); },
  palette({ p, disc }) { for (let y = 0; y < 13; y++) { const w = [12, 16, 20, 22, 24, 24, 24, 24, 24, 22, 20, 16, 10][y]; p(C.yd, 16 - w / 2, 8 + y, w, 2); } for (let y = 0; y < 13; y++) { const w = [12, 16, 20, 22, 24, 24, 24, 24, 24, 22, 20, 16, 10][y]; p('#ecd395', 16 - w / 2, 7 + y, w); } [[9, 9, C.r], [15, 8, C.y], [21, 10, BASE.g], [7, 14, C.b], [12, 16, '#8f7bb0']].forEach(([x, y, c]) => p(c, x, y, 3, 3)); p(C.w, 19, 15, 4, 3); },
  gear({ p, disc }) { p(C.gd, 14, 21, 4, 2); for (const [x, y, w, h] of [[14, 0, 4, 22], [5, 9, 22, 4]]) p(C.g, x, y, w, h); for (const [x, y] of [[7, 2], [21, 2], [7, 16], [21, 16]]) p(C.g, x, y, 4, 4); disc(16, 12, 8, C.gd); disc(16, 11, 8, C.g); disc(16, 11, 3, C.w); p(C.w3, 14, 8, 4); },
  help({ p, box, num }) { box(8, 3, 16, 19, C.t, C.tl, C.td); p(C.td, 8, 3, 2, 19); num('?', 14, 8, C.w, 2); p(C.w, 10, 21, 14); },
  books({ p, box }) { box(8, 3, 16, 19, C.g, C.gl, C.gd); p(C.gd, 8, 3, 2, 19); p(C.q, 17, 2, 4, 11); p(C.g, 18, 12, 2); p(C.w, 10, 21, 14); },
  moon({ disc, p }) { for (let y = -10; y < 10; y++) for (let x = -10; x < 10; x++) { const a = x + .5, b = y + .5; if (a * a + b * b < 100 && (a - 5) * (a - 5) + (b + 3) * (b + 3) > 64) p(a + b * .6 > 2 ? C.yd : C.y, 15 + x, 11 + y); } p(C.w, 22, 5, 2, 2); p(C.w, 26, 10); },
  sun({ disc, p }) { for (const [x, y, w, h] of [[15, 0, 2, 3], [15, 19, 2, 3], [5, 10, 3, 2], [24, 10, 3, 2], [8, 3, 2, 2], [22, 3, 2, 2], [8, 17, 2, 2], [22, 17, 2, 2]]) p(C.r, x, y, w, h); disc(16, 11, 7, C.yd); disc(16, 11, 6, C.y); p('#ecd395', 12, 7, 3, 2); },
  half({ p }) { for (let y = -10; y < 10; y++) for (let x = -10; x < 10; x++) { const a = x + .5, b = y + .5; if (a * a + b * b < 100) p(a < 0 ? C.y : C.k, 16 + x, 11 + y); } p(C.w, 20, 7, 2, 2); p(C.w, 22, 13); p('#ecd395', 9, 7, 3, 2); },
  talk({ p }) { p(C.g, 5, 3, 17, 11); p(C.gl, 6, 2, 15); p(C.gd, 5, 14, 17); p(C.g, 8, 15, 3, 2); p(C.w, 12, 5, 3); p(C.w, 11, 6, 2, 6); p(C.w, 14, 6, 2, 6); p(C.w, 13, 9, 1); p(C.q, 16, 11, 12, 8); p(C.qd, 16, 19, 12); p(C.q, 22, 20, 3, 2); p(C.w, 18, 13, 8); p(C.w, 18, 15, 6); p(C.w, 18, 17, 7); },
  door({ p, box }) { box(9, 2, 14, 20, C.k, C.gd, C.gd); p(C.g, 11, 4, 10, 18); p(C.gl, 13, 6, 6, 5); p(C.gl, 13, 13, 6, 6); p(C.s, 19, 12, 2, 2); },
  folder({ p }) { p(C.yd, 5, 5, 10, 3); p(C.yd, 5, 7, 23, 14); p(C.w, 7, 8, 18, 4); p('#ecd395', 4, 11, 24, 11); p(C.y, 4, 20, 24, 2); },
  file({ p }) { p(C.w, 8, 2, 12, 20); p(C.w, 20, 6, 4, 16); p(C.w3, 20, 2, 1, 4); p(C.w3, 20, 5, 4); p(C.w3, 24, 6, 1, 16); p(C.w3, 8, 21, 16); p(C.g, 11, 8, 7); for (const y of [11, 14, 17]) p(C.w3, 11, y, y === 17 ? 6 : 10); },
  power({ p, box, disc }) { box(6, 4, 19, 18, C.g, C.gl, C.gd); disc(15, 14, 6, C.w); disc(15, 14, 4, C.g); p(C.g, 13, 7, 4, 4); p(C.w, 14, 7, 2, 6); },
  link({ p }) { const r = (x, y, c, d) => { p(d, x + 1, y + 9, 12, 1); p(c, x + 1, y, 12, 2); p(c, x + 1, y + 7, 12, 2); p(c, x, y + 1, 2, 7); p(c, x + 12, y + 1, 2, 7); }; r(4, 5, C.g, C.gd); r(14, 11, C.q, C.qd); p(C.g, 16, 11, 2, 3); },
  // 虫めがね (予備の絵)。アイコンと同じく、まっすぐ立てて柄を右下へ
  lens({ p, disc }) { for (let i = 0; i < 5; i++) { p(C.gd, 19 + i, 16 + i, 5, 2); p(C.g, 19 + i, 15 + i, 5, 2); } disc(14, 11, 9, C.gd); disc(14, 10, 9, C.g); disc(14, 10, 6, '#dbe7ea'); p(C.w, 10, 6, 4, 2); p(C.w, 9, 8, 2, 3); },
  // 地球儀 (ウェブ検索)
  globe({ p, disc }) { p(C.gd, 12, 21, 9, 2); p(C.gd, 15, 19, 3, 2); for (let y = -11; y < 11; y++) for (let x = -11; x < 11; x++) { const a = x + .5, b = y + .5, d = a * a + b * b; if (d < 121 && d > 81 && a > b * .6 - 1) p(C.yd, 16 + x, 11 + y); }
    const land = ['....gg......', '..ggggg..g..', '.gggggg.ggg.', '.ggggg..gggg', '..ggg...gggg', '...gg....ggg', '....ggg..gg.', '....gggg..g.', '....ggg.....', '.....gg..g..', '.....g..gg..', '............'];
    for (let y = -8; y < 8; y++) for (let x = -8; x < 8; x++) { const a = x + .5, b = y + .5; if (a * a + b * b > 64) continue; const g = (land[Math.floor((y + 8) * .75)] || '')[Math.floor((x + 8) * .75)] === 'g', dk = a + b > 7; p(g ? dk ? C.gd : C.g : dk ? '#8db0be' : C.b, 15 + x, 11 + y); } p('#dbe7ea', 10, 5, 2, 2); },
};
window.sprite = (name, o, size) => { const c = canvas(); plate(c.p); if (name !== 'plate') (S[name] || S.lens)(c, o || {}); return '<svg class="spr" viewBox="0 0 32 28" width="' + size + '" height="' + size * 28 / 32 + '" shape-rendering="crispEdges" aria-hidden="true">' + c.R.join('') + '</svg>'; };
window.sprite.names = Object.keys(S);
})();

/* どの答えにどの絵を出すか。答えの「種類」だけで決めるので、答えの数だけ絵がいるわけではない。
   どれにも当てはまらないものは虫めがねになる。 */
(() => {
const num = s => { const m = String(s == null ? '' : s).replace(/,/g, '').match(/-?\d+(?:\.\d+)?/); return m ? +m[0] : NaN; };
const row = (r, k) => { const x = (r.rows || []).find(y => y[0].includes(k)); return x && x[1]; };
const whole = v => Number.isInteger(v) && v >= 0 && v < 1000 ? v : null;
const UNIT = { wt: 'weight', len: 'length', vol: 'cup', area: 'tatami', spd: 'car', data: 'data', time: 'watch', temp: 'temp' };
const PANEL = { settings: 'gear', help: 'help', bookmarks: 'books', picker: 'palette', todo: 'note', timer: 'timer' };
const THEME = { dark: 'moon', light: 'sun', auto: 'half' };
const LAUNCH = { app: 'app', setting: 'gear', folder: 'folder', file: 'file', system: 'power', url: 'link', web: 'globe' };
const hm = s => { const m = String(s).match(/(\d{1,2}):(\d{2})/); return m && { h: +m[1], m: +m[2] }; };
const TO = {
  math: () => ['calc'],
  list: () => ['abacus'],
  base: () => ['base'],
  percent(r, q) {
    const p = num((r.label.match(/(\d[\d,.]*)\s*%/) || [])[1]);
    if (/税|tax/i.test(r.label)) return ['receipt', { n: whole(p) }];
    if (/引き|増し|off$|^\+/.test(r.label)) return ['percent', { n: whole(p) }];
    const v = /%/.test(r.big) ? num(r.big) : num((q.match(/(\d[\d,.]*)\s*%/) || [])[1]);   // 割合・増減率・「5000の10%」
    return ['pie', { f: isNaN(v) ? .25 : Math.min(1, Math.abs(v) / 100) }];
  },
  time(r) { const t = r.id === 'time:until' ? hm(row(r, '時刻') || row(r, 'At') || r.label) : hm(r.big); return t ? ['clock', t] : ['watch']; },
  clock(r) { const t = hm(r.big); return t ? ['clock', t] : ['watch']; },
  date(r) {
    const all = [r.big].concat((r.rows || []).flat()).join(' '), g = all.match(/→ \d{4}\/\d+\/(\d+)/) || all.match(/\d{4}\/\d+\/(\d+)/) || all.match(/→ [^→]*?[A-Z][a-z]{2} (\d{1,2}),/) || all.match(/[A-Z][a-z]{2} (\d{1,2})(?:,|$)/);
    return ['date', { d: g ? +g[1] : '?' }];
  },
  era: () => ['torii'],
  age: () => ['cake'],
  unix: () => ['unix'],
  unit(r) { const c = String(r.id).split(':')[1]; if (c !== 'temp') return UNIT[c] ? [UNIT[c]] : null;
    const all = [r.label, r.big].concat((r.rows || []).flat()).join(' '), m = all.match(/(-?[\d,.]+)\s*°C/), f = all.match(/(-?[\d,.]+)\s*°F/), c1 = m ? num(m[1]) : f ? (num(f[1]) - 32) / 1.8 : 20; return ['temp', { f: (c1 + 10) / 50 }]; },
  color: r => ['color', { c: r.swatch }],
  picker: () => ['palette'],
  pass: () => ['pass'],
  uuid: () => ['id'],
  dice(r) { const faces = num((r.label.match(/d(\d+)/i) || [])[1]), v = String(row(r, '出目') || row(r, 'Rolls') || r.big).split('+').map(num); return ['dice', faces <= 6 && v.length <= 2 ? { v } : { n: num(r.big) }]; },
  coin: r => ['coin', { up: /表|Heads/.test(r.big) }],
  random(r) { return ['ball', { n: /^\d{1,2}$/.test(r.big) ? r.big : null }]; },
  pick: () => ['lot'],
  text: () => ['text'],
  todo(r, q, st) { const a = r.action, t = st.todos || []; return ['note', r.panel ? { total: t.length, done: t.filter(x => x.done).length } : { total: 1, done: a && a.type === 'todoCheck' ? 1 : 0 }]; },
  timer(r, q, st) { const x = r.panel && [...(st.timers || [])].sort((a, b) => a.endAt - b.endAt)[0]; return ['timer', { f: r.panel ? x ? (x.endAt - Date.now()) / (x.durationMs || x.ms) : 0 : r.action && r.action.type === 'timerRemove' ? 0 : 1 }]; },
  panel: r => PANEL[r.panel] ? [PANEL[r.panel]] : null,
  action(r) { const a = r.action || {}; return a.type === 'theme' ? THEME[a.value] && [THEME[a.value]] : a.type === 'lang' ? ['talk'] : a.type === 'accent' ? ['color', { c: r.swatch || '#95af9d' }] : a.type === 'quit' ? ['door'] : null; },
};
for (const k in LAUNCH) TO[k] = () => [LAUNCH[k]];
const FALLBACK = ['lens'];
function tool(r, q, st) { const f = Object.prototype.hasOwnProperty.call(TO, r.kind) && TO[r.kind]; let t = null; try { t = f && f(r, String(q || ''), st || {}); } catch (e) {} return t && t[0] && window.sprite.names.includes(t[0]) ? t : FALLBACK; }
tool.kinds = Object.keys(TO); tool.launch = Object.keys(LAUNCH); tool.units = Object.keys(UNIT);
window.tool = tool;
})();
