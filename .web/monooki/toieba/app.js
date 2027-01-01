/* ===================== トイエバ UI =====================
 * 解釈は engine.js (Toieba.interpret) に任せ、ここは表示と保存だけを受け持つ。
 * アプリ版 (Windows・Mac・Linux) はこのページを開いているだけなので、ここを直せばアプリにも反映される。
 * (アプリとのやりとりは末尾の「アプリ版との橋渡し」) */
(function () {
'use strict';

const T = window.Toieba;
const $ = s => document.querySelector(s);
const root = document.documentElement;
const host = window.chrome && window.chrome.webview ? window.chrome.webview : null;
const isApp = root.classList.contains('app');
// ブラウザに古いページが残っていて部品が足りないときは、1回だけ読み直す
try { if (!$('#cpShades') && !sessionStorage.getItem('toieba:reload')) { sessionStorage.setItem('toieba:reload', '1'); location.reload(); } } catch (e) {}

// ---- 保存 (ブラウザの localStorage)
const store = {
  get(k, d) { try { const v = localStorage.getItem('toieba:' + k); return v === null ? d : JSON.parse(v); } catch (e) { return d; } },
  set(k, v) { try { localStorage.setItem('toieba:' + k, JSON.stringify(v)); } catch (e) {} },
};
const arr = (k) => { const v = store.get(k, []); return Array.isArray(v) ? v : []; };

// ===================== 文言 =====================
const STR = {
  ja: {
    title: 'トイエバ — 打てば返る万能ボックス', mark: 'トイエバ', placeholder: '例: 3980 + 10%', qLabel: '計算・変換・メモなどを入力',
    tBookmark: 'この結果をブックマーク', tHelp: '使い方の例を見る', tSettings: '設定', tShowBookmarks: 'ブックマークを見る',
    tRegen: 'もう一度生成', tClear: '入力を消す', tCopy: 'クリックでコピー', tHue: '色相', tAlpha: '不透明度', tCode: 'カラーコード', tPicker: 'カラーピッカーを開く・閉じる',
    tTone: '鮮やかさと明るさ', tDrop: '画面から色をとる', tFmt: '書き方を切り替える', tCopyCode: 'コピー', tShades: '明るさちがい',
    about: 'トイエバについて', passLen: '長さ', passAmbig: '紛らわしい文字も使う',
    todoClear: n => '完了した ' + n + ' 件を消す', undo: '元に戻す', timers: 'タイマー', lsNone: 'まだありません', lsCount: n => n + ' 件', todoLeft: n => 'あと ' + n + ' 件', todoAll: '全部終わりました',
    todoNew: 'ToDoを追加', timerNew: 'タイマーを追加', timerEx: '例: 5m 集中タイム', addHere: '上の入力欄に続けて入力', timerHow: '「5m 集中タイム」のように、長さから入力', kAddIt: '追加', kStart: '開始', endsAt: s => s + ' に終了',
    setTheme: 'テーマ', setLang: '言語', setAccent: 'テーマカラー', auto: '自動', light: 'ライト', dark: 'ダーク', customColor: '好きな色を選ぶ',
    bookmarks: 'ブックマーク', clearAll: '全部消去', bmEmpty: '答えの右上のしおり (Ctrl+S) を押すと、ここに残せます',
    copied: 'コピーしました ✓', splitHead: n => n + ' 通りに読めました。Tab で選んで Enter でコピー', splitHeadTouch: n => n + ' 通りに読めました。タップでコピー', copyFailed: 'コピーできませんでした。もう一度試してください', allCleared: 'ブックマークを全部消しました',
    hint: s => 'Enter で' + s, secSettings: '設定', secHelp: '使い方',
    kCopy: 'コピー', kRegen: '再生成', kAgain: 'もう一度', kConfirm: '確定', kAlt: '別の解釈に切り替え', kClear: '消す', kAdd: '項目を追加',
    todoAdded: 'ToDo追加 ✓', todoDone: 'ToDo完了 ✓', todoRemoved: 'ToDo削除 ✓', 
    timerAdded: 'タイマー開始 ✓', timerRemoved: 'タイマー削除 ✓', timerRestarted: 'タイマーリスタート ✓', timerDone: '終了', timerUp: '時間です',
    notFound: s => '「' + s + '」は見つかりませんでした', applied: '切り替えました ✓', accentSet: 'テーマカラーを変更 ✓',
    aCheck: '完了切り替え', aDelete: '削除', aRestart: 'リスタート',
    hintNote: 'たとえばこんな入力ができる (クリックで試す):',
    noteApp: k => k + ' で呼び出し・Esc で閉じる。終了は' + (isMac() ? 'メニューバーの' : 'トレイ') + 'アイコンから',
    appSettings: 'アプリの設定 (呼び出しキー・起動時に開始)', getApp: k => 'アプリ版 — どの画面からでも ' + k + ' で呼び出せます',
    copy: 'コピー', copiedShort: 'コピー済み ✓', save: '保存', saved: '保存済み', regenShort: '作り直す', tUnsave: 'ブックマークから外す',
    bmSaved: 'ブックマークに保存 ✓', bmRemoved: 'ブックマークから外しました', clearConfirm: 'もう一度押すと全部消えます',
    quickHead: '試してみる', quickMore: 'ほかの例 ›',
    secLook: '見た目', secBehavior: '動作', secData: 'データ',
    setSize: '文字の大きさ', sizeS: '小', sizeM: '中', sizeL: '大',
    setRound: '角の形', roundR: 'まるい', roundS: 'ひかえめ', roundQ: '四角',
    setFace: 'フォント', faceStd: 'いつもの', faceRound: '丸ゴシック', faceSerif: '明朝', faceDot: 'ドット', faceSys: 'システム',
    setFont: '数字の書体', fontMono: '等幅', fontSans: 'ふつう', setWeb: 'ウェブ検索',
    setMotion: 'アニメーション', setQuick: '空欄のとき入力例を出す', setRows: 'くわしい内訳を出す', setAlts: '別の解釈を並べて出す', setSound: 'タイマー終了の音',
    setClose: 'Enter でコピーしたら閉じる', setHistory: '入力履歴を残す (↑↓ で呼び出し)',
    setBackup: 'ブックマーク・ToDo・設定', exportBtn: '書き出す', importBtn: '読み込む', importGo: '読み込む',
    importPh: '書き出したデータをここに貼り付け', exported: 'データをコピーしました。メモ帳などに貼って保存できます',
    imported: n => '読み込みました (' + n + ' 件)', importBad: '読み込めませんでした。書き出したデータをそのまま貼ってください',
    lnHead: 'アプリ・設定・ファイル', lnMore: 'ほかに', kNext: 'ほかの候補', lnFiles: 'ファイル', lnKind: { app: 'アプリ', setting: '設定', folder: 'フォルダ', file: 'ファイル', system: '操作', url: 'リンク', web: 'ウェブ', answer: '答え' },
    lnOpenUrl: 'ブラウザで開く', lnWeb: (q, on) => on + 'で「' + q + '」を検索', lnFailed: n => n + ' を開けませんでした', lnNone: '見つかりませんでした',
    kOpen: '開く', kReveal: 'フォルダで表示', kPick: '選ぶ', kHide: '出さない', lnHidden: n => n + ' を候補に出さないようにしました (アプリの設定で戻せます)', kCopyText: 'テキストをコピー', kCopyAll: 'すべての桁をコピー', kNewline: '改行',
    lnAnswer: f => 'いつもの答え · Enter で' + (f ? 'テキストをコピー' : 'コピー'),
    lnKeys: [['↑ ↓', '候補を選ぶ (入力中)'], ['Ctrl+Enter', '候補のフォルダを開く'], ['f + 空白', 'ファイルだけ探す']],
    lnPathKeys: [['path=フォルダ 言葉', 'そのフォルダの中だけ探す'], ['→', 'フォルダの中へ進む (path= のとき)']], kInto: '中へ',
    lnPath: {
      home: 'path= のあとにフォルダの場所を続けてください。例: path=C:\\Users 請求書', homeUnix: 'path= のあとにフォルダの場所を続けてください。例: path=~/Documents 請求書', typing: '\\\\サーバー\\共有\\ まで打つと、中を探せます', list: '続けて空白と言葉を打つと、この中を下の階層まで探します',
      busy: '探しています…', more: '数が多いので、途中まで探した結果です。フォルダをしぼると全部探せます', missing: 'そのフォルダは見つかりませんでした',
      offline: 'その場所につながりませんでした', denied: 'このフォルダは、開く権限がないので中を見られません',
    },
    keysHead: 'キー操作', keys: [['Enter', 'コピー / 確定 / もう一度 (くじのとき)'], ['Shift+Enter', '作り直す / 改行 (文字数のとき)'], ['Tab', '別の解釈'], ['↑ ↓', '内訳を選ぶ / 入力履歴 (空欄のとき)'], ['Ctrl+S', 'ブックマークに保存'], ['Ctrl+B', 'ブックマーク一覧'], ['Esc', '消す / 閉じる']],
  },
  en: {
    title: 'Toieba — type it, get it', mark: 'TOIEBA', placeholder: 'e.g. 3980 + 10%', qLabel: 'Type a calculation, conversion, note…',
    tBookmark: 'Bookmark this result', tHelp: 'Show examples', tSettings: 'Settings', tShowBookmarks: 'Show bookmarks',
    tRegen: 'Generate again', tClear: 'Clear the input', tCopy: 'Click to copy', tHue: 'Hue', tAlpha: 'Opacity', tCode: 'Color code', tPicker: 'Open or close the color picker',
    tTone: 'Saturation and brightness', tDrop: 'Pick a color from the screen', tFmt: 'Switch the format', tCopyCode: 'Copy', tShades: 'Shades',
    about: 'About Toieba', passLen: 'Length', passAmbig: 'Include look-alikes',
    todoClear: n => 'Remove ' + n + ' done', undo: 'Undo', timers: 'Timers', lsNone: 'Nothing yet', lsCount: n => n + (n === 1 ? ' item' : ' items'), todoLeft: n => n + ' left', todoAll: 'All done',
    todoNew: 'Add a to-do', timerNew: 'Add a timer', timerEx: 'e.g. 5m focus', addHere: 'Keep typing in the box above', timerHow: 'Start with a length, like "5m focus"', kAddIt: 'add', kStart: 'start', endsAt: s => 'ends at ' + s,
    setTheme: 'Theme', setLang: 'Language', setAccent: 'Accent color', auto: 'Auto', light: 'Light', dark: 'Dark', customColor: 'Pick any color',
    bookmarks: 'Bookmarks', clearAll: 'Clear all', bmEmpty: 'Press the ribbon next to an answer (Ctrl+S) to keep it here',
    copied: 'Copied ✓', splitHead: n => n + ' ways to read this. Tab to choose, Enter to copy', splitHeadTouch: n => n + ' ways to read this. Tap to copy', copyFailed: 'Could not copy. Please try again', allCleared: 'All bookmarks removed',
    hint: s => 'Enter to ' + s, secSettings: 'Settings', secHelp: 'Examples',
    kCopy: 'copy', kRegen: 'regenerate', kAgain: 'go again', kConfirm: 'confirm', kAlt: 'switch reading', kClear: 'clear', kAdd: 'add an item',
    todoAdded: 'To-do added ✓', todoDone: 'To-do done ✓', todoRemoved: 'To-do removed ✓', 
    timerAdded: 'Timer started ✓', timerRemoved: 'Timer removed ✓', timerRestarted: 'Timer restarted ✓', timerDone: 'Done', timerUp: "Time's up",
    notFound: s => 'Could not find "' + s + '"', applied: 'Switched ✓', accentSet: 'Accent color changed ✓',
    aCheck: 'Toggle done', aDelete: 'Delete', aRestart: 'Restart',
    hintNote: 'Things you can type (click to try):',
    noteApp: k => k + ' to summon · Esc to close. Quit from the ' + (isMac() ? 'menu bar' : 'tray') + ' icon',
    appSettings: 'App settings (hotkey, start at login)', getApp: k => 'Get the app — summon it anywhere with ' + k,
    copy: 'Copy', copiedShort: 'Copied ✓', save: 'Save', saved: 'Saved', regenShort: 'Again', tUnsave: 'Remove bookmark',
    bmSaved: 'Bookmarked ✓', bmRemoved: 'Bookmark removed', clearConfirm: 'Press again to delete all',
    quickHead: 'TRY', quickMore: 'More ›',
    secLook: 'APPEARANCE', secBehavior: 'BEHAVIOR', secData: 'DATA',
    setSize: 'Text size', sizeS: 'S', sizeM: 'M', sizeL: 'L',
    setRound: 'Corners', roundR: 'Round', roundS: 'Soft', roundQ: 'Square',
    setFace: 'Font', faceStd: 'Default', faceRound: 'Rounded', faceSerif: 'Serif', faceDot: 'Pixel', faceSys: 'System',
    setFont: 'Number font', fontMono: 'Mono', fontSans: 'Regular', setWeb: 'Web search',
    setMotion: 'Animations', setQuick: 'Show examples when empty', setRows: 'Show details', setAlts: 'Show other readings side by side', setSound: 'Timer sound',
    setClose: 'Close after Enter copies', setHistory: 'Keep input history (↑↓)',
    setBackup: 'Bookmarks, to-dos, settings', exportBtn: 'Export', importBtn: 'Import', importGo: 'Import',
    importPh: 'Paste exported data here', exported: 'Data copied. Paste it into a text file to keep it',
    imported: n => 'Imported (' + n + ' items)', importBad: 'Could not import. Paste the exported data as is',
    lnHead: 'APPS, SETTINGS & FILES', lnMore: 'Also', kNext: 'next', lnFiles: 'FILES', lnKind: { app: 'App', setting: 'Setting', folder: 'Folder', file: 'File', system: 'Action', url: 'Link', web: 'Web', answer: 'Answer' },
    lnOpenUrl: 'Open in browser', lnWeb: (q, on) => 'Search ' + on + ' for "' + q + '"', lnFailed: n => 'Could not open ' + n, lnNone: 'Nothing found',
    kOpen: 'open', kReveal: 'show in folder', kPick: 'choose', kHide: 'hide', lnHidden: n => n + ' won\'t be shown again (undo in the app settings)', kCopyText: 'copy as plain text', kCopyAll: 'copy all digits', kNewline: 'new line',
    lnAnswer: f => 'Usual answer · Enter to copy' + (f ? ' the plain text' : ''),
    lnKeys: [['↑ ↓', 'choose a match (while typing)'], ['Ctrl+Enter', 'show it in its folder'], ['f + space', 'search files only']],
    lnPathKeys: [['path=folder words', 'search inside that folder'], ['→', 'go into a folder (with path=)']], kInto: 'go in',
    lnPath: {
      home: 'Type a folder after path=, e.g. path=C:\\Users report', homeUnix: 'Type a folder after path=, e.g. path=~/Documents report', typing: 'Type up to \\\\server\\share\\ to look inside', list: 'Add a space and some words to search in here, subfolders included',
      busy: 'Searching…', more: 'Too many files to check them all, so these are partial results. Try a smaller folder', missing: 'That folder was not found',
      offline: 'Could not connect to that location', denied: "You don't have permission to look inside this folder",
    },
    keysHead: 'KEYS', keys: [['Enter', 'copy / confirm / go again (dice, coins)'], ['Shift+Enter', 'regenerate / new line (text)'], ['Tab', 'other reading'], ['↑ ↓', 'choose a detail / history (when empty)'], ['Ctrl+S', 'bookmark'], ['Ctrl+B', 'bookmarks'], ['Esc', 'clear / close']],
  },
};
// 使い方の例
const HINTS = {
  ja: [
    ['計算', ['(120+80)*1.1', '3万5千 × 12', '3980の10%引き', '税込 2980', '税込 8% 1000', '1500は6000の何%', '合計 100 200 300', '2の100乗', '10を3で割った余り', 'sin 30']],
    ['単位', ['5kmは何マイル', '30℃', '20坪', '大さじ2', '500MBをGBに']],
    ['日付・時間', ['12/25まで', '90日後', '7/5 〜 12/25', '来週の金曜', '令和8年', '9:00から17:30', '17:30まで', '8時間 + 45分', '45分後', 'ニューヨークの時間']],
    ['色', ['#1e90ff', 'rgba(30,144,255,0.5)', '#1e90ff 50%', 'カラーピッカー']],
    ['生成', ['pass 20', 'パスワード 16文字 記号なし', 'pin 6', 'uuid', '2d6', 'コイン', 'どれ ラーメン カレー 寿司']],
    ['メモ・タイマー', ['todo 牛乳を買う', 'todo', '5分タイマー', 'タイマー']],
    ['設定', ['ダークモード', 'english', 'テーマ #d97757', '設定']],
  ],
  en: [
    ['Math', ['(120+80)*1.1', '3980 - 10%', '15% of 240', '50 is what % of 200', '5 squared', '2^100', 'sum 100 200 300', 'sin 30']],
    ['Units', ['5 km to miles', '86 f', '10 pounds to kg', '500 MB to GB', '90 min']],
    ['Dates & time', ['days until dec 25', 'in 90 days', 'from 7/5 to 12/25', 'next friday', '9am to 5:30pm', 'until 5:30pm', '8h + 45m', 'in 45 minutes', 'time in tokyo']],
    ['Color', ['#1e90ff', 'rgba(30,144,255,0.5)', '#1e90ff 50%', 'color picker']],
    ['Generate', ['pass 20', 'pass 16 no symbols', 'pin 6', 'uuid', '2d6', 'coin', 'pick pizza sushi ramen']],
    ['Notes & timers', ['todo buy milk', 'todo', '5 min timer', 'timer']],
    ['Settings', ['dark mode', '日本語', 'theme #d97757', 'settings']],
  ],
};

// アプリ版 (アプリ・ファイル検索ができる版) だけに出す例
const LAUNCH_HINTS = {
  ja: ['アプリ・ファイル', ['メモ帳', 'wifi', 'ダウンロード', 'f レポート', 'C:\\Users\\', 'ロック']],
  en: ['Apps & files', ['notepad', 'wifi', 'downloads', 'f report', 'C:\\Users\\', 'lock']],
};
function hintGroups() {
  const g = HINTS[lang].slice();
  if (ln.on) g.splice(g.length - 1, 0, [LAUNCH_HINTS[lang][0], LAUNCH_HINTS[lang][1].concat(ln.paths ? ['path=C:\\Users .pdf'] : [])]);   // 「設定」の前に入れる
  return g;
}

// ===================== 設定 =====================
const DEFAULT_ACCENT = '#95af9d';
const ACCENTS = [DEFAULT_ACCENT, '#d97757', '#5b8fd9', '#c9a243', '#9a6fb0', '#d9708f', '#4fa3a5', '#7d7f86'];
// 「ウェブで検索」の行き先 (表示名と、言葉の直前までのアドレス)。増やすときはここに足すだけ
const ENGINES = {
  google: ['Google', 'https://www.google.com/search?q='],
  bing: ['Bing', 'https://www.bing.com/search?q='],
  yahoo: ['Yahoo! JAPAN', 'https://search.yahoo.co.jp/search?p='],
  duckduckgo: ['DuckDuckGo', 'https://duckduckgo.com/?q='],
  brave: ['Brave', 'https://search.brave.com/search?q='],
};
const DEFAULTS = {
  theme: 'auto', lang: 'auto', accent: DEFAULT_ACCENT, size: 'm', round: 'round', face: 'std', font: 'mono', web: 'google',
  motion: 'auto',   // auto はオン。ただし端末が「視差効果を減らす」ならオフ。スイッチを押すと、端末の設定に関係なく on / off で残る
  quick: !isApp,   // アプリは小さな窓のままにしたいので既定はオフ
  rows: true, alts: true, sound: true, closeOnCopy: true, history: true,
};
const CHOICES = { theme: ['auto', 'light', 'dark'], lang: ['auto', 'ja', 'en'], size: ['s', 'm', 'l'], round: ['round', 'soft', 'square'], face: ['std', 'round', 'serif', 'dot', 'sys'], font: ['mono', 'sans'], motion: ['auto', 'on', 'off'], web: Object.keys(ENGINES) };
// 保存されていた値や読み込んだ値のうち、正しいものだけを使う
function cleanSettings(s) {
  const out = Object.assign({}, DEFAULTS);
  for (const k of Object.keys(DEFAULTS)) {
    const v = s && s[k];
    const ok = CHOICES[k] ? CHOICES[k].includes(v)
      : typeof DEFAULTS[k] === 'boolean' ? typeof v === 'boolean'
      : /^#[0-9a-f]{6}$/i.test(v || '');
    if (ok) out[k] = v;
  }
  return out;
}
const settings = cleanSettings(store.get('settings', {}));
const darkMq = matchMedia('(prefers-color-scheme: dark)'), calmMq = matchMedia('(prefers-reduced-motion: reduce)');
const motionOn = () => settings.motion === 'on' || (settings.motion !== 'off' && !calmMq.matches);
let lang = 'ja';
let hostInfo = { hotkey: 'Alt+Space' };
// Mac では Ctrl のかわりに ⌘ を使う。キーの書き方も Mac の形にする (スマホや iPad は、キーを出さないのでそのまま)
const isMac = () => (isApp ? hostInfo.os === 'mac' : /Mac/.test(navigator.platform) && navigator.maxTouchPoints < 2);
const keyName = k => (isMac() ? k.replace(/Ctrl\+Del(ete)?/g, '⌃⌫').replace(/Ctrl\+/g, '⌘').replace(/Shift\+/g, '⇧') : k);
const cmdKey = e => e.ctrlKey || (isMac() && e.metaKey);
const t = k => { const v = STR[lang][k] !== undefined ? STR[lang][k] : STR.ja[k]; return typeof v === 'string' ? keyName(v) : v; };

function resolveLang() {
  if (settings.lang === 'ja' || settings.lang === 'en') return settings.lang;
  return (navigator.language || 'ja').toLowerCase().startsWith('ja') ? 'ja' : 'en';
}
function luminance(hex) {
  const c = T.parseColor(hex) || { r: 0, g: 0, b: 0 };
  const f = v => { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); };
  return 0.2126 * f(c.r) + 0.7152 * f(c.g) + 0.0722 * f(c.b);
}
function applySettings() {
  root.dataset.theme = settings.theme === 'dark' || (settings.theme !== 'light' && darkMq.matches) ? 'dark' : 'light';
  root.style.setProperty('--accent', settings.accent);
  if (window.artTheme) window.artTheme(settings.accent);   // ドット絵の色も合わせる (art.js)。色は CSS の変数なので、出ている絵もすぐ変わる
  root.style.setProperty('--on-accent', luminance(settings.accent) > 0.3 ? '#2E2C28' : '#fff');   // 白文字だと 3:1 を切る明るさなら濃い文字
  const tc = document.querySelector('meta[name="theme-color"]');
  if (tc) tc.content = getComputedStyle(root).getPropertyValue('--bg').trim();
  root.dataset.size = settings.size;
  root.dataset.round = settings.round;
  root.dataset.font = settings.font;
  root.dataset.face = settings.face;
  if (window.loadFace) window.loadFace(settings.face);
  root.classList.toggle('no-rows', !settings.rows);
  root.classList.toggle('motion', motionOn());
  lang = resolveLang();
  root.lang = lang;
  fitQ();   // フォントや文字の大きさで、入力欄の高さが変わる
  applyI18n();
  syncSettingsUI();
  updateQuick();
  postTheme();
}
function saveSettings() { store.set('settings', settings); applySettings(); }
function applyI18n() {
  document.title = t('title');
  for (const el of document.querySelectorAll('[data-i18n]')) el.textContent = t(el.dataset.i18n);
  for (const el of document.querySelectorAll('[data-i18n-ph]')) el.placeholder = t(el.dataset.i18nPh);
  for (const el of document.querySelectorAll('[data-i18n-title]')) { el.title = t(el.dataset.i18nTitle); el.setAttribute('aria-label', el.title); }
  for (const el of document.querySelectorAll('[data-i18n-label]')) el.setAttribute('aria-label', t(el.dataset.i18nLabel));
  // 行き先を選ぶのは、アプリで「ウェブで検索」が出るときだけ
  root.classList.toggle('ln-web', ln.on && !(hostInfo.launch && hostInfo.launch.web === false));
  renderSetNote();
  buildHints();
  buildQuick();
  renderBookmarks();
  updateBookmarkBtn();
}
// 設定のいちばん下のひとこと。アプリの中ならアプリの設定へ、パソコンのブラウザならアプリ版へ案内する
function renderSetNote() {
  const note = $('#setNote');
  note.textContent = '';
  if (isApp) {
    note.append(t('noteApp')(hostInfo.hotkey));
    if (!hostInfo.version) return;   // 古いアプリは「アプリの設定」を開けない
    const b = document.createElement('button');
    b.type = 'button'; b.className = 'set-link'; b.textContent = t('appSettings') + ' ›';
    b.addEventListener('click', () => post({ type: 'appSettings' }));
    note.append(document.createElement('br'), b);
  } else if (isMac() || (/Windows|Linux/.test(navigator.userAgent) && !/Android|Mobile|CrOS/.test(navigator.userAgent))) {
    const a = document.createElement('a');
    a.className = 'set-link'; a.href = '/monooki/toieba-app/'; a.textContent = t('getApp')(isMac() ? '⌥ Space' : 'Alt+Space') + ' ›';
    note.append(a);
  }
}
darkMq.addEventListener('change', () => { if (settings.theme === 'auto') applySettings(); });
calmMq.addEventListener('change', () => { if (settings.motion === 'auto') applySettings(); });

// ===================== 要素 =====================
const wrap = $('#wrap'), qEl = $('#q'), resEl = $('#result'), labelEl = $('#rlabel'), bigEl = $('#rbig'), rowsEl = $('#rrows'),
      topEl = $('#rtop'), artEl = $('#rart'), colsEl = $('#rcols'), regenBtn = $('#regen'),
      settingsEl = $('#settings'), hintsEl = $('#hints'), histWrap = $('#histwrap'), histEl = $('#hist'), quickEl = $('#quick'),
      bmOpen = $('#bmOpen'), bmCount = $('#bmCount'), bookmarkBtn = $('#bookmark'),
      infoBtn = $('#info'), gearBtn = $('#gear'),
      cpanel = $('#cpanel'), ppanel = $('#ppanel'), tpanel = $('#tpanel'), tmpanel = $('#tmpanel'),
      tpAdd = $('#tpAdd'), tpList = $('#tpList'), tpClear = $('#tpClear'),
      tmAdd = $('#tmAdd'), tmList = $('#tmList'), toastEl = $('#toast'), clearBtn = $('#qClear'), launchEl = $('#launch');
if (isApp) $('#inputbox').appendChild($('#tools'));   // アプリではボタンを入力欄の右に入れる

let results = [], sel = 0, current = null;
let rowSel = -1;   // ↑↓ で選んでいる内訳の行 (-1 は答えそのもの)
const BM_MAX = 200;   // 超えると古いものから消える
let bookmarks = arr('bookmarks').slice(0, BM_MAX), todos = arr('todos'), timers = arr('timers'), history = arr('history');
const prefs = store.get('prefs', {});   // 解釈が割れたとき、前に選んだほうを覚えておく
let histIdx = -1;

// 利用者が打った文字は必ずこれを通してから HTML に入れる (属性値にも使うので引用符も変換する)
const ESC = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };
function esc(s) { return String(s).replace(/[&<>"']/g, c => ESC[c]); }
function swatchHtml(css) {
  return '<span class="swatch" title="' + esc(t('tPicker')) + '"><i style="background:' + esc(css) + '"></i></span>';
}
const caret = '<svg class="caret" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M6 9l6 6 6-6"/></svg>';

// ===================== 答えの左の絵 (art.js) =====================
// 古いキャッシュなどで art.js が読めなくても、絵が出ないだけで答えは出る
const artOn = !!(window.sprite && window.tool);
const artHtml = (r, size) => { if (!artOn) return ''; const a = window.tool(r, qEl.value, { todos, timers }); return window.sprite(a[0], a[1], size); };
let artNow = '';
function drawArt(r) {   // 同じ絵なら描き直さない (動いている途中で切れないように)
  const h = r ? artHtml(r, 128) : '';
  if (h !== artNow) artEl.innerHTML = artNow = h;
}
for (const el of document.querySelectorAll('[data-art]')) if (artOn) el.innerHTML = window.sprite(el.dataset.art, {}, 64);
// 答えの長さに合わせて字を小さくする (全角は 2 と数える)
function sizeBig(s) {
  const w = [...s].reduce((n, c) => n + (c > '\u0fff' ? 2 : 1), 0);
  bigEl.classList.toggle('mid', w > 17 && w <= 34);
  bigEl.classList.toggle('long', w > 34);
}
const enterHint = s => '<span class="hint">' + esc(t('hint')(s)) + '</span>';

// ===================== 動き =====================
// 決まりは3つ: 高さはなめらかに変える / 種類が変わったら絵だけ軽く跳ねる / 一覧は行が元の場所から動く。
// 答えの字は動かさない (打っている間に読めるのがいちばん大事なので)。アニメーションがオフなら、どれも何もしない
const EASE = 'cubic-bezier(.2, .8, .2, 1)';
function move(el, frames, ms, delay) {
  if (!el || !el.animate || !motionOn() || document.hidden) return null;
  return el.animate(frames, { duration: ms, easing: EASE, delay: delay || 0, fill: 'backwards' });
}
const hop = el => move(el, [{ transform: 'translateY(7px)' }, { transform: 'translateY(-3px)', offset: .55 }, { transform: 'none' }], 260);
const popIn = el => move(el, [{ transform: 'scale(.6)' }, { transform: 'scale(1.12)', offset: .6 }, { transform: 'none' }], 240);

// 縦に並ぶカード。中身や出し入れで高さが変わったら、前の高さから新しい高さへつなぐ。
// アプリ版の窓はページの高さに合わせて伸び縮みするので、これだけで窓もなめらかに動く
const BOXES = [quickEl, resEl, launchEl, settingsEl, hintsEl, histWrap];
const boxH = new Map(), glides = new Map();   // いまの高さ (動き終わったあとの値) / 動いている途中のもの
const natural = el => el.hidden ? 0 : el.offsetHeight;
function stopGlide(el) {
  const a = glides.get(el); if (!a) return;
  glides.delete(el); a.onfinish = null; a.at = a.currentTime; a.cancel();
  el.classList.remove('gliding', 'leaving'); el.inert = false;
}
function rest() { for (const el of BOXES) stopGlide(el); for (const el of BOXES) boxH.set(el, natural(el)); }
function glide(el, from, to) {
  // 0 まで縮めるときは、余白とふち線もいっしょに縮めないと最後に段差が残る
  const zero = { height: '0px', marginTop: '0px', paddingTop: '0px', paddingBottom: '0px', borderTopWidth: '0px', borderBottomWidth: '0px' };
  const at = h => h ? { height: h + 'px' } : zero;
  const a = move(el, !to ? [{ height: from + 'px', opacity: 1 }, { opacity: 0, offset: .5 }, Object.assign({ opacity: 0 }, zero)] : !from ? [zero, { height: to + 'px' }] : [at(from), at(to)], 160 + Math.min(100, Math.abs(to - from) * .2));
  if (!a) return;
  glides.set(el, a); a.from = from; a.to = to;
  el.classList.add('gliding');
  if (!to) { el.classList.add('leaving'); el.inert = true; }
  a.onfinish = () => { stopGlide(el); postHeight(); };
}
function settle() {
  const now = new Map(), going = new Map(glides);   // 途中で次の変化が来たら、いま見えている高さから続ける
  for (const el of BOXES) now.set(el, glides.has(el) && el.offsetHeight ? el.getBoundingClientRect().height : boxH.get(el) || 0);
  for (const el of BOXES) stopGlide(el);
  const was = new Map(boxH);
  for (const el of BOXES) boxH.set(el, natural(el));
  if (!was.size || !motionOn() || document.hidden || root.classList.contains('boot')) return;
  const inn = BOXES.filter(el => boxH.get(el) && !was.get(el)), out = BOXES.filter(el => !boxH.get(el) && now.get(el) > 1);
  // 行き先が同じなら、動きを始めからやり直さずに続ける
  const keep = (el, a) => {
    if (!a || a.to !== boxH.get(el) || inn.length && out.includes(el)) return false;
    glide(el, a.from, a.to);
    const b = glides.get(el); if (b) b.currentTime = a.at;
    return !!b;
  };
  const kept = BOXES.filter(el => keep(el, going.get(el)));
  // 入れ替わり (入力例 → 答え、答え → 設定 など) は、前のカードの高さを新しいカードが引き継ぐ
  let left = inn.length ? out.reduce((n, el) => n + now.get(el), 0) : 0;
  if (!inn.length) for (const el of out) if (!kept.includes(el)) glide(el, now.get(el), 0);
  for (const el of inn) {
    const from = left || now.get(el);   // now が 0 でないのは、閉じている途中でまた開いたとき
    if (Math.abs(from - boxH.get(el)) > 1) glide(el, from, boxH.get(el));
    left = 0;
    move(el, [{ opacity: 0 }, { opacity: 1 }], 140);
  }
  for (const el of BOXES) if (!inn.includes(el) && !kept.includes(el) && boxH.get(el) && Math.abs(now.get(el) - boxH.get(el)) > 1) glide(el, now.get(el), boxH.get(el));
}
// 一覧を描き直すとき: 残った行は元の場所から、新しい行はふわっと出す。行は data-key で見分ける
function flip(list, draw) {
  const old = new Map();
  if (motionOn() && list.offsetParent) for (const li of list.children) if (li.dataset.key) old.set(li.dataset.key, li.offsetTop - list.offsetTop);
  draw();
  if (!old.size) return;
  for (const li of list.children) {
    const k = li.dataset.key, y = li.offsetTop - list.offsetTop; if (!k) continue;
    if (!old.has(k)) move(li, [{ opacity: 0, transform: 'translateY(-8px)' }, { opacity: 1, transform: 'none' }], 220);
    else if (old.get(k) !== y) move(li, [{ transform: 'translateY(' + (old.get(k) - y) + 'px)' }, { transform: 'none' }], 220);
  }
}

// ===================== 描画 =====================
let liveTimer = null, flashTimer = null;
function stopLive() { if (liveTimer) { clearInterval(liveTimer); liveTimer = null; } }
const prefKey = () => results.map(r => r.id).sort().join('|');

// 入力欄の高さを中身に合わせる (改行したら伸びる)
function fitQ() {
  clearBtn.hidden = !qEl.value;
  qEl.style.height = 'auto';
  const h = qEl.scrollHeight;
  qEl.style.height = h + 'px';
  qEl.style.overflowY = h > 260 ? 'auto' : 'hidden';   // 最大の高さを超えたときだけスクロール
}
function evaluate() {
  fitQ();
  results = qEl.value.trim() ? T.interpret(qEl.value, { lang, app: isApp }) : [];
  // 前に選んだ解釈を最初から選んでおく (並び順は変えない。分割表示で左右が入れ替わらないように)
  keepList();
  const i = results.length > 1 ? results.findIndex(r => r.id === prefs[prefKey()]) : -1;
  sel = i > 0 ? i : 0;
  rowSel = -1;
  prepLaunch();
  render();
  sendLaunch();
}

const drawers = { settings: settingsEl, help: hintsEl, bookmarks: histWrap };
let cmdDrawer = null;   // 「設定」などのコマンドで開いた引き出し (入力が変わったら閉じる)
// 入力欄の右上の ×。Esc と違って、続けて足している途中でも一度で全部消す
clearBtn.addEventListener('mousedown', e => e.preventDefault());   // 入力欄のフォーカス (スマホのキーボード) を外さない
clearBtn.addEventListener('click', () => {
  if (composing) qEl.blur();   // 変換中の文字を確定させてから消す (そのままだと、消したあとに戻ってくることがある)
  qEl.value = ''; histIdx = -1;
  evaluate(); qEl.focus();
});
let composing = false;
qEl.addEventListener('compositionstart', () => { composing = true; });
qEl.addEventListener('compositionend', () => { composing = false; });

// 引き出しは一度にひとつだけ開く (アプリの窓が縦に伸びすぎないように)
function setDrawer(name, open) {
  for (const k of Object.keys(drawers)) drawers[k].hidden = k === name ? !open : (open ? true : drawers[k].hidden);
  gearBtn.classList.toggle('on', !settingsEl.hidden);
  infoBtn.classList.toggle('on', !hintsEl.hidden);
  bmOpen.classList.toggle('on', !histWrap.hidden);
  gearBtn.setAttribute('aria-expanded', String(!settingsEl.hidden));
  infoBtn.setAttribute('aria-expanded', String(!hintsEl.hidden));
  bmOpen.setAttribute('aria-expanded', String(!histWrap.hidden));
  if (!settingsEl.hidden && window.loadFace) setTimeout(() => CHOICES.face.forEach(window.loadFace), motionOn() ? 320 : 0);   // フォントのボタンは、そのフォントで見せる (読み込みで開く動きが引っかからないように、開き終わってから)
  if (!histWrap.hidden) renderBookmarks();   // 開くたびに答えを出し直す (日付などは日々変わる)
  updateQuick();
  postSize();
}
const anyDrawerOpen = () => Object.values(drawers).some(d => !d.hidden);
// 入力欄が空で、ほかに何も出ていないときだけ入力例を出す
function updateQuick() {
  quickEl.hidden = !(settings.quick && !qEl.value.trim() && resEl.hidden && !anyDrawerOpen());
}

const touchOnly = matchMedia('(hover: none)');
let lastKind = '', again = false;   // again: もう一度生成 (サイコロなど)
function render() {
  clearTimeout(flashTimer);
  stopLive();
  const r = current = results[sel] || null;
  const want = r && r.kind === 'panel' ? r.panel : null;
  if (cmdDrawer && cmdDrawer !== want) { setDrawer(cmdDrawer, false); cmdDrawer = null; }
  if (want && drawers[want].hidden) { setDrawer(want, true); cmdDrawer = want; }
  listOpen = r && LISTS[r.panel] ? r.panel : null;
  if (!r || want) {
    resEl.hidden = true; lastKind = '';
    pickerOpen = false;
    updateBookmarkBtn(); updateQuick(); postSize();
    return;
  }
  // 答えの種類が変わったときと、振り直したときだけ絵を跳ねさせる (同じ種類で数字が変わるだけのときは動かさない)
  const kindKey = listOpen || r.id + '|' + r.label, jump = again || kindKey !== lastKind;
  lastKind = kindKey; again = false;
  resEl.hidden = false;
  const split = results.length > 1 && settings.alts && !(ln.primary && ln.mode && !ln.mode.only);   // 候補の下の小さなカードは1つだけ
  resEl.classList.toggle('split', split);
  resEl.classList.toggle('ls', !!listOpen);   // 一覧は自分の見出しを持っているので、答えの見出しはしまう
  resEl.classList.toggle('solo', !split && (r.big === '' || r.big == null));   // 答えの字がないもの (カラーピッカーなど) は見出しを大きく
  labelEl.textContent = split ? t(touchOnly.matches ? 'splitHeadTouch' : 'splitHead')(results.length) : plainLabel(r);
  artEl.hidden = split || !artOn;
  if (!split) drawArt(r);
  regenBtn.hidden = !r.regen;

  const hasBig = r.big !== '' && r.big != null;
  bigEl.hidden = split || !hasBig;
  sizeBig(hasBig ? String(r.big) : '');
  bigEl.innerHTML = (r.swatch ? swatchHtml(r.swatch) + (r.kind === 'color' ? caret : '') : '') + bigHtml(r) + enterHint(enterVerb(r)) + '<span class="copied" id="copied">' + esc(t('copied')) + '</span>';
  const rows = r.rows || [];
  rowsEl.innerHTML = rowsHtml(rows);
  colsEl.hidden = !split;
  colsEl.classList.toggle('many', results.length > 2);
  colsEl.innerHTML = split ? results.map(colHtml).join('') : '';
  if (jump) for (const el of resEl.querySelectorAll(split ? '.res-col .art svg' : listOpen ? '.panel .art svg' : '#rart svg')) hop(el);

  // パネル
  if (r.panel === 'picker') { if (!pickerOpen) fillPresets(); pickerOpen = true; paintPicker(); }
  else if (r.kind !== 'color') pickerOpen = false;
  else if (pickerOpen && !pushing) { setCp(T.parseColor(r.big)); paintPicker(); }   // 入力欄で色を書き換えたらピッカーも追従
  showPicker();
  ppanel.hidden = !r.pass;
  if (r.pass) syncPassPanel(r.pass);
  tpanel.hidden = r.panel !== 'todo';
  tmpanel.hidden = r.panel !== 'timer';
  if (r.panel === 'todo') renderTodoList();
  if (r.panel === 'timer') { renderTimerList(); liveTimer = setInterval(renderTimerList, 1000); }

  // 毎秒かわる結果 (時計など)。分割表示ではどの列も動かす
  const live = (split ? results : [r]).filter(x => x.refresh);
  markRow();
  if (live.length) liveTimer = setInterval(() => {
    for (const x of live) {
      if (!results.includes(x)) continue;
      const n = x.refresh();
      x.big = n.big; x.rows = n.rows;
      const box = split ? colsEl.querySelector('.res-col[data-i="' + results.indexOf(x) + '"]') : resEl;
      if (!box) continue;
      const bt = box.querySelector(split ? '.col-big .bigtext' : '#rbig .bigtext');
      if (bt) bt.textContent = n.big;
      const ab = split ? box.querySelector('.art') : artEl;
      if (!split) drawArt(x);
      else if (ab && artOn) ab.innerHTML = artHtml(x, 64);
      box.querySelectorAll(split ? '.res-rows .res-row' : '#rrows .res-row').forEach((el, i) => {
        if (!n.rows[i]) return;
        el.dataset.v = n.rows[i][1]; el.querySelector('.v').textContent = n.rows[i][1];
      });
    }
  }, 1000);

  placeLaunch();

  updateBookmarkBtn();
  updateQuick();
  postSize();
}
// 長い数は、カンマの所で折り返す (18,446,744,07 / 3,709 や 10^3 / 08 のように、途中で切らない)
function bigHtml(r) {
  if (r.kind !== 'math') return '<span class="bigtext">' + esc(r.big) + '</span>';
  const [a, p] = String(r.big).split(/(?=10\^)/);
  return '<span class="bigtext num">' + esc(a).replace(/,/g, ',<wbr>') + (p ? '<span class="pow">' + esc(p) + '</span>' : '') + '</span>';
}
// 見出しから「(Enterで確定)」を外す (Enter の案内は答えの横に出す)
const plainLabel = r => String(r.label || '').replace(/\s*[(（](?:Enter ?で確定|press Enter)[)）]\s*$/i, '');
// Enter を押すと何が起きるか
const enterVerb = r => r.action ? t('kConfirm') : r.regen && r.enter === 'regen' ? t('kAgain') : r.fallback ? t('kCopyText') : r.digits ? t('kCopyAll') : t('kCopy');
function rowsHtml(rows) {
  return rows.map(([k, v, all]) =>   // all: 見せる値は途中を省いていて、コピーは全部のとき
    '<button type="button" class="res-row" data-v="' + esc(all !== undefined ? all : v) + '"><span class="k">' + esc(k) + '</span><span class="v">' + esc(v) + '</span></button>').join('');
}
// 解釈が割れたときの1つぶん。どれも同じ大きさで出し、Enter でコピーされるものに色をつける
function colHtml(a, i) {
  const big = a.big == null ? '' : String(a.big), w = [...big].reduce((n, c) => n + (c > '\u0fff' ? 2 : 1), 0);
  return '<div class="res-col' + (i === sel ? ' sel' : '') + '" data-i="' + i + '" role="group" aria-current="' + (i === sel) + '">' +
    '<div class="col-top"><span class="art s" aria-hidden="true">' + artHtml(a, 64) + '</span><div class="col-main">' +
    '<div class="col-label">' + esc(a.label) + '</div>' +
    '<div class="col-big' + (w > 18 ? ' xlong' : w > 11 ? ' long' : '') + '" title="' + esc(t('tCopy')) + '">' + (a.swatch ? swatchHtml(a.swatch) : '') +
      '<span class="bigtext">' + esc(big) + '</span>' + (i === sel ? '<span class="copied">' + esc(t('copied')) + '</span>' : '') + '</div></div></div>' +
    ((a.rows || []).length ? '<div class="res-rows">' + rowsHtml(a.rows) + '</div>' : '') +
  '</div>';
}
// ↑↓ で選ぶ内訳の行 (解釈が割れているときは、選んでいるほうの内訳)
const rowEls = () => resEl.hidden || resEl.classList.contains('compact') || !settings.rows ? []
  : [...(resEl.classList.contains('split') ? colsEl.querySelectorAll('.res-col.sel .res-row') : rowsEl.hidden ? [] : rowsEl.querySelectorAll('.res-row'))];
function markRow() {
  const els = rowEls();
  if (rowSel >= els.length) rowSel = -1;
  for (const x of resEl.querySelectorAll('.res-row.cur')) x.classList.remove('cur');
  if (els[rowSel]) els[rowSel].classList.add('cur');
  resEl.classList.toggle('row-on', rowSel >= 0 || (ln.sel >= 0 && !ln.primary));
}
// 動かせたら true。下の端まで来たら false を返し、続きの候補 (アプリ・ファイル) へ渡す
function moveRow(d) {
  const below = !launchEl.hidden && lnItems.length > 0;
  if (below && (ln.primary || ln.sel > 0 || (ln.sel === 0 && d > 0))) return false;
  const n = rowEls().length;
  if (below && ln.sel === 0) { moveLaunch(-1); rowSel = n - 1; }
  else if (d > 0 && rowSel >= n - 1 && below) return false;
  else if (!n) return false;
  else rowSel = Math.max(-1, Math.min(n - 1, rowSel + d));
  markRow();
  const el = rowEls()[rowSel];
  if (el && el.scrollIntoView) el.scrollIntoView({ block: 'nearest' });
  return true;
}
async function copyRow() {
  const el = rowEls()[rowSel]; if (!el) return;
  await copyText(el.dataset.v, !!current && current.kind === 'pass');
  el.classList.add('done');
  setTimeout(() => el.classList.remove('done'), 1000);
  remember(qEl.value);
  if (isApp && settings.closeOnCopy) setTimeout(hideApp, 160);
}
// 別の解釈を主役にする。次から同じ形の入力ではこちらを先に選ぶ
function promote(i) {
  if (!results[i]) return;
  sel = i; rowSel = -1;
  prefs[prefKey()] = results[i].id;
  store.set('prefs', prefs);
  render();
}
// 列をクリック → その解釈を選ぶ。答えをクリック → 選んでコピー。内訳の行 → その値をコピー
colsEl.addEventListener('click', async e => {
  const col = e.target.closest('.res-col'); if (!col) return;
  const i = +col.dataset.i;
  const row = e.target.closest('.res-row');
  if (row) {
    await copyText(row.dataset.v);
    row.classList.add('done');
    setTimeout(() => row.classList.remove('done'), 1000);
    return;
  }
  if (i !== sel) promote(i);
  if (e.target.closest('.swatch') && current && current.kind === 'color') togglePicker();
  else if (e.target.closest('.col-big')) copyPrimary();
  qEl.focus();
});

// 操作の結果を一瞬だけ見せる (ToDo追加 ✓ など)
function flash(label, big, swatch) {
  results = []; sel = 0; current = null; stopLive();
  qEl.value = ''; fitQ();
  if (cmdDrawer) { setDrawer(cmdDrawer, false); cmdDrawer = null; }
  resEl.hidden = false;
  labelEl.textContent = label;
  bigEl.hidden = false; sizeBig(big);
  bigEl.innerHTML = (swatch ? swatchHtml(swatch) : '') + '<span class="bigtext">' + esc(big) + '</span>';
  resEl.classList.remove('split', 'solo', 'ls'); listOpen = null; colsEl.hidden = true; colsEl.innerHTML = '';
  rowsEl.hidden = true; regenBtn.hidden = true;
  for (const p of [cpanel, ppanel, tpanel, tmpanel]) p.hidden = true;
  pickerOpen = false; resEl.classList.remove('picking');
  updateBookmarkBtn(); updateQuick(); postSize();
  clearTimeout(flashTimer);
  flashTimer = setTimeout(() => { if (!qEl.value.trim()) render(); }, 1100);
}
let toastTimer = null;
// undo を渡すと「元に戻す」ボタンを付ける (消す操作は確認を出さず、あとから戻せるようにする)
function toast(msg, ms, undo) {
  const m = document.createElement('span');
  m.className = 't-msg'; m.textContent = msg;
  toastEl.replaceChildren(m);
  toastEl.classList.toggle('act', !!undo);
  if (undo) {
    const b = document.createElement('button');
    b.type = 'button'; b.textContent = t('undo');
    b.addEventListener('click', () => { if (!toastEl.classList.contains('on')) return; hideToast(); undo(); qEl.focus(); });
    toastEl.append(b);
  }
  toastEl.classList.add('on');
  clearTimeout(toastTimer);
  toastTimer = setTimeout(hideToast, ms || 6000);
}
// 引っこみ終わってから中身を消す (先に消すと、消えていく途中で形が変わる)
function hideToast() {
  clearTimeout(toastTimer); toastEl.classList.remove('on');
  toastTimer = setTimeout(() => toastEl.replaceChildren(), motionOn() ? 260 : 0);
}
// 消したものを元の位置に戻す (そのあいだに変わった一覧にも効くように、今の一覧へ差し込む)
function putBack(list, item, i) { if (!list.includes(item)) list.splice(Math.min(i, list.length), 0, item); }

// ===================== コピー =====================
// secret: パスワードなど。アプリ版では Windows のクリップボード履歴 (Win+V) に残さないように本体へ伝える
async function copyText(text, secret) {
  if (host) { post({ type: 'copy', text, secret: !!secret }); return; }
  try { await navigator.clipboard.writeText(text); }
  catch (e) {
    const ta = document.createElement('textarea');
    ta.value = text; ta.style.position = 'fixed'; ta.style.opacity = '0';
    document.body.appendChild(ta); ta.select();
    try { document.execCommand('copy'); } catch (e2) {}
    ta.remove();
  }
}
async function copyPrimary() {
  if (!current || current.panel || current.action) return;
  await copyText(String(current.copy !== undefined ? current.copy : current.big), current.kind === 'pass');
  const c = resEl.querySelector(resEl.classList.contains('split') ? '.res-col.sel .copied' : '#copied');
  if (c) { c.classList.add('on'); setTimeout(() => c.classList.remove('on'), 1200); }
  remember(qEl.value);
  if (current && current.kind === 'color') keepColor(current.big);
}
bigEl.addEventListener('click', e => {
  if (!current) return;
  if (current.kind === 'color' && e.target.closest('.swatch, .caret')) { togglePicker(); return; }
  copyPrimary();
});
bigEl.addEventListener('keydown', e => {
  if (e.key !== 'Enter' && e.key !== ' ') return;
  e.preventDefault();
  copyPrimary();
});
rowsEl.addEventListener('click', async e => {
  const row = e.target.closest('.res-row'); if (!row) return;
  await copyText(row.dataset.v, !!current && current.kind === 'pass');
  row.classList.add('done');
  setTimeout(() => row.classList.remove('done'), 1000);
});
regenBtn.addEventListener('click', () => { again = true; evaluate(); qEl.focus(); });

// ===================== カラーピッカー (透明度つき) =====================
const cpSquare = $('#cpSquare'), cpCursor = $('#cpCursor'), cpHue = $('#cpHue'), cpAlpha = $('#cpAlpha'), cpDrop = $('#cpDrop'),
      cpFmt = $('#cpFmt'), cpHex = $('#cpHex'), cpAlphaVal = $('#cpAlphaVal'), cpCopy = $('#cpCopy'), cpShades = $('#cpShades'), cpPresets = $('#cpPresets');
const PRESETS = ['#7C9885', '#D97757', '#4A6FA5', '#C9A96E', '#8B5A6B', '#3D5A4C', '#E8927C', '#5B7C99', '#B08968', '#2E2C28', '#FFFFFF', '#9B968C'];
const SHADES = [94, 86, 76, 66, 55, 45, 35, 25, 15];   // 明るさちがいの列の明るさ (%)
const FORMATS = ['hex', 'rgb', 'hsl'];
const cp = { h: 150, s: 0.35, v: 0.75, a: 1 };
const tone = { h: 150, s: 37 };   // 明るさちがいの列の色み
let pickerOpen = false, pushing = false;
let cpFormat = FORMATS.includes(store.get('colorFormat', 'hex')) ? store.get('colorFormat', 'hex') : 'hex';
let recent = arr('colors').filter(x => /^#[0-9A-F]{6}$/.test(x)).slice(0, 6);

function hsvToRgb(h, s, v) {
  h = ((h % 360) + 360) % 360;
  const c = v * s, x = c * (1 - Math.abs((h / 60) % 2 - 1)), m = v - c;
  const [r, g, b] = h < 60 ? [c, x, 0] : h < 120 ? [x, c, 0] : h < 180 ? [0, c, x] : h < 240 ? [0, x, c] : h < 300 ? [x, 0, c] : [c, 0, x];
  return { r: Math.round((r + m) * 255), g: Math.round((g + m) * 255), b: Math.round((b + m) * 255) };
}
function setCp(c) {
  if (!c) return;
  const r = c.r / 255, g = c.g / 255, b = c.b / 255, mx = Math.max(r, g, b), d = mx - Math.min(r, g, b);
  let h = 0;
  if (d !== 0) h = 60 * (mx === r ? ((g - b) / d) % 6 : mx === g ? (b - r) / d + 2 : (r - g) / d + 4);
  if (d !== 0) cp.h = (h + 360) % 360;   // 無彩色のときは色相を動かさない
  cp.s = mx === 0 ? 0 : d / mx; cp.v = mx; cp.a = c.a === undefined ? 1 : c.a;
}
function cpColor() { return Object.assign(hsvToRgb(cp.h, cp.s, cp.v), { a: cp.a }); }
function toHsl() {
  const l = cp.v * (1 - cp.s / 2), m = Math.min(l, 1 - l);
  return { h: Math.round(cp.h) % 360, s: m ? Math.round((cp.v - l) / m * 100) : 0, l: Math.round(l * 100) };
}
function colorCode(c, f) {
  const a = c.a < 1 ? ', ' + +c.a.toFixed(2) : '', A = a ? 'a' : '';
  if (f === 'rgb') return 'rgb' + A + '(' + c.r + ', ' + c.g + ', ' + c.b + a + ')';
  if (f === 'hsl') { const o = toHsl(); return 'hsl' + A + '(' + o.h + ', ' + o.s + '%, ' + o.l + '%' + a + ')'; }
  return T.colorHex(c);
}
function paintPicker(keepTone) {
  const c = cpColor(), hex = T.colorHex(c), solid = hex.slice(0, 7), o = toHsl();
  if (!keepTone) { tone.h = o.h; tone.s = o.s; }
  cpanel.style.setProperty('--cp-hue', 'hsl(' + cp.h.toFixed(0) + ',100%,50%)');
  cpanel.style.setProperty('--cp-color', solid);
  cpCursor.style.left = (cp.s * 100) + '%';
  cpCursor.style.top = ((1 - cp.v) * 100) + '%';
  cpSquare.setAttribute('aria-valuenow', Math.round(cp.s * 100));
  cpSquare.setAttribute('aria-valuetext', hex);
  cpHue.value = Math.round(cp.h);
  cpAlpha.value = Math.round(cp.a * 100);
  $('#cpFmtName').textContent = cpFormat.toUpperCase();
  cpAlphaVal.textContent = cpFormat === 'hex' && c.a < 1 ? Math.round(cp.a * 100) + '%' : '';
  if (document.activeElement !== cpHex) cpHex.value = colorCode(c, cpFormat);
  cpHex.classList.toggle('long', cpHex.value.length > 20);
  paintShades(solid, o.l);
  return hex;
}
// 今の色と同じ色みで、明るさだけ変えた列。いちばん近い段に今の色が入る
function paintShades(solid, light) {
  let at = 0;
  SHADES.forEach((l, i) => { if (Math.abs(l - light) < Math.abs(SHADES[at] - light)) at = i; });
  [...cpShades.children].forEach((b, i) => {
    const hx = i === at ? solid : T.colorHex(T.parseColor('hsl(' + tone.h + ', ' + tone.s + '%, ' + SHADES[i] + '%)'));
    b.dataset.c = hx; b.title = hx; b.setAttribute('aria-label', hx);
    b.style.background = hx; b.style.color = SHADES[i] > 50 ? '#000' : '#fff';
    b.classList.toggle('on', i === at);
  });
}
// ピッカーで動かした色を入力欄に書き戻す
function pushLive(keepTone) {
  pushing = true;
  qEl.value = paintPicker(keepTone);
  evaluate();
  pushing = false;
}
// 開いている間は内訳をしまう (色を変えても、ピッカーの位置が動かないように)
function showPicker() {
  const split = resEl.classList.contains('split');
  cpanel.hidden = !pickerOpen;
  rowsEl.hidden = split || pickerOpen || !(current && (current.rows || []).length);
  resEl.classList.toggle('picking', pickerOpen);
}
function togglePicker() {
  pickerOpen = !pickerOpen;
  if (pickerOpen) { fillPresets(); setCp(T.parseColor(current.big)); paintPicker(); }
  rowSel = -1; showPicker(); markRow(); postSize();
}
// 最近コピーした色を先頭に、残りを決まった色で埋める
function fillPresets() {
  cpPresets.replaceChildren(...[...new Set([...recent, ...PRESETS])].slice(0, 12).map(hx => {
    const b = document.createElement('button');
    b.type = 'button'; b.className = 'cp-swatch'; b.style.background = hx; b.dataset.c = hx; b.title = hx; b.setAttribute('aria-label', hx);
    return b;
  }));
}
function keepColor(hex) {
  if (!settings.history) return;
  hex = hex.slice(0, 7).toUpperCase();
  recent = [hex, ...recent.filter(x => x !== hex)].slice(0, 6);
  store.set('colors', recent);
}
function useSwatch(e, keepTone) {
  const b = e.target.closest('button'); if (!b) return;
  setCp(Object.assign(T.parseColor(b.dataset.c), { a: cp.a })); pushLive(keepTone);
}
function squareToSV(x, y) {
  const r = cpSquare.getBoundingClientRect();
  cp.s = r.width ? Math.min(Math.max(x - r.left, 0), r.width) / r.width : 0;
  cp.v = r.height ? 1 - Math.min(Math.max(y - r.top, 0), r.height) / r.height : 0;
}
cpSquare.addEventListener('pointerdown', e => { e.preventDefault(); cpSquare.setPointerCapture(e.pointerId); squareToSV(e.clientX, e.clientY); pushLive(); });
cpSquare.addEventListener('pointermove', e => { if (e.buttons !== 1) return; e.preventDefault(); squareToSV(e.clientX, e.clientY); pushLive(); });
cpSquare.addEventListener('touchmove', e => e.preventDefault(), { passive: false });
cpSquare.addEventListener('touchstart', e => e.preventDefault(), { passive: false });
// 矢印で 1%、Shift を押しながらで 10% ずつ
cpSquare.addEventListener('keydown', e => {
  const d = { ArrowLeft: ['s', -1], ArrowRight: ['s', 1], ArrowDown: ['v', -1], ArrowUp: ['v', 1] }[e.key];
  if (!d || e.ctrlKey || e.metaKey || e.altKey) return;
  e.preventDefault();
  cp[d[0]] = Math.min(1, Math.max(0, cp[d[0]] + d[1] * (e.shiftKey ? 0.1 : 0.01)));
  pushLive();
});
cpHue.addEventListener('input', () => { cp.h = +cpHue.value; pushLive(); });
cpAlpha.addEventListener('input', () => { cp.a = +cpAlpha.value / 100; pushLive(); });
cpHex.addEventListener('input', () => {
  const v = cpHex.value.trim();
  const c = T.parseColor(/^[0-9a-f]+$/i.test(v) ? '#' + v : cpFormat === 'hsl' && /^[\d.]/.test(v) ? 'hsl(' + v + ')' : v);
  if (c) { setCp(c); pushLive(); }
});
cpHex.addEventListener('blur', () => { cpHex.value = colorCode(cpColor(), cpFormat); });
cpHex.addEventListener('keydown', e => { if (e.key === 'Enter' && !e.isComposing) { e.preventDefault(); copyCode(); } });
async function copyCode() {
  const c = cpColor();
  await copyText(colorCode(c, cpFormat));
  keepColor(T.colorHex(c));
  cpCopy.classList.add('done');
  setTimeout(() => cpCopy.classList.remove('done'), 1000);
}
cpCopy.addEventListener('click', copyCode);
cpFmt.addEventListener('click', () => {
  cpFormat = FORMATS[(FORMATS.indexOf(cpFormat) + 1) % FORMATS.length];
  store.set('colorFormat', cpFormat);
  paintPicker(true);
});
// 画面から色をとる (使えるブラウザだけ。アプリ版は、ほかの所を押すと窓がしまわれるので出さない)
cpDrop.hidden = isApp || !window.EyeDropper;
cpDrop.addEventListener('click', async () => {
  try { const c = await new window.EyeDropper().open(); setCp(T.parseColor(c.sRGBHex)); pushLive(); } catch (e) {}
});
for (let i = 0; i < SHADES.length; i++) { const b = document.createElement('button'); b.type = 'button'; cpShades.append(b); }
cpShades.addEventListener('click', e => useSwatch(e, true));
cpPresets.addEventListener('click', e => useSwatch(e));
if (recent[0]) setCp(T.parseColor(recent[0]));

// ===================== パスワードの条件パネル =====================
const ppLen = $('#ppLen'), ppLenVal = $('#ppLenVal'), ppToggles = $('#ppToggles');
let passOpts = null;
function syncPassPanel(o) {
  passOpts = Object.assign({}, o);
  ppLen.value = Math.min(o.len, 64);
  ppLenVal.textContent = o.len;
  for (const b of ppToggles.children) b.setAttribute('aria-pressed', String(!!o[b.dataset.k]));
}
// パネルを触ったら、その条件を入力欄の文字に書き戻す (ブックマークや履歴にそのまま残せる)
function pushPass() { qEl.value = T.passQuery(passOpts); evaluate(); }
ppLen.addEventListener('input', () => { if (!passOpts) return; passOpts.len = +ppLen.value; pushPass(); });
ppToggles.addEventListener('click', e => {
  const b = e.target.closest('.tgl'); if (!b || !passOpts) return;
  const k = b.dataset.k;
  passOpts[k] = !passOpts[k];
  if (!passOpts.upper && !passOpts.lower && !passOpts.digit && !passOpts.sym) passOpts[k] = true;   // 最後の1つは外せない
  pushPass();
});

// ===================== 一覧の部品 (ToDo・タイマー・ブックマークで同じもの) =====================
const svg = (d, w) => '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="' + (w || 2) + '" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + d + '</svg>';
const ICON = {
  check: svg('<path d="M5 12.5l4.5 4.5L19 7.5"/>', 3), plus: svg('<path d="M12 5v14M5 12h14"/>'), del: svg('<path d="M6 6l12 12M18 6L6 18"/>'),
  again: svg('<path d="M3 12a9 9 0 1 0 2.6-6.4"/><path d="M3 3v6h6"/>'),
};
const delBtn = name => '<button type="button" class="mini-btn del" title="' + esc(t('aDelete')) + '" aria-label="' + esc(t('aDelete') + ': ' + name) + '">' + ICON.del + '</button>';
const listArt = kind => artOn ? window.sprite(...window.tool({ kind, panel: kind }, '', { todos, timers }), 64) : '';
// 消したあとは、同じ場所に来た次の行へ (なければ入力欄へ)。キーボードで続けて消せるように
function focusRow(list, i, what) {
  const li = list.children[Math.min(i, list.children.length - 1)], el = li && li.querySelector(what);
  (el || qEl).focus({ preventScroll: true });
}
// 追加はいつもの入力欄だけで行う。追加の行か Enter で「todo 」の続きを打つ状態 (addPre) になり、足したあとも続けて打てる。
// この状態で打った文字は、そのまま中身になる (「完了報告を書く」が「完了」の操作に化けない)
const LISTS = {
  todo: { head: /^(?:to-?do|やること|タスク|tasks?)/i, word: () => 'todo', add: tpAdd, draw: () => renderTodoList(),
    parse: s => ({ type: 'todoAdd', text: s }) },
  timer: { head: /^(?:timer|タイマー|たいまー)/i, word: () => lang === 'en' ? 'timer' : 'タイマー', add: tmAdd, draw: () => renderTimerList(),
    parse: s => { const p = T.parseDuration(s); return p && { type: 'timerAdd', ms: p.ms, label: p.rest || T.fmtDuration(p.ms) }; } },
};
let listOpen = null;   // いま出ている一覧 ('todo' / 'timer')
let addPre = '', addKind = null;   // 続けて足している間の、入力欄の先頭の言葉
let newId = null;   // いま足した行 (少しのあいだ色をつける)
const addRest = () => qEl.value.slice(addPre.length).replace(/\s+/g, ' ').trim();
function startAdd(kind) {
  const m = qEl.value.trim().match(LISTS[kind].head);
  addKind = kind; addPre = (m ? m[0] : LISTS[kind].word()) + ' ';
  setQ(addPre);
}
function setQ(v) { qEl.value = v; evaluate(); qEl.focus(); qEl.setSelectionRange(v.length, v.length); }
// 打っている途中で一覧が消えないようにする: 足す内容は、答えのカードではなく一覧の「追加の行」に出す
function keepList() {
  if (addPre && !qEl.value.startsWith(addPre)) { addPre = ''; addKind = null; }
  if (addPre) {
    const s = addRest();
    results = [{ kind: addKind, id: addKind, label: '', big: '', rows: [], panel: addKind, action: (s && LISTS[addKind].parse(s)) || undefined }];
  } else if (listOpen && results[0] && results[0].action && results[0].action.type === listOpen + 'Add') {
    results = [Object.assign({}, results[0], { panel: listOpen })];
  }
}
function drawAdd(kind) {
  const el = LISTS[kind].add, a = current && current.panel === kind && current.action, on = addPre && addKind === kind;
  const key = s => '<span class="it-key">' + s + '</span>';
  let main, side = '';
  if (a) {
    const end = new Date(Date.now() + (a.ms || 0));
    main = '<span class="it-text">' + esc(kind === 'todo' ? a.text : a.label === T.fmtDuration(a.ms) ? a.label : T.fmtDuration(a.ms) + ' · ' + a.label) + '</span>';
    side = (kind === 'timer' ? '<span class="it-note">' + esc(t('endsAt')(end.getHours() + ':' + String(end.getMinutes()).padStart(2, '0'))) + '</span>' : '') +
      key('<span class="k-enter">' + esc(t('hint')(t(kind === 'todo' ? 'kAddIt' : 'kStart'))) + '</span><span class="k-tap">' + esc(t(kind === 'todo' ? 'kAddIt' : 'kStart')) + '</span>');
  } else if (on) main = '<span class="it-text">' + esc(t(kind === 'timer' && addRest() ? 'timerHow' : 'addHere')) + '</span>';
  else { main = '<span class="it-text">' + esc(t(kind + 'New')) + '</span>'; side = kind === 'timer' ? '<span class="it-note">' + esc(t('timerEx')) + '</span>' : ''; }
  el.classList.toggle('ready', !!a); el.classList.toggle('on', !!on && !a);
  el.innerHTML = '<span class="it-plus">' + ICON.plus + '</span>' + main + side;
}
for (const kind of Object.keys(LISTS)) LISTS[kind].add.addEventListener('click', () => {
  if (current && current.panel === kind && current.action) onEnter(false);
  else if (addPre && addKind === kind) qEl.focus();
  else startAdd(kind);
});
// 足したあと。続けて足しているなら一覧に残り、そうでなければ入力欄を空にして、足した行を少し見せてから閉じる
function added(kind, id) {
  newId = id;
  if (addPre) { setQ(addPre); newId = null; return true; }
  if (listOpen !== kind) { newId = null; return false; }
  results = []; sel = 0; current = null;
  qEl.value = ''; fitQ();
  LISTS[kind].draw(); newId = null;
  updateBookmarkBtn(); updateQuick(); postSize();
  clearTimeout(flashTimer);
  flashTimer = setTimeout(() => { if (!qEl.value.trim()) render(); }, 1600);
  return true;
}
for (const p of [tpanel, tmpanel]) p.addEventListener('pointerdown', () => clearTimeout(flashTimer));   // 触ったら閉じない

// ===================== ToDo =====================
function saveTodos() { store.set('todos', todos); }
function addTodo(text) { todos.unshift({ id: 't' + Date.now() + Math.random().toString(36).slice(2, 7), text, done: false }); saveTodos(); return todos[0].id; }
function findTodo(name, openFirst) {
  const nl = name.toLowerCase();
  return (openFirst && todos.find(x => !x.done && x.text.toLowerCase().includes(nl))) || todos.find(x => x.text.toLowerCase().includes(nl)) || null;
}
function renderTodoList() {
  const sorted = [...todos].sort((a, b) => (a.done === b.done ? 0 : a.done ? 1 : -1));
  flip(tpList, () => tpList.innerHTML = sorted.map(x =>
    '<li class="it' + (x.done ? ' done' : '') + (x.id === newId ? ' new' : '') + '" data-id="' + esc(x.id) + '" data-key="' + esc(x.id) + '">' +
      '<button type="button" class="tp-check" aria-pressed="' + !!x.done + '" aria-label="' + esc(t('aCheck') + ': ' + x.text) + '">' + ICON.check + '</button>' +
      '<span class="it-text">' + esc(x.text) + '</span>' + delBtn(x.text) +
    '</li>').join(''));
  const done = todos.filter(x => x.done).length, left = todos.length - done;
  tpClear.hidden = !done; tpClear.textContent = t('todoClear')(done);
  $('#tpSum').textContent = !todos.length ? t('lsNone') : left ? t('todoLeft')(left) : t('todoAll');
  $('#tpArt').innerHTML = listArt('todo');
  drawAdd('todo');
  postSize();
}
tpList.addEventListener('click', e => {
  const item = e.target.closest('.it'); if (!item) return;
  const x = todos.find(y => y.id === item.dataset.id); if (!x) return;
  if (e.target.closest('.del')) { const i = [...tpList.children].indexOf(item); removeTodo(x); focusRow(tpList, i, '.tp-check'); }
  else {
    x.done = !x.done; saveTodos(); renderTodoList();
    const again = [...tpList.children].find(el => el.dataset.id === x.id);   // 描き直しても、押していたところにいる
    if (again) { again.querySelector('.tp-check').focus({ preventScroll: true }); popIn(again.querySelector('.tp-check')); }
  }
});
function removeTodo(x) {
  const i = todos.indexOf(x);
  todos = todos.filter(y => y !== x); saveTodos(); renderTodoIfOpen();
  toast(t('todoRemoved') + '  ' + x.text, 6000, () => { putBack(todos, x, i); saveTodos(); renderTodoIfOpen(); });
}
function renderTodoIfOpen() { if (!tpanel.hidden) renderTodoList(); }
tpClear.addEventListener('click', () => {
  const before = todos, gone = todos.filter(x => x.done);
  todos = todos.filter(x => !x.done); saveTodos(); renderTodoList(); qEl.focus();
  toast(t('todoRemoved') + '  ' + gone.length, 6000, () => { gone.forEach(x => putBack(todos, x, before.indexOf(x))); saveTodos(); renderTodoIfOpen(); });
});
// ===================== タイマー =====================
let audio = null;
function saveTimers() { store.set('timers', timers); postTimers(); }
function addTimer(ms, label) {
  timers.unshift({ id: 'tm' + Date.now() + Math.random().toString(36).slice(2, 7), label: label || T.fmtDuration(ms), durationMs: ms, endAt: Date.now() + ms });
  saveTimers();
  const id = timers[0].id;
  if (isApp) return id;
  // 終了を知らせる準備 (どちらも利用者の操作の直後でないと許可されない)
  try { audio = audio || new (window.AudioContext || window.webkitAudioContext)(); } catch (e) {}
  try { if ('Notification' in window && Notification.permission === 'default') Notification.requestPermission(); } catch (e) {}
  return id;
}
function restartTimer(x) { x.endAt = Date.now() + x.durationMs; delete x.notified; saveTimers(); }
// ラベルの部分一致、なければ長さ (5m など) の一致で探す
function findTimer(query) {
  const nl = query.toLowerCase();
  const byLabel = timers.find(x => x.label.toLowerCase().includes(nl));
  if (byLabel) return byLabel;
  const p = T.parseDuration(query);
  return (p && !p.rest && timers.find(x => x.durationMs === p.ms)) || null;
}
function fmtCountdown(ms) {
  if (ms <= 0) return '00:00';
  const s = Math.ceil(ms / 1000), h = Math.floor(s / 3600), mi = Math.floor((s % 3600) / 60), p = n => String(n).padStart(2, '0');
  return (h > 0 ? h + ':' : '') + p(mi) + ':' + p(s % 60);
}
// 残りの割合 (行の下の線の長さ)
const leftOf = x => x.durationMs > 0 ? Math.max(0, Math.min(1, (x.endAt - Date.now()) / x.durationMs)) : 0;
function renderTimerList() {
  $('#tmArt').innerHTML = listArt('timer');   // 砂の量を残り時間に合わせる
  $('#tmSum').textContent = timers.length ? t('lsCount')(timers.length) : t('lsNone');
  drawAdd('timer');
  const sorted = [...timers].sort((a, b) => a.endAt - b.endAt);
  // 並びが同じなら残り時間だけ書き換える (毎秒作り直すと、ボタンのフォーカスや押しかけのクリックが消える)
  const key = sorted.map(x => x.id + (x.endAt <= Date.now() ? '!' : '')).join('|') + '|' + lang;
  if (tmList.dataset.key === key) {
    sorted.forEach((x, i) => {
      if (x.endAt <= Date.now()) return;
      const li = tmList.children[i];
      li.querySelector('.tm-time').textContent = fmtCountdown(x.endAt - Date.now());
      li.style.setProperty('--left', leftOf(x));
    });
    return;
  }
  tmList.dataset.key = key;
  flip(tmList, () => tmList.innerHTML = sorted.map(x => {
    const remain = x.endAt - Date.now(), done = remain <= 0;
    return '<li class="it tm' + (done ? ' done' : '') + (x.id === newId ? ' new' : '') + '" data-id="' + esc(x.id) + '" data-key="' + esc(x.id) + '" style="--left:' + leftOf(x) + '">' +
      '<span class="tm-time">' + (done ? '<span class="tm-end">' + esc(t('timerDone')) + '</span>' : fmtCountdown(remain)) + '</span>' +
      '<span class="it-text">' + esc(x.label) + '</span>' +
      '<button type="button" class="mini-btn restart" title="' + esc(t('aRestart')) + '" aria-label="' + esc(t('aRestart') + ': ' + x.label) + '">' + ICON.again + '</button>' + delBtn(x.label) +
    '</li>';
  }).join(''));
}
tmList.addEventListener('click', e => {
  const item = e.target.closest('.it'); if (!item) return;
  const x = timers.find(y => y.id === item.dataset.id); if (!x) return;
  const i = [...tmList.children].indexOf(item);
  if (e.target.closest('.del')) { removeTimer(x); renderTimerList(); focusRow(tmList, i, '.del'); }
  else if (e.target.closest('.restart')) {
    restartTimer(x); renderTimerList();
    const again = [...tmList.children].find(el => el.dataset.id === x.id);
    if (again) again.querySelector('.restart').focus({ preventScroll: true });
  } else return;
  postSize();
});
function removeTimer(x) {
  const i = timers.indexOf(x);
  timers = timers.filter(y => y !== x); saveTimers();
  toast(t('timerRemoved') + '  ' + x.label, 6000, () => { putBack(timers, x, i); saveTimers(); if (!tmpanel.hidden) { renderTimerList(); postSize(); } });
}
function beep() {
  if (!audio || !settings.sound) return;
  try {
    for (let i = 0; i < 3; i++) {
      const o = audio.createOscillator(), g = audio.createGain(), at = audio.currentTime + i * 0.32;
      o.frequency.value = 880; o.connect(g); g.connect(audio.destination);
      g.gain.setValueAtTime(0.0001, at); g.gain.exponentialRampToValueAtTime(0.25, at + 0.02); g.gain.exponentialRampToValueAtTime(0.0001, at + 0.25);
      o.start(at); o.stop(at + 0.27);
    }
  } catch (e) {}
}
// 終了したタイマーを知らせる。アプリ版は本体側が通知と音を出すので、ここでは画面内の表示だけ
function tickTimers() {
  const now = Date.now(); let changed = false;
  for (const x of timers) {
    if (x.notified || x.endAt > now) continue;
    x.notified = true; changed = true;
    if (now - x.endAt > 60000) continue;        // ページを閉じている間に終わったものは鳴らさない
    toast('⏰ ' + x.label + ' — ' + t('timerUp'));
    if (isApp) continue;
    beep();
    try { if ('Notification' in window && Notification.permission === 'granted') new Notification(t('mark'), { body: '⏰ ' + x.label + ' — ' + t('timerUp') }); } catch (e) {}
    if (document.hidden) document.title = '⏰ ' + x.label;
  }
  if (changed) { store.set('timers', timers); if (!tmpanel.hidden) renderTimerList(); }
}
setInterval(tickTimers, 1000);
document.addEventListener('visibilitychange', () => { if (!document.hidden) document.title = t('title'); });

// ===================== Enter で実行する操作 =====================
function runAction(a) {
  let x;
  switch (a.type) {
    case 'todoAdd': if (!added('todo', addTodo(a.text))) flash(t('todoAdded'), a.text); break;
    case 'todoCheck':
      if ((x = findTodo(a.text, true))) { x.done = true; saveTodos(); flash(t('todoDone'), x.text); } else flash('ToDo', t('notFound')(a.text)); break;
    case 'todoRemove':
      if ((x = findTodo(a.text))) { flash(t('todoRemoved'), x.text); removeTodo(x); } else flash('ToDo', t('notFound')(a.text)); break;
    case 'timerAdd': if (!added('timer', addTimer(a.ms, a.label))) flash(t('timerAdded'), a.label); break;
    case 'timerRemove':
      if ((x = findTimer(a.text))) { flash(t('timerRemoved'), x.label); removeTimer(x); } else flash(lang === 'en' ? 'Timers' : 'タイマー', t('notFound')(a.text)); break;
    case 'timerRestart':
      if ((x = findTimer(a.text))) { restartTimer(x); flash(t('timerRestarted'), x.label); } else flash(lang === 'en' ? 'Timers' : 'タイマー', t('notFound')(a.text)); break;
    case 'theme': { settings.theme = a.value; saveSettings(); flash(t('applied'), a.value === 'auto' ? t('auto') : t(a.value)); break; }
    case 'lang': { settings.lang = a.value; saveSettings(); flash(t('applied'), a.value === 'en' ? 'English' : '日本語'); break; }
    case 'accent': { settings.accent = a.value || DEFAULT_ACCENT; saveSettings(); flash(t('accentSet'), settings.accent.toUpperCase(), settings.accent); break; }
    case 'quit': post({ type: 'quit' }); break;
  }
}
function onEnter(alt) {
  const r = current; if (!r) return;
  if (r.action) { if (!addPre) remember(qEl.value); runAction(r.action); return; }
  if (r.panel) { if (LISTS[r.panel] && !addPre) startAdd(r.panel); return; }   // そのまま続けて追加できるように
  if (r.regen && (r.enter === 'regen') !== alt) { again = true; evaluate(); return; }   // 振り直し
  copyPrimary().then(() => { if (isApp && settings.closeOnCopy) setTimeout(hideApp, 160); });
}

// ===================== ブックマーク =====================
function bookmarkable(r) { return !!r && !r.action && !r.panel && r.big !== '' && r.big != null; }
const isSaved = () => bookmarks.some(b => b.q === qEl.value.trim());
function updateBookmarkBtn() {
  const ok = bookmarkable(current), saved = ok && isSaved();
  bookmarkBtn.hidden = !ok;
  bookmarkBtn.classList.toggle('saved', saved);
  bookmarkBtn.title = (saved ? t('tUnsave') : t('tBookmark')) + keyName(' (Ctrl+S)');
  bookmarkBtn.setAttribute('aria-label', bookmarkBtn.title);
  bookmarkBtn.setAttribute('aria-pressed', String(saved));
}
// 保存したときの答えではなく、いま計算し直した答えを出す (「12/25まで」の日数などが古くならないように)。
// パスワードやサイコロのように毎回変わるものは、保存したときの値のまま
function liveAnswer(b) {
  try {
    const list = T.interpret(b.q, { lang, app: isApp });
    const r = (b.id && list.find(x => x.id === b.id)) || list[0];
    if (r && !r.regen && !r.action && !r.panel && r.big !== '' && r.big != null) return String(r.big);
  } catch (e) {}
  return b.a;
}
function renderBookmarks() {
  const n = bookmarks.length;
  bmCount.hidden = !n;
  bmCount.textContent = n > 99 ? '99+' : String(n);
  disarmClear();
  $('#clear').hidden = !n;
  $('#bmSum').textContent = n ? t('lsCount')(n) : t('lsNone');
  flip(histEl, () => histEl.innerHTML = n ? bookmarks.map((h, i) => {
    const v = liveAnswer(h);
    return '<li class="it" data-i="' + i + '" data-key="' + esc(h.q) + '"><button type="button" class="bm-open"><span class="hq" title="' + esc(h.q) + '">' + esc(h.q) + '</span><span class="ha" title="' + esc(v) + '">' + esc(v) + '</span></button>' + delBtn(h.q) + '</li>';
  }).join('') : '<li class="ls-empty">' + esc(t('bmEmpty')) + '</li>');
  postSize();
}
function toggleBookmark() {
  if (!bookmarkable(current)) return;
  const q = qEl.value.trim(); if (!q) return;
  const idx = bookmarks.findIndex(b => b.q === q);
  if (idx >= 0) removeBookmark(idx);
  else {
    bookmarks.unshift({ q, a: String(current.big), label: current.label, id: current.id });
    bookmarks.length = Math.min(bookmarks.length, BM_MAX);
    toast(t('bmSaved'), 2000);
  }
  store.set('bookmarks', bookmarks);
  renderBookmarks(); updateBookmarkBtn();
  popIn(bookmarkBtn); popIn(bmOpen);
}
function removeBookmark(i) {
  const b = bookmarks[i];
  bookmarks.splice(i, 1);
  toast(t('bmRemoved'), 6000, () => { putBack(bookmarks, b, i); bookmarksChanged(); });
}
function bookmarksChanged() { store.set('bookmarks', bookmarks); renderBookmarks(); updateBookmarkBtn(); }
bookmarkBtn.addEventListener('click', () => { toggleBookmark(); qEl.focus(); });
function openBookmark(i) {
  if (!bookmarks[i]) return;
  qEl.value = bookmarks[i].q;
  setDrawer('bookmarks', false); cmdDrawer = null;
  evaluate(); qEl.focus();
}
histEl.addEventListener('click', e => {
  const li = e.target.closest('li[data-i]'); if (!li) return;
  const i = +li.dataset.i;
  if (e.target.closest('.del')) {
    removeBookmark(i); bookmarksChanged();
    const next = histEl.querySelector('li[data-i="' + Math.min(i, bookmarks.length - 1) + '"] .bm-open');
    (next || qEl).focus();
    return;
  }
  openBookmark(i);
});
// 「全部消去」は 2 回押して消す。消したあとも少しのあいだは戻せる
let clearArmed = null;
function disarmClear() { clearTimeout(clearArmed); clearArmed = null; const c = $('#clear'); c.classList.remove('armed'); c.textContent = t('clearAll'); }
$('#clear').addEventListener('click', () => {
  const c = $('#clear');
  if (!clearArmed) { c.classList.add('armed'); c.textContent = t('clearConfirm'); clearArmed = setTimeout(disarmClear, 3000); return; }
  const gone = bookmarks;
  bookmarks = []; bookmarksChanged(); qEl.focus();
  toast(t('allCleared'), 8000, () => { gone.forEach((b, i) => { if (!bookmarks.some(x => x.q === b.q)) putBack(bookmarks, b, i); }); bookmarksChanged(); });
});
// 別のタブや窓で変えたら、こちらも読み直す。
// (古い一覧のまま次の保存をすると、別のタブで消したブックマークや ToDo が戻ってきてしまう)
addEventListener('storage', e => {
  if (e.storageArea !== localStorage || !e.key || !e.key.startsWith('toieba:')) return;
  const k = e.key.slice(7);
  if (k === 'bookmarks') { bookmarks = arr('bookmarks').slice(0, BM_MAX); renderBookmarks(); updateBookmarkBtn(); }
  else if (k === 'todos') { todos = arr('todos'); if (!tpanel.hidden) renderTodoList(); }
  else if (k === 'timers') { timers = arr('timers'); if (!tmpanel.hidden) renderTimerList(); }
});
function toggleBookmarks() { cmdDrawer = null; setDrawer('bookmarks', histWrap.hidden); }
bmOpen.addEventListener('click', toggleBookmarks);

// ===================== 設定・使い方 =====================
gearBtn.addEventListener('click', () => { cmdDrawer = null; setDrawer('settings', settingsEl.hidden); });
infoBtn.addEventListener('click', () => { cmdDrawer = null; setDrawer('help', hintsEl.hidden); });
for (const k of CHOICES.web) {
  const b = document.createElement('button');
  b.type = 'button'; b.dataset.v = k; b.textContent = ENGINES[k][0];
  $('#webSeg').appendChild(b);
}
for (const seg of document.querySelectorAll('.seg')) {
  seg.addEventListener('click', e => {
    const b = e.target.closest('button'); if (!b) return;
    settings[seg.dataset.set] = b.dataset.v;
    saveSettings();
    if (qEl.value.trim()) evaluate();
  });
}
for (const sw of document.querySelectorAll('.sw')) {
  sw.addEventListener('click', () => {
    const k = sw.dataset.set;
    settings[k] = k === 'motion' ? (motionOn() ? 'off' : 'on') : !settings[k];
    if (k === 'history' && !settings.history) { history = []; store.set('history', history); histIdx = -1; recent = []; store.set('colors', recent); }
    saveSettings();
    if (qEl.value.trim() && !resEl.hidden) render();
    updateQuick(); postSize();
  });
}
const accList = $('#accList');
for (const hx of ACCENTS) {
  const b = document.createElement('button');
  b.type = 'button'; b.className = 'acc'; b.style.background = hx; b.dataset.v = hx; b.title = hx; b.setAttribute('aria-label', hx);
  b.addEventListener('click', () => { settings.accent = hx; saveSettings(); });
  accList.appendChild(b);
}
const accCustom = document.createElement('label');
accCustom.className = 'acc custom';
accCustom.innerHTML = '<input type="color">';
accList.appendChild(accCustom);
accCustom.firstChild.addEventListener('input', e => { settings.accent = e.target.value; saveSettings(); });
function syncSettingsUI() {
  for (const seg of document.querySelectorAll('.seg'))
    for (const b of seg.children) b.setAttribute('aria-pressed', String(settings[seg.dataset.set] === b.dataset.v));
  for (const sw of document.querySelectorAll('.sw')) {
    sw.setAttribute('aria-checked', String(sw.dataset.set === 'motion' ? motionOn() : !!settings[sw.dataset.set]));
    const label = sw.parentElement.querySelector('.set-k');
    if (label) sw.setAttribute('aria-label', label.textContent);
  }
  const custom = !ACCENTS.includes(settings.accent.toLowerCase());
  for (const b of accList.querySelectorAll('button.acc')) b.setAttribute('aria-pressed', String(b.dataset.v === settings.accent.toLowerCase()));
  accCustom.setAttribute('aria-pressed', String(custom));
  accCustom.title = t('customColor');
  accCustom.firstChild.value = settings.accent;
}
function buildHints() {
  const keys = (hostInfo.hotkey && isApp ? [[hostInfo.hotkey, lang === 'en' ? 'show / hide' : '出す / しまう']] : []).concat(t('keys'), ln.on ? t('lnKeys') : [], ln.paths ? t('lnPathKeys') : []);
  hintsEl.innerHTML = '<div class="dr-head"><span class="art s" aria-hidden="true">' + (artOn ? window.sprite('help', {}, 64) : '') + '</span><b>' + esc(t('secHelp')) + '</b></div><div class="hint-note">' + esc(t('hintNote')) + '</div>' + hintGroups().map(([cat, list]) =>
    '<div class="hint-group"><div class="hint-cat">' + esc(cat) + '</div>' +
    list.map(h => '<button type="button" class="chip">' + esc(h) + '</button>').join('') + '</div>').join('') +
    '<div class="hint-group hint-keys"><div class="hint-cat">' + esc(t('keysHead')) + '</div>' +
    keys.map(([k, v]) => '<span><kbd>' + esc(keyName(k)) + '</kbd>' + esc(v) + '</span>').join('') + '</div>';
}
function tryExample(text) {
  qEl.value = text;
  setDrawer('help', false); cmdDrawer = null;
  evaluate(); qEl.focus();
}
hintsEl.addEventListener('click', e => { const b = e.target.closest('.chip'); if (b) tryExample(b.textContent); });
// 入力例のミニ版: 各カテゴリの最初のひとつずつ
function buildQuick() {
  quickEl.innerHTML = '<span class="quick-head">' + esc(t('quickHead')) + '</span>' +
    hintGroups().slice(0, -1).map(([, list]) => '<button type="button" class="chip">' + esc(list[0]) + '</button>').join('') +
    '<button type="button" class="chip more" id="quickMore">' + esc(t('quickMore')) + '</button>';
}
quickEl.addEventListener('click', e => {
  const b = e.target.closest('.chip'); if (!b) return;
  if (b.id === 'quickMore') { cmdDrawer = null; setDrawer('help', true); return; }
  tryExample(b.textContent);
});

// ===================== データの書き出し・読み込み =====================
// アプリとブラウザで保存場所が別なので、行き来できるように文字 (JSON) でやりとりする
$('#exportBtn').addEventListener('click', async () => {
  const data = { app: 'toieba', v: 1, exportedAt: new Date().toISOString(), settings, bookmarks, todos };
  await copyText(JSON.stringify(data));
  toast(t('exported'));
});
$('#importBtn').addEventListener('click', () => {
  const box = $('#importBox');
  box.hidden = !box.hidden;
  if (!box.hidden) $('#importText').focus();
  postSize();
});
$('#importGo').addEventListener('click', () => {
  const ta = $('#importText');
  let d = null;
  try { d = JSON.parse(ta.value.trim()); } catch (e) {}
  if (!d || d.app !== 'toieba' || typeof d !== 'object') { toast(t('importBad')); return; }
  let n = 0;
  // ブックマークと ToDo は今あるものに足す (同じものは足さない)。設定は読み込んだほうにする
  if (Array.isArray(d.bookmarks)) {
    for (const b of d.bookmarks.slice().reverse()) {
      if (!b || typeof b.q !== 'string' || !b.q.trim() || bookmarks.some(x => x.q === b.q)) continue;
      bookmarks.unshift({ q: b.q, a: String(b.a == null ? '' : b.a), label: String(b.label || ''), id: typeof b.id === 'string' ? b.id : undefined });
      n++;
    }
    bookmarks.length = Math.min(bookmarks.length, BM_MAX);
    store.set('bookmarks', bookmarks);
  }
  if (Array.isArray(d.todos)) {
    for (const x of d.todos.slice().reverse()) {
      if (!x || typeof x.text !== 'string' || !x.text.trim() || todos.some(y => y.id === x.id || y.text === x.text)) continue;
      todos.unshift({ id: typeof x.id === 'string' ? x.id : 't' + Date.now() + Math.random().toString(36).slice(2, 7), text: x.text, done: !!x.done });
      n++;
    }
    saveTodos();
  }
  if (d.settings && typeof d.settings === 'object') Object.assign(settings, cleanSettings(Object.assign({}, settings, d.settings)));
  ta.value = ''; $('#importBox').hidden = true;
  saveSettings();
  toast(t('imported')(n), 3000);
  postSize();
});

// ===================== 入力 =====================
function remember(q) {
  q = q.trim(); if (!q || !settings.history) return;
  history = [q, ...history.filter(x => x !== q)].slice(0, 30);
  store.set('history', history);
  histIdx = -1;
}
qEl.addEventListener('input', () => { histIdx = -1; evaluate(); });
qEl.addEventListener('keydown', e => {
  if (e.isComposing || e.keyCode === 229) return;   // 日本語入力の変換中 (確定の Enter など) は何もしない
  if (e.key === 'Enter') {
    // 文章 (文字数カウント) のときの Shift+Enter は改行
    if (e.shiftKey && !cmdKey(e) && (!current || current.fallback || qEl.value.includes('\n'))) return;
    e.preventDefault();
    if (ln.sel >= 0 && !launchEl.hidden) openLaunch(ln.sel, cmdKey(e));
    else if (rowSel >= 0 && !e.shiftKey && !cmdKey(e)) copyRow();
    else onEnter(e.shiftKey || cmdKey(e));
    return;
  }
  if ((e.key === 'Delete' || (isMac() && e.key === 'Backspace')) && e.ctrlKey && ln.sel >= 0 && !launchEl.hidden && hideLaunch(ln.sel)) { e.preventDefault(); return; }
  // 入力中の ↑↓ は、まず答えの内訳、その下にアプリ・ファイルの候補があれば続けてそちらを選ぶ
  if ((e.key === 'ArrowUp' || e.key === 'ArrowDown') && qEl.value && histIdx < 0 && !qEl.value.includes('\n') && moveRow(e.key === 'ArrowDown' ? 1 : -1)) {
    e.preventDefault();
    return;
  }
  if ((e.key === 'ArrowUp' || e.key === 'ArrowDown') && qEl.value && histIdx < 0 && !launchEl.hidden && lnItems.length) {
    e.preventDefault();
    moveLaunch(e.key === 'ArrowDown' ? 1 : -1);
    return;
  }
  // 「path=」でフォルダを選んでいるとき、行の終わりで → を押すと、そのフォルダの中へ進む
  if (e.key === 'ArrowRight' && !e.shiftKey && !e.ctrlKey && !e.altKey && !e.metaKey && canInto(lnItems[ln.sel]) && qEl.selectionStart === qEl.value.length) {
    e.preventDefault();
    setQ('path=' + lnItems[ln.sel].fill);
    return;
  }
  // 候補が主役のときの Tab は、カードからほかの候補へ順に移る
  if (e.key === 'Tab' && !launchEl.hidden && ln.primary && lnItems.length > 1) {
    e.preventDefault();
    const n = lnItems.length;
    ln.sel = ((ln.sel < 0 ? 0 : ln.sel) + (e.shiftKey ? n - 1 : 1)) % n;
    moveLaunch(0);
    return;
  }
  if (e.key === 'Tab' && !e.shiftKey) {
    if (results.length > 1) { e.preventDefault(); promote((sel + 1) % results.length); }
    return;
  }
  // ↑↓ で前に使った入力を呼び戻す (空欄のとき、または呼び戻している最中)
  if ((e.key === 'ArrowUp' || e.key === 'ArrowDown') && history.length && (!qEl.value || histIdx >= 0)) {
    e.preventDefault();
    histIdx = Math.max(-1, Math.min(history.length - 1, histIdx + (e.key === 'ArrowUp' ? 1 : -1)));
    qEl.value = histIdx < 0 ? '' : history[histIdx];
    const keep = histIdx;
    evaluate();
    histIdx = keep;
  }
});
// Esc は手前のものから順にひとつずつ片づける: 引き出し → 打ちかけの1件 → 入力 → (アプリなら) 窓
function onEsc() {
  if (anyDrawerOpen() && !cmdDrawer) { for (const k of Object.keys(drawers)) setDrawer(k, false); qEl.focus(); return; }
  if (addPre && addRest()) { setQ(addPre); return; }   // 続けて足している途中なら、まず打ちかけの1件だけ消す
  if (qEl.value || !resEl.hidden || cmdDrawer) {
    qEl.value = ''; histIdx = -1;
    if (cmdDrawer) { setDrawer(cmdDrawer, false); cmdDrawer = null; }
    evaluate(); qEl.focus();
  } else if (isApp) hideApp();
}
// どこにフォーカスがあっても効くショートカット
document.addEventListener('keydown', e => {
  if (e.key === 'Escape' && !e.isComposing && e.keyCode !== 229) { e.preventDefault(); onEsc(); return; }
  if (!(e.ctrlKey || e.metaKey) || e.altKey || e.shiftKey || e.isComposing) return;
  const k = e.key.toLowerCase();
  if (k === 's') { e.preventDefault(); if (bookmarkable(current) && !ln.primary) toggleBookmark(); }
  else if (k === 'b') { e.preventDefault(); toggleBookmarks(); if (histWrap.hidden) qEl.focus(); }
  else if (k === ',') { e.preventDefault(); cmdDrawer = null; setDrawer('settings', settingsEl.hidden); }
});

// ===================== アプリ・ファイル検索 (アプリ版だけ) =====================
// 探して開くのは本体 (Search.cs)。ページは入力を送り、返ってきた候補を並べ、選ばれた候補の番号を返すだけ。
// 本体の hello に features: ['launch'] があるときだけ動く (古いアプリやブラウザでは何も出ない)。
const lnHead = $('#lnHead'), lnList = $('#lnList'), lnFoot = $('#lnFoot');
const ln = { on: false, paths: false, seq: 0, mode: null, host: [], sel: -1, primary: false, waiting: false, got: -1, state: '', hit: '' };
let lnItems = [], lnSeen = new Set();
// 「f 請求書」のように合図で始めたらファイルだけ。合図はアプリの設定で足せる (f・ファイル などはいつでも使える)
const FILE_WORDS = ['f', 'file', 'files', 'find', 'ファイル', 'ふぁいる'];
let filePrefixRe = null;
// 「path=C:\フォルダ 言葉」: 場所を決めて、その中だけ。どこまでが場所かは、本当にあるフォルダを見て本体が決める。
// 本体の hello に features: ['path'] があるときだけ (前の版のアプリでは、今までどおり)
const PATH_RE = /^[pｐ][aａ][tｔ][hｈ]\s*[=＝]\s*(.*)$/i;
function filePrefix() {
  const extra = hostInfo.launch && typeof hostInfo.launch.filePrefix === 'string' ? hostInfo.launch.filePrefix.trim() : '';
  const key = extra || '';
  if (!filePrefixRe || filePrefixRe.key !== key) {
    const words = (extra ? [extra] : []).concat(FILE_WORDS).map(w => w.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));
    filePrefixRe = { key, re: new RegExp('^(?:' + words.join('|') + ')[\\s:：]+(\\S.*)$', 'i') };
  }
  return filePrefixRe.re;
}
const TLDS = 'com|net|org|jp|io|dev|app|co|me|info|ai|gg|tv|xyz|edu|gov|uk|us|de|fr|cc|ly|so|sh|to|page|site|moe|tokyo';
const URL_RE = new RegExp('^(?:[a-z0-9-]+\\.)+(?:' + TLDS + ')(?::\\d+)?(?:[/?#]\\S*)?$', 'i');
function urlOf(s) {
  if (/\s/.test(s)) return null;
  if (/^https?:\/\/[^\s/]+\.\S*$/i.test(s)) return s;
  return URL_RE.test(s) ? 'https://' + s : null;
}
// 何を探すか。コマンド (todo・タイマー・設定など) のときは探さない
function launchQuery() {
  const raw = qEl.value.trim();
  if (!ln.on || !raw || raw.includes('\n')) return null;
  const p = ln.paths && raw.match(PATH_RE);
  if (p) return { q: p[1], files: 2, only: true, fallback: false, path: true };
  const m = raw.match(filePrefix());
  if (m) return { q: m[1].trim(), files: 2, only: true, fallback: false };
  const r = results[0];
  if (r && (r.action || r.panel || r.regen)) return null;
  const fallback = results.some(x => x.fallback || x.soft);   // 「e」「三百」のように計算もできる言葉は、候補が見つかれば候補が先
  return { q: raw, files: fallback && [...raw].length >= 2 ? 1 : 0, only: false, fallback };
}
// 描画の前に、候補が主役になるか (= 答えのカードをしまうか) を決めておく。
// 入力が「どれにも当てはまらない文字」なら、候補が届く前から主役のつもりでいる (打つたびにカードがちらつかないように)
function prepLaunch() {
  const prev = ln.mode;
  ln.mode = launchQuery();
  if (!prev || !prev.path) ln.state = ln.hit = '';
  if (!ln.mode) { ln.host = []; ln.primary = false; ln.waiting = false; }
  else if (ln.mode.only) ln.primary = true;
  else if (!ln.mode.fallback) ln.primary = false;
  else ln.primary = prev && prev.fallback ? ln.primary : true;
  drawLaunch(false);
}
let lnWatch = null;
function sendLaunch() {
  const seq = ++ln.seq;
  if (!ln.mode) return;
  ln.waiting = true;
  post(Object.assign({ type: 'search', q: ln.mode.q, seq, files: ln.mode.files }, ln.mode.path ? { path: true } : {}));
  clearTimeout(lnWatch);
  // 場所を決めた検索は、大きいフォルダや眠っているディスクだと時間がかかる。前の候補を消して「探しています」と出しておく
  if (ln.mode.path) { lnWatch = setTimeout(() => { if (ln.seq === seq && ln.waiting) gotLaunch(seq, [], { state: 'busy' }); }, 700); return; }
  // 本体から返事がなければ、あきらめて普通の表示にもどす
  lnWatch = setTimeout(() => { if (ln.seq === seq && ln.waiting) gotLaunch(seq, []); }, 1500);
}
const lnKey = x => x.kind + '|' + x.name + '|' + (x.sub || '');
function gotLaunch(seq, items, d) {
  if (seq !== ln.seq || !ln.mode) return;
  ln.waiting = false;
  // 同じ検索の続きが届いたとき、もう選び始めていたら、選んでいる候補を動かさない
  const at = ln.sel, kept = ln.mode.path && ln.got === seq && at > 0 ? lnItems[at] : null;
  ln.got = seq;
  ln.host = items.filter(x => x && typeof x.id === 'string' && typeof x.name === 'string');
  ln.state = ln.mode.path && d && typeof d.state === 'string' ? d.state : '';
  ln.hit = d && typeof d.hit === 'string' ? d.hit : '';
  if (kept && !ln.host.some(x => lnKey(x) === lnKey(kept))) ln.host.splice(at, 0, kept);
  const was = ln.primary;
  ln.primary = ln.mode.only || (ln.mode.fallback && (ln.host.length > 0 || !!urlOf(ln.mode.q)));
  drawLaunch(true);
  if (kept) { ln.sel = lnItems.findIndex(x => lnKey(x) === lnKey(kept)); moveLaunch(0); }
  if (was !== ln.primary) render();   // 答えのカードを出す / しまう
  else postSize();
}
function drawLaunch(fresh) {
  const m = ln.mode;
  const items = m ? ln.host.slice() : [];
  if (m && !m.only && m.fallback) {
    const u = urlOf(m.q);
    if (u) items.unshift({ id: 'url', kind: 'url', name: u.replace(/^https?:\/\//i, ''), sub: t('lnOpenUrl'), url: u, local: true });
    if (!(hostInfo.launch && hostInfo.launch.web === false) && [...m.q].length >= 2 && !/^(?:[a-z]:|\\\\|%|~)/i.test(m.q)) items.push({ id: 'web', kind: 'web', name: t('lnWeb')(m.q, ENGINES[settings.web][0]), sub: '', url: ENGINES[settings.web][1] + encodeURIComponent(m.q), local: true });
  }
  // 候補が主役のときも、いつもの答え (文字数など) は候補の下に小さなカードで残す。↓ でそこまで選べる
  const a = results[0];
  if (m && ln.primary && !m.only && a && a.big !== '' && a.big != null && !a.action && !a.panel) items.push({ id: 'answer', kind: 'answer', answer: true });
  // 「ウェブで検索」だけなら、届くまでは出さない (打つたびに出たり消えたりしないように)
  if (ln.waiting && !ln.host.length && !ln.primary) items.length = 0;
  lnItems = items;
  if (fresh || ln.sel >= items.length) ln.sel = ln.primary && items.length ? 0 : -1;
  const show = !!m && (items.length > 0 || (m.path ? !!ln.state : m.only)) && !(ln.waiting && !items.length);
  launchEl.hidden = !show;
  if (!show) { lnList.innerHTML = ''; lnSeen = new Set(); return; }
  // 前の描画になかった候補だけ、出てくる動きをつける
  const seen = new Set(); let fresh_n = 0;
  const enter = items.map(x => { const k = x.kind + '|' + x.name; seen.add(k); return lnSeen.has(k) ? -1 : fresh_n++; });
  lnSeen = seen;
  // いちばん合う候補は答えと同じ大きなカードで、ほかは下に小さな丸いボタンで並べる。
  // 答えが主役のとき (候補がおまけのとき) は、丸いボタンだけ
  const cardOn = ln.primary || m.only, hit = m.path ? ln.hit : m.q;
  lnHead.textContent = cardOn ? '' : t('lnHead');
  const vis = items.map((x, i) => ({ x, i })).filter(o => !o.x.answer);
  const top = cardOn ? vis[0] : null, rest = cardOn ? vis.slice(1) : vis;
  const icon = x => '<span class="ln-icon' + (!isPng(x.icon) && artOn ? ' px' : '') + '">' + (isPng(x.icon) ? '<img alt="" src="' + x.icon + '">' : artOn ? artHtml({ kind: x.kind }, 32) : glyph(x.kind)) + '</span>';
  const attrs = (o, c) => ' class="ln-item ' + c + (o.i === ln.sel ? ' sel' : '') + (enter[o.i] >= 0 ? ' in" style="--d:' + Math.min(enter[o.i], 8) : '') +
    '" role="option" aria-selected="' + (o.i === ln.sel) + '" data-i="' + o.i + '"';
  let h = '';
  if (top) {
    const x = top.x, kind = t('lnKind')[x.kind] || '';
    h += '<li' + attrs(top, 'ln-card') + '>' + cardArt(x) +
      '<span class="ln-text"><span class="ln-label">' + esc(kind) + '</span><span class="ln-name">' + mark(x.name, hit) + '</span>' +
      (x.kind === 'file' && isPng(x.icon) ? '<img class="ln-type" alt="" src="' + x.icon + '">' : '') + (x.sub && x.kind !== 'app' && x.sub !== kind ? '<span class="ln-sub"><bdi>' + esc(x.sub) + '</bdi></span>' : '') + '</span>' +
      '<span class="hint">' + esc(t('hint')(t('kOpen'))) + '</span></li>';
  }
  if (rest.length) {
    h += '<li class="ln-more">' + (top ? '<span class="ln-hd">' + esc(t('lnMore')) + '</span>' : '') +
      rest.map(o => '<span' + attrs(o, 'ln-chip') + ' title="' + esc(o.x.sub || '') + '">' + icon(o.x) + '<span class="ln-name">' + mark(o.x.name, hit) + '</span></span>').join('') +
      '</li><li class="ln-path"></li>';
  }
  const note = m.path && !ln.waiting && t('lnPath')[ln.state === 'home' && hostInfo.os ? 'homeUnix' : ln.state] || '';
  lnList.innerHTML = h ? h + (note ? '<li class="ln-note">' + esc(note) + '</li>' : '') : '<li class="hist-empty">' + esc(ln.waiting ? '…' : note || t('lnNone')) + '</li>';
  showPath();
  markAnswer();
  drawLaunchKeys();
}
// 答えのカードを、候補が主役のときは候補の下へ、ふだんは上へ置く。小さくするかもここで
// 小さなボタンを選んでいるときは、その場所 (ファイルのパスなど) をボタンの下に出す
function showPath() {
  const el = lnList.querySelector('.ln-path'); if (!el) return;
  const x = lnItems[ln.sel];
  const on = !!(x && !x.answer && x.sub && lnList.querySelector('.ln-chip[data-i="' + ln.sel + '"]'));
  el.hidden = !on;
  el.innerHTML = on ? '<bdi>' + esc(x.sub) + '</bdi>' : '';
}
function placeLaunch() {
  const compact = ln.primary && !!ln.mode && !ln.mode.only;
  resEl.classList.toggle('compact', compact);
  if (ln.mode && ln.mode.only) resEl.hidden = true;   // 「f 〜」はファイルだけ
  if (compact) { if (resEl.previousElementSibling !== launchEl) wrap.insertBefore(launchEl, resEl); }
  else if (launchEl.previousElementSibling !== resEl) wrap.insertBefore(resEl, launchEl);
  markAnswer();
}
function markAnswer() {
  const x = lnItems[ln.sel];
  resEl.classList.toggle('pick', !!(x && x.answer) && resEl.classList.contains('compact'));
}
function drawLaunchKeys() {
  const x = lnItems[ln.sel], keys = [];
  const kb = (k, label) => keys.push('<span><kbd>' + keyName(k) + '</kbd>' + esc(label) + '</span>');
  if (x && x.answer) { kb('Enter', current ? enterVerb(current) : t('kCopy')); if (!current || current.fallback) kb('Shift+Enter', t('kNewline')); }
  else if (x) { if (!ln.primary || ln.sel > 0) kb('Enter', t('kOpen')); if (x.reveal) kb('Ctrl+Enter', t('kReveal')); if (canInto(x)) kb('→', t('kInto')); if (canHide(x)) kb('Ctrl+Del', t('kHide')); }
  if (lnItems.length > 1 && ln.primary) kb('Tab', t('kNext'));
  else if (lnItems.length > 1 || !x) kb('↑ ↓', t('kPick'));
  lnFoot.innerHTML = keys.join('');
}
// → で中へ進めるフォルダか (もうそのフォルダの中を見ているときは出さない)
const canInto = x => !!x && !!ln.mode && !!ln.mode.path && !launchEl.hidden && typeof x.fill === 'string' && x.fill !== '' && x.fill !== ln.mode.q;
const isPng = s => typeof s === 'string' && /^data:image\/png;base64,[A-Za-z0-9+/=]+$/.test(s);
// 絵の元の大きさ (PNG の頭に書いてある幅)。小さい絵しか持っていないアプリや前の版の本体 (32px) では、引きのばさない
const pngW = s => { try { const b = atob(s.slice(22, 54)); return (b.charCodeAt(18) << 8) + b.charCodeAt(19); } catch (e) { return 0; } };
// いちばん合う候補の絵。アプリは本物のアイコンを大きく (小さい絵しかなければ皿にのせる)、ほかは種類の絵
function cardArt(x) {
  if (!artOn) return '<span class="ln-icon">' + glyph(x.kind) + '</span>';
  const real = x.kind === 'app' && isPng(x.icon);
  const big = real && pngW(x.icon) >= 64;
  return '<span class="art' + (big ? ' big' : '') + '" aria-hidden="true">' + (big ? '' : real ? window.sprite('plate', {}, 64) : artHtml({ kind: x.kind }, 64)) + (real ? '<img alt="" src="' + x.icon + '">' : '') + '</span>';
}
// 打った文字と一致したところを強調する
function mark(name, q) {
  const i = name.toLowerCase().indexOf(q.toLowerCase());
  if (i < 0 || !q || name.toLowerCase().length !== name.length) return esc(name);
  return esc(name.slice(0, i)) + '<mark>' + esc(name.slice(i, i + q.length)) + '</mark>' + esc(name.slice(i + q.length));
}
const GLYPHS = {
  app: '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
  setting: '<circle cx="12" cy="12" r="3"/><path d="M12 2v3M12 19v3M4.9 4.9l2.1 2.1M17 17l2.1 2.1M2 12h3M19 12h3M4.9 19.1L7 17M17 7l2.1-2.1"/>',
  folder: '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
  file: '<path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z"/><path d="M14 3v5h5"/>',
  system: '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
  url: '<path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1"/><path d="M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1"/>',
  web: '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
  answer: '<path d="M5 9h14M5 15h14"/>',
};
function glyph(kind) {
  return '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">' + (GLYPHS[kind] || GLYPHS.file) + '</svg>';
}
function moveLaunch(d) {
  const n = lnItems.length; if (!n) return;
  // 答えのカードが出ているときは、いちばん上からさらに ↑ で候補を外れる
  const min = ln.primary ? 0 : -1;
  ln.sel = Math.max(min, Math.min(n - 1, ln.sel + d));
  for (const li of lnList.querySelectorAll('.ln-item')) {
    const on = +li.dataset.i === ln.sel;
    li.classList.toggle('sel', on); li.setAttribute('aria-selected', String(on));
    if (on) li.scrollIntoView({ block: 'nearest' });
  }
  showPath();
  markAnswer();
  drawLaunchKeys();
  if (ln.sel >= 0) rowSel = -1;
  markRow();
  postSize();
}
function openLaunch(i, reveal) {
  const x = lnItems[i]; if (!x) return;
  if (x.answer) { copyPrimary().then(() => { if (isApp && settings.closeOnCopy) setTimeout(hideApp, 160); }); return; }
  remember(qEl.value);
  if (x.local) { window.open(x.url, '_blank'); hideApp(); return; }   // 本体が普段のブラウザで開く
  post({ type: 'launch', id: x.id, reveal: !!reveal && !!x.reveal });
}
// Ctrl+Delete: この候補を次から出さない (アプリの設定画面で戻せる)
const canHide = x => !!x && !x.local && !x.answer && !!(hostInfo.launch && hostInfo.launch.hide);
function hideLaunch(i) {
  const x = lnItems[i]; if (!canHide(x)) return false;
  post({ type: 'hideFound', id: x.id });
  ln.host = ln.host.filter(y => y !== x);
  drawLaunch(false);
  if (ln.sel >= lnItems.length) ln.sel = lnItems.length - 1;
  moveLaunch(0);
  toast(t('lnHidden')(x.name), 2600);
  postSize();
  return true;
}
lnList.addEventListener('click', e => {
  const li = e.target.closest('.ln-item'); if (!li) return;
  openLaunch(+li.dataset.i, e.shiftKey || cmdKey(e));
});

// ===================== アプリ版との橋渡し =====================
// ページ → 本体: ready / size / hide / copy / timers / theme / quit / appSettings / search / launch
// 本体 → ページ: hello { hotkey, version, features } / shown / found / launchFailed
function post(msg) { if (host) { try { host.postMessage(msg); } catch (e) {} } }
let lastHeight = -1, sizing = false;
// 描き直しは1回の操作で何か所にも及ぶので、全部終わったあと (画面に出る前) に1度だけ高さを合わせる
function postSize() {
  if (sizing) return;
  sizing = true;
  queueMicrotask(() => { sizing = false; settle(); postHeight(); });
}
function postHeight() {
  if (!isApp) return;
  const h = Math.ceil(wrap.getBoundingClientRect().height);
  // ウィンドウは画面の 74% までしか伸びないので、それを超えるときだけスクロールを許す。
  // 動いている途中は、動き終わったあとの高さで決める (スクロールバーが途中で出ると中身がずれる)
  let end = h;
  for (const el of glides.keys()) end += boxH.get(el) - el.getBoundingClientRect().height;
  root.classList.toggle('tall', end > screen.availHeight * 0.74 - 2);
  if (h === lastHeight) return;
  lastHeight = h;
  post({ type: 'size', height: h });
}
function postTheme() {
  if (!host) return;
  const cs = getComputedStyle(root);
  post({ type: 'theme', bg: cs.getPropertyValue('--card').trim(), border: cs.getPropertyValue('--line').trim(), dark: root.dataset.theme === 'dark', motion: motionOn(), accent: settings.accent, round: +cs.getPropertyValue('--rad') });
}
function postTimers() {
  post({ type: 'timers', timers: timers.filter(x => !x.notified).map(x => ({ id: x.id, label: x.label, endAt: x.endAt })) });
}
function hideApp() { post({ type: 'hide' }); }
if (host) {
  host.addEventListener('message', e => {
    const d = e.data || {};
    if (d.type === 'hello') {
      hostInfo = d;
      const on = Array.isArray(d.features) && d.features.includes('launch');
      ln.paths = on && d.features.includes('path');
      if (on !== ln.on || ln.on) { ln.on = on; if (qEl.value.trim()) evaluate(); }   // 設定 (候補に出すもの) が変わったときも出し直す
      applyI18n();
    }
    if (d.type === 'found') gotLaunch(d.seq, Array.isArray(d.items) ? d.items : [], d);
    if (d.type === 'openSettings') { cmdDrawer = null; setDrawer('settings', true); }   // アプリの設定画面の「見た目と言語」から
    if (d.type === 'copyFailed') toast(t('copyFailed'), 4000);
    if (d.type === 'launchFailed') toast(t('lnFailed')(String(d.name || '')), 4000);
    if (d.type === 'shown') {
      if (current && !current.regen && !current.panel) evaluate();   // 日付や時刻を出し直す
      qEl.focus(); qEl.select();
      rest(); lastHeight = -1; postHeight();   // 隠れている間に止まっていた動きは終わらせて、正しい高さで出す
      move(wrap, [{ transform: 'translateY(-7px)' }, { transform: 'none' }], 200);
    }
  });
}
if ('ResizeObserver' in window) new ResizeObserver(() => {
  if (!glides.size && !sizing) rest();   // フォントの読み込みや画面の向きで変わった高さは、動かさずに覚え直す
  postHeight();
}).observe(wrap);

// ===================== 起動 =====================
applySettings();
renderBookmarks();
tickTimers();
postTimers();
post({ type: 'ready' });
// …/toieba/?q=5km のように、入力を URL で渡せる (リンクで共有する用)
const initialQ = new URLSearchParams(location.search).get('q');
if (initialQ) { qEl.value = initialQ; evaluate(); }
fitQ();
if (document.fonts && document.fonts.ready) {   // 文字の形が読み込まれると高さが変わる (あとから選んだフォントも)
  document.fonts.ready.then(fitQ);
  if (document.fonts.addEventListener) document.fonts.addEventListener('loadingdone', () => { fitQ(); postSize(); });
}
let lastW = innerWidth;
addEventListener('resize', () => { if (innerWidth !== lastW) { lastW = innerWidth; fitQ(); } });   // アプリの窓は高さだけが何度も変わる
postSize();
if (root.classList.contains('boot')) setTimeout(() => root.classList.remove('boot'), 600);
qEl.focus();
// オフラインでも開けるように (アプリ版をネットなしで使うときのため)
if ('serviceWorker' in navigator && location.protocol === 'https:') navigator.serviceWorker.register('sw.js').catch(() => {});
})();
