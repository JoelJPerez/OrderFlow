import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import CardHeader from '@mui/material/CardHeader'
import type { ReactNode } from 'react'
import { toApiError } from '../../api/problemDetails'

interface Props {
  title: string
  subheader?: ReactNode
  action?: ReactNode
  /** Error de la consulta de esta tarjeta: las demás siguen funcionando. */
  error?: unknown
  onRetry: () => void
  children: ReactNode
}

/** Tarjeta de un reporte: cada una carga y falla por su cuenta. */
export default function ReportCard({ title, subheader, action, error, onRetry, children }: Props) {
  return (
    <Card sx={{ height: '100%' }}>
      <CardHeader title={title} subheader={subheader} action={action} slotProps={{ title: { variant: 'h6' } }} />
      <CardContent sx={{ pt: 0 }}>
        {error ? (
          <Alert
            severity="error"
            action={
              <Button color="inherit" size="small" onClick={onRetry}>
                Reintentar
              </Button>
            }
          >
            {toApiError(error).message}
          </Alert>
        ) : (
          children
        )}
      </CardContent>
    </Card>
  )
}
