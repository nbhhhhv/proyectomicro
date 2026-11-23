import axios from 'axios'

export const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5000'

const REFRESH_KEY = 'refreshToken'

// El Access Token vive solo en memoria; el Refresh Token en localStorage.
let accessToken = null
let refreshPromise = null
let onSessionExpired = () => {}

export const tokenStore = {
  getAccess: () => accessToken,
  getRefresh: () => localStorage.getItem(REFRESH_KEY),
  setTokens(access, refresh) {
    accessToken = access
    localStorage.setItem(REFRESH_KEY, refresh)
  },
  clear() {
    accessToken = null
    localStorage.removeItem(REFRESH_KEY)
  },
}

export function setSessionExpiredHandler(handler) {
  onSessionExpired = handler
}

// Cliente sin interceptors (login, registro y renovación de tokens).
export const bare = axios.create({ baseURL: `${API_URL}/api` })

// Cliente principal con interceptors.
export const api = axios.create({ baseURL: `${API_URL}/api` })

/**
 * Pide un nuevo par de tokens usando el Refresh Token guardado.
 * Si ya hay una renovación en curso, todas las llamadas comparten la misma promesa
 * (el backend invalida el Refresh Token anterior, así que no se puede renovar dos veces).
 */
export function refreshSession() {
  if (!refreshPromise) {
    const refresh = tokenStore.getRefresh()
    if (!refresh) return Promise.reject(new Error('No hay refresh token'))

    refreshPromise = bare
      .post('/auth/getNewAccessToken', { accessToken: refresh })
      .then(({ data }) => {
        tokenStore.setTokens(data.accessToken, data.refreshToken)
        return data
      })
      .finally(() => {
        refreshPromise = null
      })
  }
  return refreshPromise
}

// Anexa automáticamente el Access Token a cada request.
api.interceptors.request.use((config) => {
  const token = tokenStore.getAccess()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

// Si el Access Token expiró: renovar y reintentar UNA vez. Si el Refresh Token
// también expiró (o fue revocado), se cierra la sesión.
api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const original = error.config

    if (error.response?.status === 401 && original && !original._retry && tokenStore.getRefresh()) {
      original._retry = true
      try {
        const data = await refreshSession()
        original.headers.Authorization = `Bearer ${data.accessToken}`
        return api(original)
      } catch (refreshError) {
        if (refreshError.response) {
          // El servidor rechazó el Refresh Token -> sesión terminada.
          tokenStore.clear()
          onSessionExpired()
        }
        return Promise.reject(error)
      }
    }

    return Promise.reject(error)
  },
)

export function getErrorMessage(err) {
  const data = err?.response?.data
  if (data?.message) return data.message
  if (data?.errors) return Object.values(data.errors).flat().join(' ')
  if (err?.response?.status === 413) return 'El archivo es demasiado grande (máximo 10 MB).'
  if (err?.response?.status === 403) return 'No tienes permiso para realizar esta acción.'
  if (err?.response) return `Error ${err.response.status}`
  return 'No se pudo conectar con el servidor.'
}
