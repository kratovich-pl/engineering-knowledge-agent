import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The chat API has no authentication and no CORS: the browser reaches it only through this proxy, on localhost.
export default defineConfig({
  plugins: [react()],
  server: {
    host: 'localhost',
    proxy: {
      '/api': { target: process.env.CHAT_API_URL ?? 'http://localhost:5233', changeOrigin: true },
    },
  },
})
