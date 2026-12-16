import { useState, type FormEvent, type ReactNode } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { KeyRound, LogIn, Mail, ShieldCheck, UserPlus } from 'lucide-react'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { Field } from '../components/FormField'
import { errorMessage, useToast } from '../components/Toast'
import hero from '../assets/hero.png'
import heroLarge from '../assets/hero@2x.png'

/** Two-column page with the illustration; on small screens the image goes above the form. */
function AuthLayout({ title, subtitle, children }: { title: string; subtitle: string; children: ReactNode }) {
  return (
    <div className="auth">
      <section className="auth__visual">
        <picture>
          <img
            className="auth__image"
            src={hero}
            srcSet={`${hero} 800w, ${heroLarge} 1600w`}
            sizes="(max-width: 768px) 90vw, 45vw"
            alt="Nešiojamas kompiuteris su pažymių vidurkio diagrama ir knygomis"
          />
        </picture>
        <p className="auth__tagline">Moduliai, studentai ir pažymiai vienoje vietoje – dėstytojams ir tėvams.</p>
      </section>
      <section className="auth__panel card">
        <h1>{title}</h1>
        <p className="muted">{subtitle}</p>
        {children}
      </section>
    </div>
  )
}

const demoAccounts = [
  ['Administratorius', 'admin@example.test'],
  ['Dėstytojas', 'lecturer.petraitis@example.test'],
  ['Tėvas', 'andrius.kazlauskas@example.test'],
]
const showDemo = import.meta.env.DEV || import.meta.env.VITE_SHOW_DEMO_ACCOUNTS === 'true'

