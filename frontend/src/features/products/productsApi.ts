import { baseApi } from '../../api/baseApi'
import type { PagedResult } from '../../api/types'
import type { CreateProductRequest, Product, ProductsQuery, UpdateProductRequest } from './types'

// Toda escritura de productos o stock invalida el listado y el dashboard (KPIs de stock bajo).
// RTK Query invalida también cuando la mutación falla: tras un 409 o un 422 se recargan los datos.
export const productsApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getProducts: build.query<PagedResult<Product>, ProductsQuery>({
      query: (params) => ({ url: '/api/products', params }),
      providesTags: (result) => [
        { type: 'Product', id: 'LIST' },
        ...(result?.items.map(({ id }) => ({ type: 'Product' as const, id })) ?? []),
      ],
    }),
    createProduct: build.mutation<Product, CreateProductRequest>({
      query: (body) => ({ url: '/api/products', method: 'POST', body }),
      invalidatesTags: [{ type: 'Product', id: 'LIST' }, 'Dashboard'],
    }),
    updateProduct: build.mutation<Product, UpdateProductRequest>({
      query: ({ id, ...body }) => ({ url: `/api/products/${id}`, method: 'PUT', body }),
      invalidatesTags: (_result, _error, { id }) => [
        { type: 'Product', id },
        { type: 'Product', id: 'LIST' },
        'Dashboard',
      ],
    }),
    deleteProduct: build.mutation<void, string>({
      query: (id) => ({ url: `/api/products/${id}`, method: 'DELETE' }),
      invalidatesTags: [{ type: 'Product', id: 'LIST' }, 'Dashboard'],
    }),
    adjustStock: build.mutation<Product, { id: string; quantityChange: number }>({
      query: ({ id, quantityChange }) => ({
        url: `/api/products/${id}/stock-adjustments`,
        method: 'POST',
        body: { quantityChange },
      }),
      invalidatesTags: (_result, _error, { id }) => [
        { type: 'Product', id },
        { type: 'Product', id: 'LIST' },
        'Dashboard',
      ],
    }),
  }),
})

export const {
  useGetProductsQuery,
  useCreateProductMutation,
  useUpdateProductMutation,
  useDeleteProductMutation,
  useAdjustStockMutation,
} = productsApi
