import { createSlice, type PayloadAction } from '@reduxjs/toolkit'
import { loadToken } from './tokenStorage'

interface AuthState {
  /** JWT de la sesión. El perfil del usuario no se guarda aquí: vive en la caché de GET /api/auth/me. */
  token: string | null
  /**
   * Por qué terminó la última sesión: 'expired' (token vencido o usuario dado de baja) se
   * avisa en el login y conserva la página a la que volver; 'logout' empieza de cero.
   */
  endReason: 'expired' | 'logout' | null
}

const initialState: AuthState = { token: loadToken(), endReason: null }

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    loggedIn(state, action: PayloadAction<string>) {
      state.token = action.payload
      state.endReason = null
    },
    loggedOut(state) {
      state.token = null
      state.endReason = 'logout'
    },
    sessionExpired(state) {
      state.token = null
      state.endReason = 'expired'
    },
  },
  selectors: {
    selectToken: (state) => state.token,
    selectSessionExpired: (state) => state.endReason === 'expired',
    selectLoggedOut: (state) => state.endReason === 'logout',
  },
})

export const { loggedIn, loggedOut, sessionExpired } = authSlice.actions
export const { selectToken, selectSessionExpired, selectLoggedOut } = authSlice.selectors
export const authReducer = authSlice.reducer
