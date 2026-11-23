import { useEffect, useState } from 'react'
import { Alert, Badge, Button, Card, Col, Form, Row, Spinner, Table } from 'react-bootstrap'
import { useAuth } from '../hooks/useAuth'
import { getErrorMessage } from '../api/client'
import { usersApi } from '../api/services'
import { formatDate } from '../utils/format'
import Pager from '../components/Pager'
import ConfirmModal from '../components/ConfirmModal'
import UserFormModal from '../components/UserFormModal'

const emptyFilters = { name: '', email: '', birthDate: '', isAdmin: '', hasRefreshToken: '' }

export default function Users() {
  const { user: me } = useAuth()

  const [filters, setFilters] = useState(emptyFilters)
  const [query, setQuery] = useState({ page: 1, pageSize: 10 })
  const [data, setData] = useState({ items: [], total: 0 })
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)
  const [reloadKey, setReloadKey] = useState(0)

  const [formUser, setFormUser] = useState(undefined) // undefined = cerrado, null = crear, objeto = editar
  const [confirm, setConfirm] = useState(null)

  useEffect(() => {
    let active = true
    setLoading(true)
    setError(null)
    usersApi
      .list(query)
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
  }, [query, reloadKey])

  const reload = () => setReloadKey((k) => k + 1)
  const changeFilter = (field) => (e) => setFilters({ ...filters, [field]: e.target.value })

  function applyFilters(e) {
    e.preventDefault()
    setQuery({ ...filters, page: 1, pageSize: query.pageSize })
  }

  function clearFilters() {
    setFilters(emptyFilters)
    setQuery({ page: 1, pageSize: query.pageSize })
  }

  async function run(action) {
    setError(null)
    try {
      await action()
      reload()
    } catch (err) {
      setError(getErrorMessage(err))
    }
  }

  const toggleActive = (u) => run(() => usersApi.setActive(u.id, !u.isActive))

  function askRevoke(u) {
    setConfirm({
      title: 'Revocar Refresh Token',
      message: `Se cerrará la sesión de "${u.name}" cuando expire su Access Token. ¿Continuar?`,
      confirmText: 'Revocar',
      onConfirm: async () => {
        setConfirm(null)
        await run(() => usersApi.revokeRefreshToken(u.id))
      },
    })
  }

  return (
    <>
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h3 className="mb-0">Usuarios</h3>
        <Button onClick={() => setFormUser(null)}>+ Crear usuario</Button>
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
                <Form.Label className="small mb-1">Correo</Form.Label>
                <Form.Control size="sm" value={filters.email} onChange={changeFilter('email')} placeholder="contiene…" />
              </Col>
              <Col md={2}>
                <Form.Label className="small mb-1">Nacimiento</Form.Label>
                <Form.Control size="sm" type="date" value={filters.birthDate} onChange={changeFilter('birthDate')} />
              </Col>
              <Col md={2}>
                <Form.Label className="small mb-1">Rol</Form.Label>
                <Form.Select size="sm" value={filters.isAdmin} onChange={changeFilter('isAdmin')}>
                  <option value="">Todos</option>
                  <option value="true">Administrador</option>
                  <option value="false">Usuario común</option>
                </Form.Select>
              </Col>
              <Col md={2}>
                <Form.Label className="small mb-1">Refresh Token</Form.Label>
                <Form.Select size="sm" value={filters.hasRefreshToken} onChange={changeFilter('hasRefreshToken')}>
                  <option value="">Todos</option>
                  <option value="true">Con token</option>
                  <option value="false">Sin token</option>
                </Form.Select>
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
              <th>Correo</th>
              <th>Nacimiento</th>
              <th>Rol</th>
              <th>Estado</th>
              <th>Refresh Token</th>
              <th className="text-end">Acciones</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr>
                <td colSpan={7} className="text-center py-4">
                  <Spinner animation="border" size="sm" />
                </td>
              </tr>
            ) : data.items.length === 0 ? (
              <tr>
                <td colSpan={7} className="text-center text-muted py-4">
                  No hay usuarios que coincidan.
                </td>
              </tr>
            ) : (
              data.items.map((u) => {
                const isSelf = u.id === me.id
                return (
                  <tr key={u.id}>
                    <td>
                      {u.name} {isSelf && <small className="text-muted">(tú)</small>}
                    </td>
                    <td>{u.email}</td>
                    <td>{formatDate(u.birthDate)}</td>
                    <td>{u.isAdmin ? <Badge bg="warning" text="dark">Administrador</Badge> : <Badge bg="secondary">Común</Badge>}</td>
                    <td>{u.isActive ? <Badge bg="success">Activo</Badge> : <Badge bg="danger">Inactivo</Badge>}</td>
                    <td>{u.hasRefreshToken ? 'Sí' : 'No'}</td>
                    <td className="text-end text-nowrap">
                      <Button size="sm" variant="outline-primary" className="me-1" onClick={() => setFormUser(u)}>
                        Editar
                      </Button>
                      <Button
                        size="sm"
                        variant={u.isActive ? 'outline-danger' : 'outline-success'}
                        className="me-1"
                        disabled={isSelf && u.isActive}
                        title={isSelf && u.isActive ? 'No puedes desactivarte a ti mismo' : undefined}
                        onClick={() => toggleActive(u)}
                      >
                        {u.isActive ? 'Desactivar' : 'Activar'}
                      </Button>
                      <Button
                        size="sm"
                        variant="outline-secondary"
                        disabled={isSelf || !u.hasRefreshToken}
                        title={isSelf ? 'No puedes revocar tu propio token' : undefined}
                        onClick={() => askRevoke(u)}
                      >
                        Revocar token
                      </Button>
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

      {formUser !== undefined && (
        <UserFormModal
          user={formUser}
          currentUserId={me.id}
          onClose={() => setFormUser(undefined)}
          onSaved={() => {
            setFormUser(undefined)
            reload()
          }}
        />
      )}

      {confirm && (
        <ConfirmModal
          title={confirm.title}
          message={confirm.message}
          confirmText={confirm.confirmText}
          onConfirm={confirm.onConfirm}
          onCancel={() => setConfirm(null)}
        />
      )}
    </>
  )
}
