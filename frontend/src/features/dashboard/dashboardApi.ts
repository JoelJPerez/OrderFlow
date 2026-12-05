import { baseApi } from '../../api/baseApi'
import type { Dashboard } from './types'

export const dashboardApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    // Las mutaciones de pedidos, stock y productos invalidan 'Dashboard'
    getDashboard: build.query<Dashboard, void>({
      query: () => '/api/dashboard',
      providesTags: ['Dashboard'],
    }),
  }),
})

export const { useGetDashboardQuery } = dashboardApi
