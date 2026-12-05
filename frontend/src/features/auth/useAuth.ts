import { useCallback } from 'react'
import { useAppSelector } from '../../app/hooks'
import { useMeQuery } from './authApi'
import { selectToken } from './authSlice'
import { hasCapability, type Capability } from './permissions'

/** Usuario de la sesión. Varios componentes lo piden y RTK Query hace una sola petición. */
export function useCurrentUser() {
  const token = useAppSelector(selectToken)
  const { data: user } = useMeQuery(undefined, { skip: !token })
  return user
}

/** can('manageOrders') → ¿el rol del usuario tiene esa capacidad? */
export function useCan() {
  const role = useCurrentUser()?.role
  return useCallback((capability: Capability) => hasCapability(role, capability), [role])
}
