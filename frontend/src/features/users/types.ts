import type { UserRole } from '../auth/types'

/** UserDto de la API. */
export interface User {
  id: string
  email: string
  fullName: string
  role: UserRole
  createdAt: string
}

export interface CreateUserRequest {
  email: string
  fullName: string
  role: UserRole
  password: string
}
