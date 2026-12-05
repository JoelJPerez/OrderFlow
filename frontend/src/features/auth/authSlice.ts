import { createSlice, type PayloadAction } from '@reduxjs/toolkit'
import { loadToken } from './tokenStorage'

interface AuthState {
  /** JWT de la sesión. El perfil del usuario no se guarda aquí: vive en la caché de GET /api/auth/me. */
  token: string | null
  /** true si la sesión se cerró sola (token vencido o usuario dado de baja): el login lo avisa. */
  expired: boolean
}

const initialState: AuthState = { token: loadToken(), expired: false }

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    loggedIn(state, action: PayloadAction<string>) {
      state.token = action.payload
      state.expired = false
    },
    loggedOut(state) {
      state.token = null
      state.expired = false
    },
    sessionExpired(state) {
      state.token = null
      state.expired = true
    },
  },
  selectors: {
    selectToken: (state) => state.token,
    selectSessionExpired: (state) => state.expired,
  },
})

export const { loggedIn, loggedOut, sessionExpired } = authSlice.actions
export const { selectToken, selectSessionExpired } = authSlice.selectors
export const authReducer = authSlice.reducer
