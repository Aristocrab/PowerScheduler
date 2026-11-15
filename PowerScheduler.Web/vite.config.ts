import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Aspire injects the WebApi address as services__webapi__https__0 (HTTPS only).
const apiTarget =
  process.env.services__webapi__https__0 ??
  process.env.services__webapi__http__0 ??
  'https://localhost:7000'

export default defineConfig({
  plugins: [react()],
  resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
  server: {
    port: Number(process.env.PORT) || 5173,
    // ngrok tunnels send their own host name, which Vite would otherwise refuse.
    allowedHosts: ['.ngrok-free.app', '.ngrok-free.dev', '.ngrok.app', '.ngrok.dev', '.ngrok.io'],
    proxy: {
      '/api': { target: apiTarget, changeOrigin: true, secure: false },
    },
  },
})
