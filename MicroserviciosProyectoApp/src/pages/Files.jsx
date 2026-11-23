import { useEffect, useRef, useState } from 'react'
import { Alert, Button, Card, Col, Form, Row, Spinner, Table } from 'react-bootstrap'
import { useAuth } from '../hooks/useAuth'
import { getErrorMessage } from '../api/client'
import { explorerApi, filesApi, foldersApi } from '../api/services'
import { formatDateTime, formatSize } from '../utils/format'
import Pager from '../components/Pager'
import ConfirmModal from '../components/ConfirmModal'
import NameModal from '../components/NameModal'

const MAX_FILE_SIZE = 10 * 1024 * 1024 // 10 MB
const emptyFilters = { name: '', type: '', date: '', owner: '' }
const ROOT = { id: null, name: 'Raíz' }

export default function Files() {
  const { user, isAdmin } = useAuth()
  const fileInput = useRef(null)

  // Ruta de directorios recorrida (para el breadcrumb).
  const [trail, setTrail] = useState([ROOT])
  const currentId = trail[trail.length - 1].id

  const [filters, setFilters] = useState(emptyFilters)
  const [query, setQuery] = useState({ page: 1, pageSize: 10 })
  const [data, setData] = useState({ items: [], total: 0 })
  const [loading, setLoading] = useState(true)
  const [uploading, setUploading] = useState(false)
  const [error, setError] = useState(null)
  const [reloadKey, setReloadKey] = useState(0)

  const [newFolder, setNewFolder] = useState(false)
  const [renaming, setRenaming] = useState(null)
  const [deleting, setDeleting] = useState(null)

  useEffect(() => {
    let active = true
    setLoading(true)
    explorerApi
      .list({ folderId: currentId, ...query })
      .then((result) => {
        if (active) setData(result)
      })
      .catch((err) => {
        if (active) setError(getErrorMessage(err))
      })
      .finally(() => {
        if (active) setLoading(false)
      })
    return () => {
      active = false
    }
  }, [currentId, query, reloadKey])

  const reload = () => setReloadKey((k) => k + 1)
  const changeFilter = (field) => (e) => setFilters({ ...filters, [field]: e.target.value })
  const canModify = (item) => isAdmin || item.ownerId === user.id

  function resetView() {
    setFilters(emptyFilters)
    setQuery((q) => ({ page: 1, pageSize: q.pageSize }))
    setError(null)
  }

  function openFolder(item) {
    setTrail([...trail, { id: item.id, name: item.name }])
    resetView()
  }

  function goTo(index) {
    setTrail(trail.slice(0, index + 1))
    resetView()
  }

  function applyFilters(e) {
    e.preventDefault()
    setQuery({ ...filters, page: 1, pageSize: query.pageSize })
  }

  function clearFilters() {
    setFilters(emptyFilters)
    setQuery({ page: 1, pageSize: query.pageSize })
  }

  async function handleUpload(e) {
    const files = Array.from(e.target.files ?? [])
    e.target.value = ''
    if (files.length === 0) return

    setUploading(true)
    setError(null)
    const failures = []
    for (const file of files) {
      if (file.size > MAX_FILE_SIZE) {
        failures.push(`${file.name}: supera el límite de 10 MB`)
        continue
      }
      try {
        await filesApi.upload(currentId, file)
      } catch (err) {
        failures.push(`${file.name}: ${getErrorMessage(err)}`)
      }
    }
    setUploading(false)
    if (failures.length > 0) setError(failures.join(' · '))
    reload()
  }

  async function handleDownload(item) {
    setError(null)
    try {
      await filesApi.download(item)
    } catch (err) {
      setError(getErrorMessage(err))
    }
  }

  async function handleDelete() {
    const item = deleting
    try {
      if (item.kind === 'folder') await foldersApi.remove(item.id)
      else await filesApi.remove(item.id)
      reload()
    } catch (err) {
      setError(getErrorMessage(err))
    }
    setDeleting(null)
  }

  const atRoot = currentId === null

  return (
    <>
      <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <nav aria-label="Ruta">
          <ol className="breadcrumb mb-0 fs-5">
            {trail.map((crumb, i) => (
              <li key={`${crumb.id}-${i}`} className={`breadcrumb-item${i === trail.length - 1 ? ' active' : ''}`}>
                {i === trail.length - 1 ? (
                  crumb.name
                ) : (
                  <button type="button" className="btn btn-link p-0 align-baseline" onClick={() => goTo(i)}>
                    {crumb.name}
                  </button>
                )}
              </li>
            ))}
          </ol>
        </nav>

        <div className="d-flex gap-2">
          <Button variant="outline-primary" onClick={() => setNewFolder(true)}>
            + Nuevo directorio
          </Button>
          <input ref={fileInput} type="file" multiple hidden onChange={handleUpload} />
          <Button
            disabled={atRoot || uploading}
            title={atRoot ? 'Entra a un directorio para subir archivos' : 'Máximo 10 MB por archivo'}
            onClick={() => fileInput.current.click()}
          >
            {uploading ? 'Subiendo…' : '⬆ Subir archivo'}
          </Button>
        </div>
      </div>

      <Card className="mb-3">
        <Card.Body>
          <Form onSubmit={applyFilters}>
            <Row className="g-2 align-items-end">
              <Col md={3}>
                <Form.Label className="small mb-1">Nombre</Form.Label>
                <Form.Control size="sm" value={filters.name} onChange={changeFilter('name')} placeholder="contiene…" />
              </Col>
              <Col md={3}>
                <Form.Label className="small mb-1">Tipo (extensión)</Form.Label>
                <Form.Control size="sm" value={filters.type} onChange={changeFilter('type')} placeholder="pdf, png…" />
              </Col>
              <Col md={3}>
                <Form.Label className="small mb-1">Fecha de subida</Form.Label>
                <Form.Control size="sm" type="date" value={filters.date} onChange={changeFilter('date')} />
              </Col>
              <Col md={3}>
                <Form.Label className="small mb-1">Propietario</Form.Label>
                <Form.Control size="sm" value={filters.owner} onChange={changeFilter('owner')} placeholder="contiene…" />
              </Col>
            </Row>
            <div className="mt-3 d-flex gap-2">
              <Button type="submit" size="sm">
                Filtrar
              </Button>
              <Button variant="outline-secondary" size="sm" onClick={clearFilters}>
                Limpiar
              </Button>
            </div>
          </Form>
        </Card.Body>
      </Card>

      {error && (
        <Alert variant="danger" dismissible onClose={() => setError(null)}>
          {error}
        </Alert>
      )}

      <Card>
        <Table responsive hover className="mb-0">
          <thead className="table-light">
            <tr>
              <th>Nombre</th>
              <th>Tipo</th>
              <th>Tamaño</th>
              <th>Propietario</th>
              <th>Fecha</th>
              <th className="text-end">Acciones</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr>
                <td colSpan={6} className="text-center py-4">
                  <Spinner animation="border" size="sm" />
                </td>
              </tr>
            ) : data.items.length === 0 ? (
              <tr>
                <td colSpan={6} className="text-center text-muted py-4">
                  {atRoot ? 'No hay directorios. Crea uno para empezar.' : 'Este directorio está vacío.'}
                </td>
              </tr>
            ) : (
              data.items.map((item) => {
                const isFolder = item.kind === 'folder'
                return (
                  <tr key={`${item.kind}-${item.id}`}>
                    <td>
                      {isFolder ? (
                        <button type="button" className="btn btn-link p-0 text-decoration-none" onClick={() => openFolder(item)}>
                          📁 {item.name}
                        </button>
                      ) : (
                        <span>
                          📄 {item.name}
                          <span className="text-muted">{item.extension}</span>
                        </span>
                      )}
                    </td>
                    <td>{isFolder ? 'Directorio' : item.extension ? item.extension.slice(1).toUpperCase() : '—'}</td>
                    <td>{isFolder ? '—' : formatSize(item.size)}</td>
                    <td>{item.ownerName}</td>
                    <td>{formatDateTime(item.createdAt)}</td>
                    <td className="text-end text-nowrap">
                      {!isFolder && (
                        <Button size="sm" variant="outline-success" className="me-1" onClick={() => handleDownload(item)}>
                          Descargar
                        </Button>
                      )}
                      {canModify(item) && (
                        <>
                          <Button size="sm" variant="outline-primary" className="me-1" onClick={() => setRenaming(item)}>
                            Renombrar
                          </Button>
                          <Button size="sm" variant="outline-danger" onClick={() => setDeleting(item)}>
                            Eliminar
                          </Button>
                        </>
                      )}
                    </td>
                  </tr>
                )
              })
            )}
          </tbody>
        </Table>
      </Card>

      <Pager
        page={query.page}
        pageSize={query.pageSize}
        total={data.total}
        onPage={(page) => setQuery({ ...query, page })}
        onPageSize={(pageSize) => setQuery({ ...query, pageSize, page: 1 })}
      />

      {newFolder && (
        <NameModal
          title="Nuevo directorio"
          onClose={() => setNewFolder(false)}
          onSubmit={async (name) => {
            await foldersApi.create(name, currentId)
            setNewFolder(false)
            reload()
          }}
        />
      )}

      {renaming && (
        <NameModal
          title={renaming.kind === 'folder' ? 'Renombrar directorio' : 'Renombrar archivo'}
          initial={renaming.name}
          suffix={renaming.kind === 'file' ? renaming.extension : ''}
          onClose={() => setRenaming(null)}
          onSubmit={async (name) => {
            if (renaming.kind === 'folder') await foldersApi.rename(renaming.id, name)
            else await filesApi.rename(renaming.id, name)
            setRenaming(null)
            reload()
          }}
        />
      )}

      {deleting && (
        <ConfirmModal
          title={deleting.kind === 'folder' ? 'Eliminar directorio' : 'Eliminar archivo'}
          message={
            deleting.kind === 'folder'
              ? `¿Eliminar el directorio "${deleting.name}"? ${
                  isAdmin
                    ? 'Como administrador, se eliminará junto con todo su contenido.'
                    : 'Solo se puede eliminar si está vacío.'
                }`
              : `¿Eliminar el archivo "${deleting.name}${deleting.extension}"?`
          }
          confirmText="Eliminar"
          onConfirm={handleDelete}
          onCancel={() => setDeleting(null)}
        />
      )}
    </>
  )
}
