const TOKEN_KEY = 'orderflow.token'

// localStorage: la sesión sobrevive a recargas y pestañas. El costo es la exposición a XSS
// (un script inyectado podría leer el token); la alternativa más robusta sería una cookie
// httpOnly emitida por un backend-for-frontend.
export const loadToken = () => localStorage.getItem(TOKEN_KEY)

export const saveToken = (token: string) => localStorage.setItem(TOKEN_KEY, token)

export const clearToken = () => localStorage.removeItem(TOKEN_KEY)
