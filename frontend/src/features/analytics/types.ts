// Contratos de /api/analytics. Las fechas sin hora ("2026-12-04") son días UTC.

export type Granularity = 'Day' | 'Week' | 'Month'
export type TopProductsSort = 'Revenue' | 'Units'

export interface RangeArgs {
  from: string
  to: string
}

export interface SalesTotals {
  revenue: number
  orders: number
  units: number
  averageTicket: number
}

export interface SalesPeriod extends SalesTotals {
  periodStart: string
}

export interface SalesReport {
  from: string
  to: string
  granularity: Granularity
  periods: SalesPeriod[]
  totals: SalesTotals
  previousFrom: string
  previousTo: string
  previousTotals: SalesTotals
}

export interface TopProduct {
  productId: string
  sku: string
  name: string
  units: number
  revenue: number
  orders: number
  /** Porcentaje de los ingresos del rango (0–100). */
  revenueShare: number
}

export interface TopProductsReport {
  from: string
  to: string
  sortBy: TopProductsSort
  totalRevenue: number
  totalUnits: number
  items: TopProduct[]
}

/** Horas promedio por etapa: creación → confirmación → despacho → entrega. */
export interface FulfillmentStages {
  hoursToConfirm: number | null
  hoursToShip: number | null
  hoursInTransit: number | null
  leadTimeHours: number | null
}

export interface FulfillmentReport {
  from: string
  to: string
  granularity: Granularity
  deliveredOrders: number
  averages: FulfillmentStages
  p50LeadTimeHours: number | null
  p90LeadTimeHours: number | null
  periods: { periodStart: string; deliveredOrders: number; averages: FulfillmentStages }[]
  distribution: { label: string; minHours: number; maxHours: number | null; orders: number }[]
}

export interface InventoryTurnoverItem {
  productId: string
  sku: string
  name: string
  unitsShipped: number
  averageOnHand: number
  turnover: number | null
  closingStock: number
  daysOfCover: number | null
}

export interface InventoryTurnoverReport {
  from: string
  to: string
  days: number
  unitsShipped: number
  averageOnHand: number
  turnover: number | null
  items: InventoryTurnoverItem[]
}

export interface ReportingStatus {
  /** Hasta cuándo reflejan los reportes los datos operativos; null si el sync aún no completó. */
  dataAsOf: string | null
  streams: { stream: string; watermark: string | null; lastSyncedAt: string | null; lastRowsApplied: number }[]
}