export function LoginPage() {
  const { user, login, verifyTwoFactor } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [code, setCode] = useState('')
  const [twoFactorToken, setTwoFactorToken] = useState<string | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const target = (location.state as { from?: string } | null)?.from ?? '/'
  if (user) return <Navigate to={target} replace />

  const finish = () => {
    toast.success('Sėkmingai prisijungėte.')
    navigate(target, { replace: true })
  }

  const onLogin = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError('')
    try {
      const result = await login(email, password)
      if (result.done) finish()
      else setTwoFactorToken(result.twoFactorToken)
    } catch (err) {
      setError(err instanceof ApiError && err.status === 401 ? 'Neteisingas el. paštas arba slaptažodis.' : errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  const onVerify = async (e: FormEvent) => {
    e.preventDefault()
    if (!twoFactorToken) return
    setBusy(true)
    setError('')
    try {
      await verifyTwoFactor(twoFactorToken, code)
      finish()
    } catch (err) {
      if (err instanceof ApiError && err.status === 401 && err.title.includes('token')) {
        setTwoFactorToken(null) // the 5-minute intermediate token expired
        setError('Laikas baigėsi. Prisijunkite iš naujo.')
      } else setError(err instanceof ApiError && err.status === 401 ? 'Neteisingas kodas.' : errorMessage(err))
      setCode('')
    } finally {
      setBusy(false)
    }
  }

  if (twoFactorToken)
    return (
      <AuthLayout title="Dviejų faktorių patvirtinimas" subtitle="Įveskite 6 skaitmenų kodą iš Google Authenticator programėlės.">
        <form className="form" onSubmit={onVerify}>
          <Field label="Patvirtinimo kodas" htmlFor="code" error={error}>
            <div className="input-icon">
              <ShieldCheck size={18} aria-hidden />
              <input
                id="code" className="code-input" inputMode="numeric" autoComplete="one-time-code"
                pattern="\d{6}" maxLength={6} required placeholder="123456"
                value={code} onChange={(e) => setCode(e.target.value.replace(/\D/g, ''))}
              />
            </div>
          </Field>
          <button className="btn btn--primary btn--block" disabled={busy || code.length !== 6}>
            {busy ? 'Tikrinama...' : 'Patvirtinti'}
          </button>
          <button type="button" className="btn btn--ghost btn--block" onClick={() => { setTwoFactorToken(null); setCode(''); setError('') }}>
            Grįžti
          </button>
        </form>
      </AuthLayout>
    )

  return (
    <AuthLayout title="Prisijungimas" subtitle="Prisijunkite prie AISas paskyros.">
      <form className="form" onSubmit={onLogin}>
        <Field label="El. paštas" htmlFor="email">
          <div className="input-icon">
            <Mail size={18} aria-hidden />
            <input id="email" type="email" autoComplete="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
        </Field>
        <Field label="Slaptažodis" htmlFor="password" error={error}>
          <div className="input-icon">
            <KeyRound size={18} aria-hidden />
            <input id="password" type="password" autoComplete="current-password" required value={password} onChange={(e) => setPassword(e.target.value)} />
          </div>
        </Field>
        <button className="btn btn--primary btn--block" disabled={busy}>
          <LogIn size={18} aria-hidden /> {busy ? 'Jungiamasi...' : 'Prisijungti'}
        </button>
      </form>
      <p className="auth__switch">Neturite paskyros? <Link to="/register">Registruokitės</Link></p>
      {showDemo && (
        <details className="demo">
          <summary>Demonstracinės paskyros (slaptažodis Password123!)</summary>
          <ul>
            {demoAccounts.map(([role, mail]) => (
              <li key={mail}>
                <button type="button" className="link-button" onClick={() => { setEmail(mail); setPassword('Password123!') }}>
                  {role}: {mail}
                </button>
              </li>
            ))}
          </ul>
        </details>
      )}
    </AuthLayout>
  )
}

export function RegisterPage() {
  const { user, register } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [confirm, setConfirm] = useState('')
  const [accepted, setAccepted] = useState(false)
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [busy, setBusy] = useState(false)

  if (user) return <Navigate to="/" replace />

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    const local: Record<string, string> = {}
    if (password.length < 8) local.password = 'Slaptažodis turi būti bent 8 simbolių.'
    if (password !== confirm) local.confirm = 'Slaptažodžiai nesutampa.'
    setErrors(local)
    if (Object.keys(local).length) return

    setBusy(true)
    try {
      await register(email, password)
      toast.success('Paskyra sukurta. Administratorius susies ją su jūsų vaikais.')
      navigate('/', { replace: true })
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) setErrors({ email: 'Šis el. paštas jau užregistruotas.' })
      else if (err instanceof ApiError && Object.keys(err.fieldErrors).length) setErrors(err.fieldErrors)
      else toast.error(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthLayout title="Registracija" subtitle="Sukurkite tėvo (globėjo) paskyrą vaiko pažymiams peržiūrėti.">
      <form className="form" onSubmit={onSubmit} noValidate>
        <Field label="El. paštas" htmlFor="email" error={errors.email}>
          <div className="input-icon">
            <Mail size={18} aria-hidden />
            <input id="email" type="email" autoComplete="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
        </Field>
        <Field label="Slaptažodis" htmlFor="password" error={errors.password} hint="Bent 8 simboliai.">
          <div className="input-icon">
            <KeyRound size={18} aria-hidden />
            <input id="password" type="password" autoComplete="new-password" required value={password} onChange={(e) => setPassword(e.target.value)} />
          </div>
        </Field>
        <Field label="Pakartokite slaptažodį" htmlFor="confirm" error={errors.confirm}>
          <div className="input-icon">
            <KeyRound size={18} aria-hidden />
            <input id="confirm" type="password" autoComplete="new-password" required value={confirm} onChange={(e) => setConfirm(e.target.value)} />
          </div>
        </Field>
        <label className="checkbox">
          <input type="checkbox" checked={accepted} onChange={(e) => setAccepted(e.target.checked)} />
          <span>Sutinku, kad mano el. paštas būtų naudojamas prisijungimui.</span>
        </label>
        <button className="btn btn--primary btn--block" disabled={busy || !accepted}>
          <UserPlus size={18} aria-hidden /> {busy ? 'Kuriama...' : 'Registruotis'}
        </button>
      </form>
      <p className="auth__switch">Jau turite paskyrą? <Link to="/login">Prisijunkite</Link></p>
    </AuthLayout>
  )
}
