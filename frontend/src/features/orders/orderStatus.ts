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

/** Mismos colores en hexadecimal, para los gráficos. */
export const orderStatusChartColor: Record<OrderStatus, string> = {
  Draft: '#94a3b8',
  Confirmed: '#0288d1',
  Shipped: '#ed6c02',
  Delivered: '#2e7d32',
  Cancelled: '#d32f2f',
}
