import Button from '@mui/material/Button'
import { isRouteErrorResponse, useRouteError } from 'react-router'
import StatusScreen from './StatusScreen'

/** errorElement del router: un error al renderizar una pantalla no deja la app en blanco. */
export default function RouteErrorPage() {
  const error = useRouteError()
  const notFound = isRouteErrorResponse(error) && error.status === 404

  return (
    <StatusScreen
      title={notFound ? 'Página no encontrada' : 'Algo salió mal'}
      message={
        notFound
          ? 'La dirección no corresponde a ninguna pantalla de OrderFlow.'
          : 'Ocurrió un error inesperado al mostrar esta pantalla. Recarga la página e intenta de nuevo.'
      }
      action={
        <Button variant="contained" onClick={() => window.location.assign('/')}>
          Volver al inicio
        </Button>
      }
    />
  )
}
