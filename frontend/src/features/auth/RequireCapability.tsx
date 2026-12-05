import Button from '@mui/material/Button'
import { Link, Outlet } from 'react-router'
import StatusScreen from '../../components/StatusScreen'
import type { Capability } from './permissions'
import { useCan } from './useAuth'

/** Guarda de rutas por capacidad (p. ej. Usuarios solo para manageUsers). */
export default function RequireCapability({ capability }: { capability: Capability }) {
  const can = useCan()

  if (can(capability)) return <Outlet />

  return (
    <StatusScreen
      title="Sin permisos"
      message="Tu rol no tiene acceso a esta sección."
      action={
        <Button component={Link} to="/" variant="contained">
          Ir al inicio
        </Button>
      }
    />
  )
}
