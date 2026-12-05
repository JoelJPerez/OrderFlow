import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'
import type { ReactNode } from 'react'

interface Props {
  title: string
  message?: string
  action?: ReactNode
}

/** Pantalla de estado (no encontrado, sin permisos, error) con una acción opcional. */
export default function StatusScreen({ title, message, action }: Props) {
  return (
    <Box sx={{ py: 10, px: 2, display: 'grid', justifyItems: 'center', textAlign: 'center', gap: 1 }}>
      <Typography variant="h5" component="h1">
        {title}
      </Typography>
      {message && (
        <Typography color="text.secondary" sx={{ maxWidth: 480 }}>
          {message}
        </Typography>
      )}
      {action && <Box sx={{ mt: 2 }}>{action}</Box>}
    </Box>
  )
}
