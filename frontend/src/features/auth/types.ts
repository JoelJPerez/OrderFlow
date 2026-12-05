export type UserRole = 'Admin' | 'Operator' | 'Viewer'

/** GET /api/auth/me */
export interface CurrentUser {
  id: string
  email: string
  fullName: string
  role: UserRole
  tenantId: string
  tenantName: string
  tenantSlug: string
}

export interface LoginRequest {
  email: string
  password: string
}

export interface LoginResponse {
  token: string
  fullName: string
  role: UserRole
}
