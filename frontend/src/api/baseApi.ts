import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react'

/**
 * Única instancia de RTK Query: cada feature agrega sus endpoints con injectEndpoints.
 * Las etiquetas (tags) conectan escrituras y lecturas: una mutación invalida lo que cambió.
 */
export const baseApi = createApi({
  reducerPath: 'api',
  baseQuery: fetchBaseQuery({ baseUrl: import.meta.env.VITE_API_URL }),
  tagTypes: ['Me', 'Product', 'Order', 'User', 'Dashboard'],
  endpoints: () => ({}),
})
