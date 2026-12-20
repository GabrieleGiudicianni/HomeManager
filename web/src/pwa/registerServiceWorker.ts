/**
 * Registers the app-shell service worker in production builds only. The worker
 * shows the cached shell instantly while the API wakes up after a cold start,
 * and keeps the API requests live.
 */
export function registerServiceWorker(): void {
  if (!import.meta.env.PROD || !('serviceWorker' in navigator)) {
    return
  }

  window.addEventListener('load', () => {
    navigator.serviceWorker.register('/sw.js').catch((error: unknown) => {
      console.warn('Service worker registration failed:', error)
    })
  })
}
