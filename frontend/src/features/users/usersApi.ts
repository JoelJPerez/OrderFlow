import { baseApi } from '../../api/baseApi'
import type { CreateUserRequest, User } from './types'

export const usersApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    // La API devuelve solo los usuarios del tenant del Admin autenticado
    getUsers: build.query<User[], void>({
      query: () => '/api/users',
      providesTags: [{ type: 'User', id: 'LIST' }],
    }),
    createUser: build.mutation<User, CreateUserRequest>({
      query: (body) => ({ url: '/api/users', method: 'POST', body }),
      invalidatesTags: [{ type: 'User', id: 'LIST' }],
    }),
  }),
})

export const { useGetUsersQuery, useCreateUserMutation } = usersApi
