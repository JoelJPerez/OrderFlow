import { baseApi } from '../../api/baseApi'
import type { CurrentUser, LoginRequest, LoginResponse } from './types'

export const authApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    login: build.mutation<LoginResponse, LoginRequest>({
      query: (credentials) => ({ url: '/api/auth/login', method: 'POST', body: credentials }),
    }),
    // Restaura la sesión al recargar: valida el token y trae el perfil y el tenant
    me: build.query<CurrentUser, void>({
      query: () => '/api/auth/me',
      providesTags: ['Me'],
    }),
  }),
})

export const { useLoginMutation, useMeQuery } = authApi
