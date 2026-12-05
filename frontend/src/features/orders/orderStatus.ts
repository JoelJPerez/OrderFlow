export type OrderStatus = 'Draft' | 'Confirmed' | 'Shipped' | 'Delivered' | 'Cancelled'

export const ORDER_STATUSES: readonly OrderStatus[] = ['Draft', 'Confirmed', 'Shipped', 'Delivered', 'Cancelled']

export const orderStatusLabel: Record<OrderStatus, string> = {
  Draft: 'Borrador',
  Confirmed: 'Confirmado',
  Shipped: 'Despachado',
  Delivered: 'Entregado',
  Cancelled: 'Cancelado',
}

/** Color de los chips de MUI. */
export const orderStatusColor: Record<OrderStatus, 'default' | 'info' | 'warning' | 'success' | 'error'> = {
  Draft: 'default',
  Confirmed: 'info',
  Shipped: 'warning',
  Delivered: 'success',
  Cancelled: 'error',
}

export function isOrderStatus(value: string | null): value is OrderStatus {
  return value !== null && (ORDER_STATUSES as readonly string[]).includes(value)
}

export type OrderAction = 'confirm' | 'ship' | 'deliver' | 'cancel'

/**
 * Botón de cada estado destino. Qué transiciones se ofrecen lo decide la API
 * (allowedTransitions); la UI solo traduce cada destino a su endpoint y su texto.
 */
export const transitionActions: Partial<
  Record<OrderStatus, { action: OrderAction; label: string; color: 'primary' | 'success' | 'error' }>
> = {
  Confirmed: { action: 'confirm', label: 'Confirmar pedido', color: 'primary' },
  Shipped: { action: 'ship', label: 'Despachar', color: 'primary' },
  Delivered: { action: 'deliver', label: 'Marcar como entregado', color: 'success' },
  Cancelled: { action: 'cancel', label: 'Cancelar pedido', color: 'error' },
}

/** Mismos colores en hexadecimal, para los gráficos. */
export const orderStatusChartColor: Record<OrderStatus, string> = {
  Draft: '#94a3b8',
  Confirmed: '#0288d1',
  Shipped: '#ed6c02',
  Delivered: '#2e7d32',
  Cancelled: '#d32f2f',
}
