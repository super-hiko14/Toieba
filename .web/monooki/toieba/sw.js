// トイエバ: オフラインでも開けるようにするだけの Service Worker。
// いつもネットワークを先に見にいき (= 更新はすぐ反映)、つながらないときだけ保存してある版を返す。
const CACHE = 'toieba-v13';
const FILES = ['./', 'style.css', 'engine.js', 'art.js', 'app.js', 'manifest.webmanifest', 'icon-192.png'];
// ?q=… や ?app=1 が付いていても同じページなので、ひとつにまとめて保存する (入力した内容をキャッシュに残さない)
const keyOf = req => { const u = new URL(req.url); u.search = ''; return u.href; };

self.addEventListener('install', e => {
  e.waitUntil(caches.open(CACHE).then(c => c.addAll(FILES)).then(() => self.skipWaiting()));
});
self.addEventListener('activate', e => {
  e.waitUntil(caches.keys().then(keys => Promise.all(keys.filter(k => k !== CACHE).map(k => caches.delete(k)))).then(() => self.clients.claim()));
});
self.addEventListener('fetch', e => {
  const req = e.request;
  if (req.method !== 'GET' || new URL(req.url).origin !== location.origin) return;
  e.respondWith(
    fetch(req).then(res => {
      if (res.ok) { const copy = res.clone(); caches.open(CACHE).then(c => c.put(keyOf(req), copy)); }
      return res;
    }).catch(() => caches.match(keyOf(req)).then(hit => hit || Response.error()))
  );
});
