import { createListenerMiddleware, isAnyOf } from '@reduxjs/toolkit'
import { baseApi } from '../../api/baseApi'
import { loggedIn, loggedOut, sessionExpired } from './authSlice'
import { clearToken, saveToken } from './tokenStorage'

/** Efectos de la sesión fuera de los reducers (que deben ser puros): storage y caché. */
export const authListener = createListenerMiddleware()

authListener.startListening({
  actionCreator: loggedIn,
  effect: (action) => saveToken(action.payload),
})

authListener.startListening({
  matcher: isAnyOf(loggedOut, sessionExpired),
  effect: (_action, listenerApi) => {
    clearToken()
    // Sin esto, el siguiente usuario (quizá de otro tenant) vería datos cacheados del anterior
    listenerApi.dispatch(baseApi.util.resetApiState())
  },
})
