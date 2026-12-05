import {
  createApi,
  fetchBaseQuery,
  type BaseQueryFn,
  type FetchArgs,
  type FetchBaseQueryError,
} from '@reduxjs/toolkit/query/react'
import type { RootState } from '../app/store'
import { sessionExpired } from '../features/auth/authSlice'

const rawBaseQuery = fetchBaseQuery({
  baseUrl: import.meta.env.VITE_API_URL,
  prepareHeaders: (headers, { getState }) => {
    const token = (getState() as RootState).auth.token
    if (token) headers.set('Authorization', `Bearer ${token}`)
    return headers
  },
})

// Un 401 con la sesión abierta significa token vencido o usuario dado de baja: la sesión se
// cierra aquí, en un solo lugar. El 401 del login ("Credenciales inválidas") no entra porque
// todavía no hay token.
const baseQueryWithSession: BaseQueryFn<string | FetchArgs, unknown, FetchBaseQueryError> = async (
  args,
  api,
  extraOptions,
) => {
  const result = await rawBaseQuery(args, api, extraOptions)

  if (result.error?.status === 401 && (api.getState() as RootState).auth.token) {
    api.dispatch(sessionExpired())
  }

  return result
}

/**
 * Única instancia de RTK Query: cada feature agrega sus endpoints con injectEndpoints.
 * Las etiquetas (tags) conectan escrituras y lecturas: una mutación invalida lo que cambió.
 */
export const baseApi = createApi({
  reducerPath: 'api',
  baseQuery: baseQueryWithSession,
  tagTypes: ['Me', 'Product', 'Order', 'User', 'Dashboard', 'Analytics'],
  endpoints: () => ({}),
})
