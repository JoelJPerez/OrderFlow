import type { OrderStatus } from './orderStatus'

/** OrderSummaryDto: fila del listado. */
export interface OrderSummary {
  id: string
  orderNumber: string
  customerName: string
  status: OrderStatus
  total: number
  itemCount: number
  createdAt: string
}

export interface OrderItem {
  productId: string
  sku: string
  productName: string
  quantity: number
  unitPrice: number
  lineTotal: number
}

/** OrderDto: detalle. allowedTransitions viene de la máquina de estados del dominio. */
export interface Order {
  id: string
  orderNumber: string
  customerName: string
  customerEmail: string | null
  status: OrderStatus
  total: number
  createdAt: string
  confirmedAt: string | null
  shippedAt: string | null
  deliveredAt: string | null
  cancelledAt: string | null
  cancellationReason: string | null
  createdByUserId: string
  createdByName: string | null
  items: OrderItem[]
  allowedTransitions: OrderStatus[]
}

export interface OrdersQuery {
  status?: OrderStatus
  search?: string
  /** Fechas inclusivas "YYYY-MM-DD" sobre la fecha de creación (UTC). */
  from?: string
  to?: string
  page: number
  pageSize: number
}

export interface CreateOrderRequest {
  customerName: string
  customerEmail: string | null
  lines: { productId: string; quantity: number }[]
}
