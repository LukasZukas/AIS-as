import { useEffect, useState } from 'react'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { BookOpen, FileCode2, GraduationCap, LogOut, Menu, ShieldCheck, UserRound, Users, X } from 'lucide-react'
import { API_URL } from '../api/client'
import type { Role } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { useToast } from './Toast'
import logo from '../assets/logo.svg'

const roleNames: Record<Role, string> = { Admin: 'Administratorius', Lecturer: 'Dėstytojas', Parent: 'Tėvas' }

/** Header with navigation (hamburger menu on small screens), page content and footer. */
export function Layout() {
  const { user, logout } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const location = useLocation()
  const [menuOpen, setMenuOpen] = useState(false)

  // Close the mobile menu after navigating.
  useEffect(() => setMenuOpen(false), [location.pathname])

  const onLogout = async () => {
    await logout().catch(() => undefined)
    toast.success('Atsijungėte.')
    navigate('/login')
  }

  const links = user
    ? [
        ...(user.role === 'Parent' ? [{ to: '/children', label: 'Mano vaikai', icon: Users }] : []),
        { to: '/modules', label: 'Moduliai', icon: BookOpen },
        ...(user.role === 'Admin' ? [{ to: '/admin/users', label: 'Naudotojai', icon: ShieldCheck }] : []),
        { to: '/profile', label: 'Profilis', icon: UserRound },
      ]
    : []

  return (
    <div className="app">
      <header className="header">
        <div className="header__inner container">
          <NavLink to="/" className="brand">
            <img src={logo} alt="" className="brand__logo" />
            <span>AISas</span>
          </NavLink>

          {user && (
            <>
              <button
                className="hamburger"
                aria-label={menuOpen ? 'Uždaryti meniu' : 'Atidaryti meniu'}
                aria-expanded={menuOpen}
                aria-controls="main-nav"
                onClick={() => setMenuOpen((o) => !o)}
              >
                {menuOpen ? <X size={24} /> : <Menu size={24} />}
              </button>

              <nav id="main-nav" className={`nav ${menuOpen ? 'nav--open' : ''}`}>
                {links.map(({ to, label, icon: Icon }) => (
                  <NavLink key={to} to={to} className="nav__link">
                    <Icon size={18} aria-hidden />
                    <span>{label}</span>
                  </NavLink>
                ))}
                <div className="nav__user">
                  <span className="nav__email">{user.email}</span>
                  <span className={`badge badge--${user.role.toLowerCase()}`}>{roleNames[user.role]}</span>
                </div>
                <button className="nav__link nav__logout" onClick={onLogout}>
                  <LogOut size={18} aria-hidden />
                  <span>Atsijungti</span>
                </button>
              </nav>
            </>
          )}
        </div>
      </header>

      <main className="main container">
        <Outlet />
      </main>

      <footer className="footer">
        <div className="footer__inner container">
          <span className="footer__brand">
            <GraduationCap size={18} aria-hidden /> AISas – akademinė informacinė sistema
          </span>
          <span className="muted">© {new Date().getFullYear()} AISas</span>
          <a href={`${API_URL}/docs`} target="_blank" rel="noreferrer" className="footer__link">
            <FileCode2 size={16} aria-hidden /> API specifikacija
          </a>
        </div>
      </footer>
    </div>
  )
}

export { roleNames }
