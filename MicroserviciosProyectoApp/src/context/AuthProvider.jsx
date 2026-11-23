import { useEffect, useState } from 'react'
import { AuthContext } from './auth-context'
import { authApi } from '../api/services'
import { refreshSession, setSessionExpiredHandler, tokenStore } from '../api/client'

export default function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  // Si hay un refresh token guardado, se intenta restaurar la sesión al cargar.
  const [loading, setLoading] = useState(() => Boolean(tokenStore.getRefresh()))

  useEffect(() => {
    // El interceptor avisa aquí cuando el Refresh Token ya no sirve.
    setSessionExpiredHandler(() => setUser(null))

    if (!tokenStore.getRefresh()) return undefined

    let active = true
    refreshSession()
      .then((data) => {
        if (active) setUser(data.user)
      })
      .catch((err) => {
        if (err.response) tokenStore.clear() // rechazado por el servidor
        if (active) setUser(null)
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => {
      active = false
    }
  }, [])

  async function login(email, password) {
    const data = await authApi.login(email, password)
    tokenStore.setTokens(data.accessToken, data.refreshToken)
    setUser(data.user)
  }

  async function logout() {
    try {
      await authApi.logout() // el backend revoca el Refresh Token
    } catch {
      // aunque falle, se cierra la sesión local
    } finally {
      tokenStore.clear()
      setUser(null)
    }
  }

  const value = { user, loading, isAdmin: Boolean(user?.isAdmin), login, logout }

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
