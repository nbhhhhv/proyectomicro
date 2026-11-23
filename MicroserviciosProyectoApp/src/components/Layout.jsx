import { NavLink, Outlet, useNavigate } from 'react-router'
import { Button, Container, Nav, Navbar } from 'react-bootstrap'
import { useAuth } from '../hooks/useAuth'

export default function Layout() {
  const { user, isAdmin, logout } = useAuth()
  const navigate = useNavigate()

  async function handleLogout() {
    await logout()
    navigate('/login', { replace: true })
  }

  return (
    <>
      <Navbar bg="dark" data-bs-theme="dark" expand="md" className="mb-4">
        <Container>
          <Navbar.Brand>📁 Repositorio</Navbar.Brand>
          <Navbar.Toggle aria-controls="main-nav" />
          <Navbar.Collapse id="main-nav">
            <Nav className="me-auto">
              <Nav.Link as={NavLink} to="/" end>
                Archivos
              </Nav.Link>
              {isAdmin && (
                <Nav.Link as={NavLink} to="/users">
                  Usuarios
                </Nav.Link>
              )}
            </Nav>
            <span className="navbar-text me-3">
              {user.name} {isAdmin && <span className="badge text-bg-warning">Admin</span>}
            </span>
            <Button variant="outline-light" size="sm" onClick={handleLogout}>
              Cerrar sesión
            </Button>
          </Navbar.Collapse>
        </Container>
      </Navbar>

      <Container className="pb-5">
        <Outlet />
      </Container>
    </>
  )
}
