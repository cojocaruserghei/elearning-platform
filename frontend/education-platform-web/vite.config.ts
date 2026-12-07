/// <reference types="vitest/config" />
import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import tailwindcss from '@tailwindcss/vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  // 013 research R6: egress (in Docker) loads the layout page through host.docker.internal.
  server: {
    // 013: egress loads the layout page through host.docker.internal, which Docker Desktop forwards to the
    // host's IPv4 loopback. Node binds "localhost" to ::1 only, so bind 127.0.0.1 explicitly.
    host: '127.0.0.1',
    allowedHosts: ['host.docker.internal'],
    // The API on the same origin as the page, so the refresh cookie and SignalR need no CORS and work the
    // same on localhost and through the local-network HTTPS proxy (docs/local-network.md).
    proxy: {
      '/api': { target: 'http://127.0.0.1:5253' },
      '/hubs': { target: 'http://127.0.0.1:5253', ws: true },
    },
  },
  build: {
    rollupOptions: {
      input: {
        main: fileURLToPath(new URL('./index.html', import.meta.url)),
        // 013: the page egress records, built to /recording-layout.html.
        'recording-layout': fileURLToPath(new URL('./recording-layout.html', import.meta.url)),
      },
    },
  },
  test: {
    // 007 research R11: logic and component tests in a browser-like DOM.
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    // Session times are tested in a fixed zone, so results don't depend on the machine (R7).
    env: { TZ: 'Europe/Chisinau' },
  },
})
