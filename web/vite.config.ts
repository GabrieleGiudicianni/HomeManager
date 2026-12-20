import { createHash } from 'node:crypto'
import { readdirSync, readFileSync, writeFileSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { fileURLToPath, URL } from 'node:url'

import basicSsl from '@vitejs/plugin-basic-ssl'
import { defineConfig, type Plugin } from 'vite'
import vue from '@vitejs/plugin-vue'
import vueDevTools from 'vite-plugin-vue-devtools'

// Generates /sw.js after the build with the versioned list of files to precache.
function serviceWorkerPlugin(): Plugin {
  let outDir = ''

  return {
    name: 'homemanager-service-worker',
    apply: 'build',
    configResolved(config) {
      outDir = resolve(config.root, config.build.outDir)
    },
    closeBundle() {
      const files: string[] = []

      const walk = (directory: string, prefix: string): void => {
        for (const entry of readdirSync(directory, { withFileTypes: true })) {
          const relativePath = prefix ? `${prefix}/${entry.name}` : entry.name

          if (entry.isDirectory()) {
            walk(join(directory, entry.name), relativePath)
          } else if (!entry.name.endsWith('.map') && relativePath !== 'sw.js') {
            files.push(`/${relativePath}`)
          }
        }
      }

      walk(outDir, '')
      files.sort()

      const hash = createHash('sha256')
      for (const file of files) {
        hash.update(file)
        hash.update(readFileSync(join(outDir, file)))
      }

      const template = readFileSync(
        fileURLToPath(new URL('./pwa/sw.js', import.meta.url)),
        'utf8',
      )
      const source = template
        .replaceAll('__CACHE_VERSION__', hash.digest('hex').slice(0, 12))
        .replace('__PRECACHE_URLS__', JSON.stringify(files))

      writeFileSync(join(outDir, 'sw.js'), source)
    },
  }
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    vue(),
    vueDevTools(),
    // Serve the dev server over HTTPS too, so passwords never travel in clear.
    basicSsl(),
    serviceWorkerPlugin(),
  ],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  server: {
    proxy: {
      '/api': {
        target: 'https://localhost:7261',
        changeOrigin: true,
        secure: false,
      },
    },
  },
})
