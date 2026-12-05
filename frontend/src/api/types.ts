/** Página de resultados, igual que PagedResult<T> del backend. */
export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

/** Igual que PagingRules.MaxPageSize en el backend (y el máximo de la DataGrid gratuita). */
export const PAGE_SIZE_OPTIONS = [10, 20, 50, 100]
