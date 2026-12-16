import { BrowserRouter, Link, Navigate, Route, Routes } from 'react-router-dom'
import { Compass } from 'lucide-react'
import { AuthProvider, useAuth } from './auth/AuthContext'
import { RequireAuth } from './auth/RequireAuth'
import { Spinner } from './components/Feedback'
import { Layout } from './components/Layout'
import { ToastProvider } from './components/Toast'
import { LoginPage, RegisterPage } from './pages/AuthPages'
import { ModulePage } from './pages/ModulePage'
import { ModulesPage } from './pages/ModulesPage'
import { ChildrenPage, ChildSummaryPage } from './pages/ParentPages'
import { ProfilePage } from './pages/ProfilePage'
import { StudentGradesPage } from './pages/StudentGradesPage'
import { UsersPage } from './pages/UsersPage'

/** Start page depends on the role: parents see their children, others the modules. */
function Home() {
  const { user, status } = useAuth()
  if (status === 'loading') return <Spinner />
  if (!user) return <Navigate to="/login" replace />
  return <Navigate to={user.role === 'Parent' ? '/children' : '/modules'} replace />
}

function NotFoundPage() {
  return (
    <div className="page not-found">
      <Compass size={56} aria-hidden />
      <h1>Puslapis nerastas</h1>
      <p className="muted">Tokio puslapio nėra arba jis buvo perkeltas.</p>
      <Link to="/" className="btn btn--primary">Į pradžią</Link>
    </div>
  )
}

export default function App() {
  return (
    <BrowserRouter>
      <ToastProvider>
        <AuthProvider>
          <Routes>
            <Route element={<Layout />}>
              <Route index element={<Home />} />
              <Route path="login" element={<LoginPage />} />
              <Route path="register" element={<RegisterPage />} />
              <Route path="modules" element={<RequireAuth><ModulesPage /></RequireAuth>} />
              <Route path="modules/:moduleId" element={<RequireAuth><ModulePage /></RequireAuth>} />
              <Route path="modules/:moduleId/students/:studentId" element={<RequireAuth><StudentGradesPage /></RequireAuth>} />
              <Route path="children" element={<RequireAuth roles={['Parent']}><ChildrenPage /></RequireAuth>} />
              <Route path="children/:studentId" element={<RequireAuth roles={['Parent', 'Admin']}><ChildSummaryPage /></RequireAuth>} />
              <Route path="profile" element={<RequireAuth><ProfilePage /></RequireAuth>} />
              <Route path="admin/users" element={<RequireAuth roles={['Admin']}><UsersPage /></RequireAuth>} />
              <Route path="*" element={<NotFoundPage />} />
            </Route>
          </Routes>
        </AuthProvider>
      </ToastProvider>
    </BrowserRouter>
  )
}
