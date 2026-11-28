import { fileURLToPath } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    // "@/lib/utils" -> "src/lib/utils" (same alias as in tsconfig.app.json)
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  // The API only allows this origin (Cors:AllowedOrigins), so fail instead of moving to another port.
  server: { port: 5173, strictPort: true },
  test: {
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
    // Same origin as the jsdom page; MSW answers every request, no real API is called.
    env: { VITE_API_BASE_URL: 'http://localhost:3000' },
  },
})
