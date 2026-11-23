import { useState } from 'react'
import { Link } from 'react-router'
import { Alert, Button, Card, Container, Form } from 'react-bootstrap'
import { authApi } from '../api/services'
import { getErrorMessage } from '../api/client'

export default function Register() {
  const [form, setForm] = useState({ name: '', email: '', password: '', confirmPassword: '', birthDate: '' })
  const [error, setError] = useState(null)
  const [success, setSuccess] = useState(null)
  const [busy, setBusy] = useState(false)

  const change = (field) => (e) => setForm({ ...form, [field]: e.target.value })

  async function handleSubmit(e) {
    e.preventDefault()
    setError(null)

    if (form.password.length < 8) return setError('La contraseña debe tener al menos 8 caracteres.')
    if (form.password !== form.confirmPassword) return setError('Las contraseñas no coinciden.')

    setBusy(true)
    try {
      const data = await authApi.register({
        ...form,
        name: form.name.trim(),
        email: form.email.trim(),
      })
      setSuccess(data.message)
    } catch (err) {
      setError(getErrorMessage(err))
      setBusy(false)
    }
  }

  return (
    <Container className="d-flex justify-content-center align-items-center py-4" style={{ minHeight: '100vh' }}>
      <Card style={{ width: '26rem' }} className="shadow-sm">
        <Card.Body className="p-4">
          <h4 className="mb-4 text-center">Crear cuenta</h4>

          {success ? (
            <>
              <Alert variant="success">{success}</Alert>
              <div className="d-grid">
                <Link to="/login" className="btn btn-primary">
                  Ir al login
                </Link>
              </div>
            </>
          ) : (
            <Form onSubmit={handleSubmit}>
              {error && <Alert variant="danger">{error}</Alert>}

              <Form.Group className="mb-3" controlId="reg-name">
                <Form.Label>Nombre de usuario</Form.Label>
                <Form.Control required maxLength={100} value={form.name} onChange={change('name')} />
              </Form.Group>

              <Form.Group className="mb-3" controlId="reg-email">
                <Form.Label>Correo</Form.Label>
                <Form.Control type="email" required value={form.email} onChange={change('email')} />
              </Form.Group>

              <Form.Group className="mb-3" controlId="reg-password">
                <Form.Label>Contraseña</Form.Label>
                <Form.Control
                  type="password"
                  required
                  autoComplete="new-password"
                  value={form.password}
                  onChange={change('password')}
                />
              </Form.Group>

              <Form.Group className="mb-3" controlId="reg-confirm">
                <Form.Label>Repetir contraseña</Form.Label>
                <Form.Control
                  type="password"
                  required
                  autoComplete="new-password"
                  value={form.confirmPassword}
                  onChange={change('confirmPassword')}
                />
              </Form.Group>

              <Form.Group className="mb-4" controlId="reg-birth">
                <Form.Label>Fecha de nacimiento</Form.Label>
                <Form.Control type="date" required value={form.birthDate} onChange={change('birthDate')} />
              </Form.Group>

              <div className="d-grid">
                <Button type="submit" disabled={busy}>
                  {busy ? 'Registrando…' : 'Registrarme'}
                </Button>
              </div>
              <div className="text-center mt-3">
                <Link to="/login">Volver al login</Link>
              </div>
            </Form>
          )}
        </Card.Body>
      </Card>
    </Container>
  )
}
