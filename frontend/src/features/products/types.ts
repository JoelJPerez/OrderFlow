/** ProductDto de la API. */
export interface Product {
  id: string
  sku: string
  name: string
  description: string | null
  unitPrice: number
  isActive: boolean
  quantityOnHand: number
  quantityReserved: number
  quantityAvailable: number
  reorderPoint: number
  /** Disponible en o bajo el punto de reorden (lo calcula la API). */
  isLowStock: boolean
}

export interface ProductsQuery {
  search?: string
  includeInactive?: boolean
  lowStockOnly?: boolean
  page: number
  pageSize: number
}

export interface CreateProductRequest {
  sku: string
  name: string
  description: string | null
  unitPrice: number
  initialStock: number
  reorderPoint: number
}

export interface UpdateProductRequest {
  id: string
  name: string
  description: string | null
  unitPrice: number
  isActive: boolean
  reorderPoint: number
}
