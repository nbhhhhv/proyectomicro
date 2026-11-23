export function formatSize(bytes) {
  if (bytes == null) return '—'
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

// El backend guarda fechas en UTC sin sufijo "Z"; se agrega para mostrar la hora local.
export function formatDateTime(value) {
  if (!value) return '—'
  const iso = /Z|[+-]\d{2}:\d{2}$/.test(value) ? value : `${value}Z`
  return new Date(iso).toLocaleString('es-MX', { dateStyle: 'short', timeStyle: 'short' })
}

// Fecha de nacimiento: solo la parte de fecha (sin zona horaria).
export function formatDate(value) {
  return value ? value.slice(0, 10) : '—'
}
