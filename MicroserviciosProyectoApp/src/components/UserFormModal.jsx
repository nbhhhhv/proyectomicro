import { useState } from 'react'
import { Alert, Button, Col, Form, Modal, Row } from 'react-bootstrap'
import { getErrorMessage } from '../api/client'
import { usersApi } from '../api/services'

// Crear (user = null) o editar un usuario.
export default function UserFormModal({ user, currentUserId, onClose, onSaved }) {
  const editing = Boolean(user)
  const isSelf = editing && user.id === currentUserId

  const [form, setForm] = useState({
    name: user?.name ?? '',
    email: user?.email ?? '',
    birthDate: user?.birthDate?.slice(0, 10) ?? '',
    isAdmin: user?.isAdmin ?? false,
    password: '',
    confirmPassword: '',
  })
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  const change = (field) => (e) =>
    setForm({ ...form, [field]: e.target.type === 'checkbox' ? e.target.checked : e.target.value })

  async function handleSubmit(e) {
    e.preventDefault()
    setError(null)

    const wantsPassword = !editing || form.password !== ''
    if (wantsPassword) {
      if (form.password.length < 8) return setError('La contraseña debe tener al menos 8 caracteres.')
      if (form.password !== form.confirmPassword) return setError('Las contraseñas no coinciden.')
    }

    const payload = {
      name: form.name.trim(),
      email: form.email.trim(),
      birthDate: form.birthDate,
      isAdmin: form.isAdmin,
    }
    if (wantsPassword) {
      payload.password = form.password
      payload.confirmPassword = form.confirmPassword
    }

    setBusy(true)
    try {
      if (editing) await usersApi.update(user.id, payload)
      else await usersApi.create(payload)
      onSaved()
    } catch (err) {
      setError(getErrorMessage(err))
      setBusy(false)
    }
  }

  return (
    <Modal show onHide={onClose} centered>
      <Form onSubmit={handleSubmit}>
        <Modal.Header closeButton>
          <Modal.Title>{editing ? 'Editar usuario' : 'Crear usuario'}</Modal.Title>
        </Modal.Header>
        <Modal.Body>
          {error && <Alert variant="danger">{error}</Alert>}

          <Form.Group className="mb-3">
            <Form.Label>Nombre de usuario</Form.Label>
            <Form.Control required maxLength={100} value={form.name} onChange={change('name')} />
          </Form.Group>

          <Form.Group className="mb-3">
            <Form.Label>Correo</Form.Label>
            <Form.Control required type="email" value={form.email} onChange={change('email')} />
          </Form.Group>

          <Form.Group className="mb-3">
            <Form.Label>Fecha de nacimiento</Form.Label>
            <Form.Control required type="date" value={form.birthDate} onChange={change('birthDate')} />
          </Form.Group>

          <Row>
            <Col>
              <Form.Group className="mb-3">
                <Form.Label>Contraseña</Form.Label>
                <Form.Control
                  type="password"
                  required={!editing}
                  autoComplete="new-password"
                  value={form.password}
                  onChange={change('password')}
                />
              </Form.Group>
            </Col>
            <Col>
              <Form.Group className="mb-3">
                <Form.Label>Repetir contraseña</Form.Label>
                <Form.Control
                  type="password"
                  required={!editing || form.password !== ''}
                  autoComplete="new-password"
                  value={form.confirmPassword}
                  onChange={change('confirmPassword')}
                />
              </Form.Group>
            </Col>
          </Row>
          {editing && (
            <Form.Text className="d-block mb-3">
              Deja la contraseña vacía para conservar la actual. Si la cambias, se revocará su sesión.
            </Form.Text>
          )}

          <Form.Check
            type="switch"
            id="user-is-admin"
            label="Administrador"
            checked={form.isAdmin}
            disabled={isSelf}
            onChange={change('isAdmin')}
          />
          {isSelf && <Form.Text>No puedes quitarte tu propio rol de administrador.</Form.Text>}
        </Modal.Body>
        <Modal.Footer>
          <Button variant="secondary" onClick={onClose} disabled={busy}>
            Cancelar
          </Button>
          <Button type="submit" disabled={busy}>
            {editing ? 'Guardar cambios' : 'Crear'}
          </Button>
        </Modal.Footer>
      </Form>
    </Modal>
  )
}
