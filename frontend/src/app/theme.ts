import { esES } from '@mui/material/locale'
import { createTheme } from '@mui/material/styles'

// Textos de MUI en español. DataGrid y DatePickers reciben su locale en sus propios
// componentes, así esas librerías solo se descargan en las pantallas que las usan.
export const theme = createTheme(
  {
    palette: {
      primary: { main: '#1d4ed8' },
      secondary: { main: '#0f766e' },
      background: { default: '#f4f6fb' },
    },
    shape: { borderRadius: 10 },
    typography: {
      fontFamily: 'system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif',
      h4: { fontWeight: 700 },
      h5: { fontWeight: 700 },
      h6: { fontWeight: 600 },
    },
    components: {
      MuiButton: {
        defaultProps: { disableElevation: true },
        styleOverrides: { root: { textTransform: 'none', fontWeight: 600 } },
      },
      MuiToggleButton: { styleOverrides: { root: { textTransform: 'none', fontWeight: 600 } } },
      MuiCard: { defaultProps: { variant: 'outlined' } },
      MuiTextField: { defaultProps: { fullWidth: true } },
    },
  },
  esES,
)
