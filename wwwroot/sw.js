// Basic Service Worker
self.addEventListener('install', (e) => {
    self.skipWaiting();
});

self.addEventListener('activate', (e) => {
    return self.clients.claim();
});

self.addEventListener('fetch', (e) => {
    // For the stream, always fetch from network
    if (e.request.url.includes('/stream')) {
        e.respondWith(fetch(e.request));
        return;
    }
    
    // For other assets, try cache then network
    e.respondWith(
        caches.match(e.request).then(response => {
            return response || fetch(e.request);
        })
    );
});
