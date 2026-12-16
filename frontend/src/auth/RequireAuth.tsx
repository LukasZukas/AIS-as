import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import type { Role } from '../api/types'
import { Spinner } from '../components/Feedback'
import { useAuth } from './AuthContext'

/** Shows the page only to logged-in users (optionally only to some roles). */
export function RequireAuth({ roles, children }: { roles?: Role[]; children: ReactNode }) {
  const { user, status, loggedOut } = useAuth()
  const location = useLocation()

  if (status === 'loading') return <Spinner label="Kraunama..." />
  // After an expired session, come back to this page after logging in; after "log out", don't.
  if (!user) return <Navigate to="/login" replace state={loggedOut ? undefined : { from: location.pathname + location.search }} />
  if (roles && !roles.includes(user.role)) return <Navigate to="/" replace />
  return <>{children}</>
}
