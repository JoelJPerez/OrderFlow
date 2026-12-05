import { esES as coreEsES } from '@mui/material/locale'
import { createTheme } from '@mui/material/styles'
import { esES as dataGridEsES } from '@mui/x-data-grid/locales'
import { esES as datePickersEsES } from '@mui/x-date-pickers/locales'

// Los locales de MUI, DataGrid y DatePickers van en el tema: toda la UI queda en español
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
      MuiCard: { defaultProps: { variant: 'outlined' } },
      MuiTextField: { defaultProps: { fullWidth: true } },
    },
  },
  coreEsES,
  dataGridEsES,
  datePickersEsES,
)
