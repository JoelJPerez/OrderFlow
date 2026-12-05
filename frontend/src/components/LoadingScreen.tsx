import Box from '@mui/material/Box'
import CircularProgress from '@mui/material/CircularProgress'
import Typography from '@mui/material/Typography'

interface Props {
  message?: string
  /** Ocupa toda la ventana (antes de que exista el layout). */
  fullScreen?: boolean
}

export default function LoadingScreen({ message = 'Cargando…', fullScreen = false }: Props) {
  return (
    <Box sx={{ minHeight: fullScreen ? '100vh' : '50vh', display: 'grid', placeItems: 'center' }}>
      <Box sx={{ textAlign: 'center' }}>
        <CircularProgress />
        <Typography sx={{ mt: 2 }} color="text.secondary">
          {message}
        </Typography>
      </Box>
    </Box>
  )
}
