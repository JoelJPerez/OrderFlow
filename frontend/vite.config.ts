import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Puerto fijo: la política CORS de la API en Development permite exactamente este origen
    port: 5173,
    strictPort: true,
  },
})
