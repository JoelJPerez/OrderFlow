import { baseApi } from '../../api/baseApi'
import type {
  FulfillmentReport,
  Granularity,
  InventoryTurnoverReport,
  RangeArgs,
  ReportingStatus,
  SalesReport,
  TopProductsReport,
  TopProductsSort,
} from './types'

// La analítica es eventualmente consistente (llega por el sync): las mutaciones no invalidan
// 'Analytics'. Se refresca con el botón Actualizar o al cambiar los filtros.
export const analyticsApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getSalesReport: build.query<SalesReport, RangeArgs & { granularity: Granularity }>({
      query: (params) => ({ url: '/api/analytics/sales', params }),
      providesTags: ['Analytics'],
    }),
    getTopProducts: build.query<TopProductsReport, RangeArgs & { sortBy: TopProductsSort; limit: number }>({
      query: (params) => ({ url: '/api/analytics/top-products', params }),
      providesTags: ['Analytics'],
    }),
    getFulfillmentReport: build.query<FulfillmentReport, RangeArgs & { granularity: Granularity }>({
      query: (params) => ({ url: '/api/analytics/fulfillment', params }),
      providesTags: ['Analytics'],
    }),
    getInventoryTurnover: build.query<InventoryTurnoverReport, RangeArgs>({
      query: (params) => ({ url: '/api/analytics/inventory-turnover', params }),
      providesTags: ['Analytics'],
    }),
    getReportingStatus: build.query<ReportingStatus, void>({
      query: () => '/api/analytics/status',
      providesTags: ['Analytics'],
    }),
  }),
})

export const {
  useGetSalesReportQuery,
  useGetTopProductsQuery,
  useGetFulfillmentReportQuery,
  useGetInventoryTurnoverQuery,
  useGetReportingStatusQuery,
} = analyticsApi
