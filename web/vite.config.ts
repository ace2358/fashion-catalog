import { fileURLToPath } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    // "@/lib/utils" -> "src/lib/utils" (same alias as in tsconfig.app.json)
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  // The API only allows this origin (Cors:AllowedOrigins), so fail instead of moving to another port.
  server: { port: 5173, strictPort: true },
})
