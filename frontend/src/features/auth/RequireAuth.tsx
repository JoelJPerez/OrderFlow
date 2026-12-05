import Button from '@mui/material/Button'
import { Navigate, Outlet, useLocation } from 'react-router'
import { useAppSelector } from '../../app/hooks'
import { toApiError } from '../../api/problemDetails'
import LoadingScreen from '../../components/LoadingScreen'
import StatusScreen from '../../components/StatusScreen'
import { useMeQuery } from './authApi'
import { selectLoggedOut, selectToken } from './authSlice'

/**
 * Guarda de las rutas privadas. Sin token → login (recordando a dónde se quería ir).
 * Con token → GET /api/auth/me valida la sesión y trae el perfil antes de mostrar la app.
 */
export default function RequireAuth() {
  const location = useLocation()
  const token = useAppSelector(selectToken)
  const loggedOut = useAppSelector(selectLoggedOut)
  const { data: user, error, refetch } = useMeQuery(undefined, { skip: !token })

  // Tras un logout explícito no se recuerda la página: el próximo usuario puede tener otro rol
  if (!token) return <Navigate to="/login" replace state={loggedOut ? undefined : { from: location }} />
  if (user) return <Outlet />

  // Un 401 ya cerró la sesión en baseApi: el próximo render redirige al login
  const apiError = error ? toApiError(error) : null
  if (apiError && apiError.status !== 401) {
    return (
      <StatusScreen
        title="No se pudo cargar tu sesión"
        message={apiError.message}
        action={
          <Button variant="contained" onClick={() => refetch()}>
            Reintentar
          </Button>
        }
      />
    )
  }

  return <LoadingScreen fullScreen message="Cargando tu sesión…" />
}
