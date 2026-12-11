// Uygulamanın arka plan görevlisi (service worker).
// Site sunucuya bağlı çalıştığı için yalnızca bağlantı yokken gösterilecek sayfayı önbellekte tutar.
const ONBELLEK = 'anahtar-v1';
const CEVRIMDISI = '/cevrimdisi.html';

self.addEventListener('install', e => {
    e.waitUntil(caches.open(ONBELLEK).then(c => c.addAll([CEVRIMDISI, '/ikonlar/ikon-192.png'])));
    self.skipWaiting();
});

self.addEventListener('activate', e => {
    e.waitUntil(caches.keys().then(adlar => Promise.all(adlar.filter(a => a !== ONBELLEK).map(a => caches.delete(a)))));
    self.clients.claim();
});

self.addEventListener('fetch', e => {
    if (e.request.mode !== 'navigate') return;   // sayfa dışındaki isteklere karışma
    e.respondWith(fetch(e.request).catch(() => caches.match(CEVRIMDISI)));
});
