import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import type { FormError } from '../lib/useServerErrors'

/** Alerta general de un formulario: 409, 422 o errores 400 que no corresponden a un campo. */
export default function FormErrorAlert({ error }: { error: FormError | null }) {
  if (!error) return null

  return (
    <Alert severity="error">
      {error.message}
      {error.details.length > 0 && (
        <Box component="ul" sx={{ m: 0, mt: 0.5, pl: 2 }}>
          {error.details.map((detail) => (
            <li key={detail}>{detail}</li>
          ))}
        </Box>
      )}
    </Alert>
  )
}
