import type { UserRole } from './types'

export type Capability = 'manageCatalog' | 'manageInventory' | 'manageOrders' | 'manageUsers'

// Espejo de backend/OrderFlow.API/Authorization/Policies.cs. La UI solo decide qué mostrar;
// la API vuelve a autorizar cada petición, así que ocultar un botón nunca es la seguridad.
const capabilitiesByRole: Record<UserRole, readonly Capability[]> = {
  Admin: ['manageCatalog', 'manageInventory', 'manageOrders', 'manageUsers'],
  Operator: ['manageInventory', 'manageOrders'],
  Viewer: [],
}

export function hasCapability(role: UserRole | undefined, capability: Capability): boolean {
  return role !== undefined && capabilitiesByRole[role].includes(capability)
}

export const roleLabel: Record<UserRole, string> = {
  Admin: 'Administrador',
  Operator: 'Operador',
  Viewer: 'Solo lectura',
}
