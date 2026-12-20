// Service worker template copied to /sw.js at build time by the
// homemanager-service-worker plugin in vite.config.ts.
const CACHE_NAME = 'homemanager-shell-__CACHE_VERSION__';
const CACHE_PREFIX = 'homemanager-shell-';
const SHELL_URL = '/index.html';
const PRECACHE_URLS = __PRECACHE_URLS__;

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches
      .open(CACHE_NAME)
      .then((cache) => cache.addAll(PRECACHE_URLS)),
  );
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches
      .keys()
      .then((keys) =>
        Promise.all(
          keys
            .filter((key) => key.startsWith(CACHE_PREFIX) && key !== CACHE_NAME)
            .map((key) => caches.delete(key)),
        ),
      )
      .then(() => self.clients.claim()),
  );
});

self.addEventListener('fetch', (event) => {
  const request = event.request;

  if (request.method !== 'GET') {
    return;
  }

  const url = new URL(request.url);

  if (url.origin !== self.location.origin) {
    return;
  }

  // API responses are always live: never serve them from the shell cache.
  if (url.pathname.startsWith('/api/')) {
    return;
  }

  if (request.mode === 'navigate') {
    event.respondWith(
      caches.match(SHELL_URL).then((cachedShell) => {
        // Show the cached shell immediately (important during cold starts) and
        // refresh it in the background for the next visit.
        const networkShell = fetch(request)
          .then((response) => {
            const contentType = response.headers.get('content-type') || '';
            if (response.ok && contentType.includes('text/html')) {
              const copy = response.clone();
              void caches.open(CACHE_NAME).then((cache) => cache.put(SHELL_URL, copy));
            }
            return response;
          })
          .catch(() => cachedShell);

        return cachedShell || networkShell;
      }),
    );
    return;
  }

  event.respondWith(
    caches.match(request).then((cachedResponse) => {
      if (cachedResponse) {
        return cachedResponse;
      }

      return fetch(request).then((response) => {
        if (response.status === 200 && response.type === 'basic') {
          const copy = response.clone();
          void caches.open(CACHE_NAME).then((cache) => cache.put(request, copy));
        }
        return response;
      });
    }),
  );
});
