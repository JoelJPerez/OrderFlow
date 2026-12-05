import { baseApi } from '../../api/baseApi'
import type { PagedResult } from '../../api/types'
import type { OrderAction } from './orderStatus'
import type { CreateOrderRequest, Order, OrderSummary, OrdersQuery } from './types'

export const ordersApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getOrders: build.query<PagedResult<OrderSummary>, OrdersQuery>({
      query: (params) => ({ url: '/api/orders', params }),
      providesTags: (result) => [
        { type: 'Order', id: 'LIST' },
        ...(result?.items.map(({ id }) => ({ type: 'Order' as const, id })) ?? []),
      ],
    }),
    getOrder: build.query<Order, string>({
      query: (id) => `/api/orders/${id}`,
      providesTags: (_result, _error, id) => [{ type: 'Order', id }],
    }),
    // Crear un pedido reserva stock: cambian el listado de pedidos, los productos y el dashboard
    createOrder: build.mutation<Order, CreateOrderRequest>({
      query: (body) => ({ url: '/api/orders', method: 'POST', body }),
      invalidatesTags: [{ type: 'Order', id: 'LIST' }, { type: 'Product', id: 'LIST' }, 'Dashboard'],
    }),
    changeOrderStatus: build.mutation<Order, { id: string; action: OrderAction; reason?: string }>({
      query: ({ id, action, reason }) => ({
        url: `/api/orders/${id}/${action}`,
        method: 'POST',
        body: action === 'cancel' ? { reason: reason || null } : undefined,
      }),
      // La API responde con el pedido actualizado: se escribe directo en la caché del detalle
      // (sin otra petición). Si falló, el detalle se recarga porque su estado pudo cambiar.
      async onQueryStarted({ id }, { dispatch, queryFulfilled }): Promise<void> {
        try {
          const { data } = await queryFulfilled
          dispatch(ordersApi.util.upsertQueryData('getOrder', id, data))
        } catch {
          // El error lo muestra el componente que disparó la acción
        }
      },
      invalidatesTags: (_result, error, { id }) => [
        { type: 'Order', id: 'LIST' },
        { type: 'Product', id: 'LIST' },
        'Dashboard',
        ...(error ? [{ type: 'Order' as const, id }] : []),
      ],
    }),
  }),
})

export const {
  useGetOrdersQuery,
  useGetOrderQuery,
  useCreateOrderMutation,
  useChangeOrderStatusMutation,
} = ordersApi
