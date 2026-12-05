import type { OrderStatus } from '../orders/orderStatus'

/** Ventas de un mes calendario (UTC). monthStart es el día 1 ("2026-12-01"). */
export interface SalesSummary {
  monthStart: string
  amount: number
  orderCount: number
  averageOrderValue: number
}

export interface OrderStatusStat {
  status: OrderStatus
  orderCount: number
  totalAmount: number
}

export interface DailySales {
  day: string
  amount: number
  orderCount: number
}

export interface LowStockProduct {
  id: string
  sku: string
  name: string
  quantityOnHand: number
  quantityReserved: number
  quantityAvailable: number
  reorderPoint: number
}

/** GET /api/dashboard */
export interface Dashboard {
  currentMonth: SalesSummary
  previousMonth: SalesSummary
  ordersByStatus: OrderStatusStat[]
  dailySales: DailySales[]
  lowStockCount: number
  lowStockProducts: LowStockProduct[]
}
