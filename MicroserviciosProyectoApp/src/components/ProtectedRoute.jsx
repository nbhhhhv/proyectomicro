import { Navigate, Outlet } from 'react-router'
import { Spinner } from 'react-bootstrap'
import { useAuth } from '../hooks/useAuth'

export default function ProtectedRoute({ adminOnly = false }) {
  const { user, loading } = useAuth()

  if (loading) {
    return (
      <div className="d-flex justify-content-center mt-5">
        <Spinner animation="border" />
      </div>
    )
  }
  if (!user) return <Navigate to="/login" replace />
  if (adminOnly && !user.isAdmin) return <Navigate to="/" replace />

  return <Outlet />
}
