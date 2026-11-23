import { useState } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { Alert, Button, Card, Container, Form } from 'react-bootstrap'
import { useAuth } from '../hooks/useAuth'
import { getErrorMessage } from '../api/client'

export default function Login() {
  const { user, loading, login } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  if (loading) return null
  if (user) return <Navigate to="/" replace />

  async function handleSubmit(e) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await login(email.trim(), password)
      navigate('/', { replace: true })
    } catch (err) {
      setError(getErrorMessage(err))
      setBusy(false)
    }
  }

  return (
    <Container className="d-flex justify-content-center align-items-center" style={{ minHeight: '100vh' }}>
      <Card style={{ width: '24rem' }} className="shadow-sm">
        <Card.Body className="p-4">
          <h4 className="mb-4 text-center">Repositorio de archivos</h4>
          {error && <Alert variant="danger">{error}</Alert>}

          <Form onSubmit={handleSubmit}>
            <Form.Group className="mb-3" controlId="login-email">
              <Form.Label>E-mail</Form.Label>
              <Form.Control
                type="email"
                required
                autoFocus
                autoComplete="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
              />
            </Form.Group>

            <Form.Group className="mb-4" controlId="login-password">
              <Form.Label>Contraseña</Form.Label>
              <Form.Control
                type="password"
                required
                autoComplete="current-password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
            </Form.Group>

            <div className="d-grid">
              <Button type="submit" disabled={busy}>
                {busy ? 'Ingresando…' : 'Ingresar'}
              </Button>
            </div>
          </Form>

          <div className="text-center mt-3">
            <Link to="/register">¿No tienes cuenta? Regístrate</Link>
          </div>
        </Card.Body>
      </Card>
    </Container>
  )
}
