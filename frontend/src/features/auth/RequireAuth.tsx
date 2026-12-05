import Button from '@mui/material/Button'
import { Navigate, Outlet, useLocation } from 'react-router'
import { useAppSelector } from '../../app/hooks'
import { toApiError } from '../../api/problemDetails'
import LoadingScreen from '../../components/LoadingScreen'
import StatusScreen from '../../components/StatusScreen'
import { useMeQuery } from './authApi'
import { selectToken } from './authSlice'

/**
 * Guarda de las rutas privadas. Sin token → login (recordando a dónde se quería ir).
 * Con token → GET /api/auth/me valida la sesión y trae el perfil antes de mostrar la app.
 */
export default function RequireAuth() {
  const location = useLocation()
  const token = useAppSelector(selectToken)
  const { data: user, error, refetch } = useMeQuery(undefined, { skip: !token })

  if (!token) return <Navigate to="/login" replace state={{ from: location }} />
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
