import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'

/** Logo y nombre de la app (el mismo ícono que el favicon). */
export default function Brand({ size = 32 }: { size?: number }) {
  return (
    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25 }}>
      <Box component="img" src="/favicon.svg" alt="" sx={{ width: size, height: size }} />
      <Typography variant="h6" component="span" sx={{ fontWeight: 700, letterSpacing: '-0.01em' }}>
        OrderFlow
      </Typography>
    </Box>
  )
}
