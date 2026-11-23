import { api, bare } from './client'

// Quita parámetros vacíos para no enviarlos como filtros.
const clean = (obj) =>
  Object.fromEntries(Object.entries(obj).filter(([, v]) => v !== '' && v != null))

export const authApi = {
  login: (email, password) => bare.post('/auth/login', { email, password }).then((r) => r.data),
  register: (payload) => bare.post('/auth/register', payload).then((r) => r.data),
  logout: () => api.post('/auth/logout'),
}

export const usersApi = {
  list: (params) => api.get('/users', { params: clean(params) }).then((r) => r.data),
  create: (payload) => api.post('/users', payload).then((r) => r.data),
  update: (id, payload) => api.put(`/users/${id}`, payload).then((r) => r.data),
  setActive: (id, isActive) => api.patch(`/users/${id}/active`, { isActive }).then((r) => r.data),
  revokeRefreshToken: (id) => api.delete(`/users/${id}/refresh-token`),
}

export const explorerApi = {
  list: (params) => api.get('/explorer', { params: clean(params) }).then((r) => r.data),
}

export const foldersApi = {
  create: (name, parentId) => api.post('/folders', { name, parentId }).then((r) => r.data),
  rename: (id, name) => api.put(`/folders/${id}`, { name }).then((r) => r.data),
  remove: (id) => api.delete(`/folders/${id}`),
}

export const filesApi = {
  upload: (folderId, file) => {
    const form = new FormData()
    form.append('folderId', folderId)
    form.append('file', file)
    return api.post('/files', form).then((r) => r.data)
  },
  rename: (id, name) => api.put(`/files/${id}`, { name }).then((r) => r.data),
  remove: (id) => api.delete(`/files/${id}`),
  download: async (item) => {
    const res = await api.get(`/files/${item.id}/download`, { responseType: 'blob' })
    const url = URL.createObjectURL(res.data)
    const link = document.createElement('a')
    link.href = url
    link.download = `${item.name}${item.extension ?? ''}`
    document.body.appendChild(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(url)
  },
}
