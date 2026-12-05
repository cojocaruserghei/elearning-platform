/// <reference types="vitest/config" />
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import tailwindcss from '@tailwindcss/vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  test: {
    // 007 research R11: logic and component tests in a browser-like DOM.
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    // Session times are tested in a fixed zone, so results don't depend on the machine (R7).
    env: { TZ: 'Europe/Chisinau' },
  },
})
