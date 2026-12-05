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
  build: {
    rolldownOptions: {
      output: {
        // React y MUI en chunks propios: cambian poco y el navegador los conserva en caché
        // entre despliegues. MUI X (DataGrid, Charts, DatePickers) sigue en los chunks de las
        // pantallas que lo usan, así que no se descarga al abrir el login.
        codeSplitting: {
          groups: [
            {
              name: 'react',
              test: /node_modules[\\/](react|react-dom|scheduler|react-router|react-redux|@reduxjs|redux|immer|reselect)[\\/]/,
            },
            {
              name: 'mui',
              test: /node_modules[\\/](@mui[\\/](material|system|styled-engine|utils|private-theming|core-downloads-tracker)|@emotion|@popperjs|react-transition-group|notistack|stylis)[\\/]/,
            },
          ],
        },
      },
    },
  },
})
