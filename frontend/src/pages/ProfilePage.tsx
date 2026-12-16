import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { CalendarDays, LogOut, Mail, ShieldCheck, ShieldOff, Smartphone, UserRound } from 'lucide-react'
import { ApiError, setSession } from '../api/client'
import { authApi } from '../api/endpoints'
import type { TwoFactorSetup } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { formatDate } from '../components/Feedback'
import { Field } from '../components/FormField'
import { roleNames } from '../components/Layout'
import { ConfirmDialog, Modal } from '../components/Modal'
import { errorMessage, useToast } from '../components/Toast'

export function ProfilePage() {
  const { user, reloadUser } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const [twoFactorDialog, setTwoFactorDialog] = useState<'enable' | 'disable' | null>(null)
  const [confirmLogoutAll, setConfirmLogoutAll] = useState(false)
  if (!user) return null

  const logoutAll = async () => {
    try {
      await authApi.logoutAll()
    } catch (err) {
      toast.error(errorMessage(err))
    }
    setSession(null)
    toast.success('Atsijungėte visuose įrenginiuose.')
    navigate('/login')
  }

  return (
    <div className="page page--narrow">
      <div className="page__header">
        <h1><UserRound size={28} aria-hidden /> Mano paskyra</h1>
      </div>

      <section className="card profile">
        <span className="avatar avatar--lg">{user.email[0].toUpperCase()}</span>
        <dl>
          <dt><Mail size={16} aria-hidden /> El. paštas</dt><dd>{user.email}</dd>
          <dt><ShieldCheck size={16} aria-hidden /> Rolė</dt><dd><span className={`badge badge--${user.role.toLowerCase()}`}>{roleNames[user.role]}</span></dd>
          <dt><CalendarDays size={16} aria-hidden /> Sukurta</dt><dd>{formatDate(user.createdAt)}</dd>
        </dl>
      </section>

      {user.role === 'Parent' && (
        <section className="card">
          <h2>Susieti vaikai</h2>
          {user.children.length === 0
            ? <p className="muted">Vaikų dar nepriskirta. Kreipkitės į administratorių.</p>
            : <ul className="plain-list">{user.children.map((c) => <li key={c.id}>{c.firstName} {c.lastName} <span className="muted">({c.email})</span></li>)}</ul>}
        </section>
      )}

      <section className="card two-factor">
        <div>
          <h2><Smartphone size={22} aria-hidden /> Dviejų faktorių autentifikacija</h2>
          <p className="muted">
            {user.twoFactorEnabled
              ? 'Įjungta. Prisijungiant reikės kodo iš Google Authenticator programėlės.'
              : 'Išjungta. Įjunkite, kad prisijungiant būtų prašoma ir kodo iš telefono.'}
          </p>
        </div>
        {user.twoFactorEnabled ? (
          <button className="btn btn--danger-ghost" onClick={() => setTwoFactorDialog('disable')}><ShieldOff size={18} aria-hidden /> Išjungti</button>
        ) : (
          <button className="btn btn--primary" onClick={() => setTwoFactorDialog('enable')}><ShieldCheck size={18} aria-hidden /> Įjungti 2FA</button>
        )}
      </section>

      <section className="card two-factor">
        <div>
          <h2><LogOut size={22} aria-hidden /> Sesijos</h2>
          <p className="muted">Atjungia visus įrenginius, kuriuose esate prisijungę.</p>
        </div>
        <button className="btn btn--ghost" onClick={() => setConfirmLogoutAll(true)}>Atsijungti visur</button>
      </section>

      {twoFactorDialog && (
        <TwoFactorModal
          mode={twoFactorDialog}
          onClose={() => setTwoFactorDialog(null)}
          onDone={async () => { setTwoFactorDialog(null); await reloadUser() }}
        />
      )}
      {confirmLogoutAll && (
        <ConfirmDialog title="Atsijungti visuose įrenginiuose?" message="Reikės prisijungti iš naujo visuose įrenginiuose, taip pat ir šiame."
          confirmLabel="Atsijungti" onConfirm={logoutAll} onClose={() => setConfirmLogoutAll(false)} />
      )}
    </div>
  )
}

/** Enable: get a QR code, scan it, confirm with the first code. Disable: confirm with a current code. */
function TwoFactorModal({ mode, onClose, onDone }: { mode: 'enable' | 'disable'; onClose: () => void; onDone: () => void }) {
  const toast = useToast()
  const [setup, setSetup] = useState<TwoFactorSetup | null>(null)
  const [code, setCode] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const start = async () => {
    setBusy(true)
    try {
      setSetup(await authApi.setupTwoFactor())
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError('')
    try {
      if (mode === 'enable') await authApi.enableTwoFactor(code)
      else await authApi.disableTwoFactor(code)
      toast.success(mode === 'enable' ? 'Dviejų faktorių autentifikacija įjungta.' : 'Dviejų faktorių autentifikacija išjungta.')
      onDone()
    } catch (err) {
      setError(err instanceof ApiError && err.status === 422 ? 'Neteisingas kodas. Palaukite naujo kodo ir bandykite dar kartą.' : errorMessage(err))
      setCode('')
    } finally {
      setBusy(false)
    }
  }

  const codeForm = (
    <form id="two-factor-form" className="form" onSubmit={onSubmit}>
      <Field label="Kodas iš programėlės" htmlFor="tf-code" error={error}>
        <input id="tf-code" className="code-input" inputMode="numeric" autoComplete="one-time-code" maxLength={6}
          placeholder="123456" value={code} onChange={(e) => setCode(e.target.value.replace(/\D/g, ''))} />
      </Field>
    </form>
  )

  return (
    <Modal
      title={mode === 'enable' ? 'Įjungti 2FA' : 'Išjungti 2FA'}
      onClose={onClose}
      footer={
        <>
          <button className="btn btn--ghost" onClick={onClose}>Atšaukti</button>
          {mode === 'enable' && !setup
            ? <button className="btn btn--primary" onClick={start} disabled={busy}>{busy ? 'Ruošiama...' : 'Tęsti'}</button>
            : <button type="submit" form="two-factor-form" className="btn btn--primary" disabled={busy || code.length !== 6}>
                {busy ? 'Tikrinama...' : mode === 'enable' ? 'Įjungti' : 'Išjungti'}
              </button>}
        </>
      }
    >
      {mode === 'disable' ? (
        <>
          <p>Įveskite dabartinį kodą iš Google Authenticator.</p>
          {codeForm}
        </>
      ) : !setup ? (
        <ol className="steps">
          <li>Įsidiekite <strong>Google Authenticator</strong> (arba kitą TOTP programėlę) telefone.</li>
          <li>Nuskaitykite QR kodą, kurį parodysime kitame žingsnyje.</li>
          <li>Įveskite programėlės rodomą 6 skaitmenų kodą.</li>
        </ol>
      ) : (
        <div className="qr">
          <img className="qr__image" src={setup.qrCodeDataUri} alt="QR kodas Google Authenticator programėlei" />
          <p className="muted">Negalite nuskaityti? Įveskite raktą ranka:</p>
          <code className="qr__secret">{setup.secret.match(/.{1,4}/g)?.join(' ')}</code>
          {codeForm}
        </div>
      )}
    </Modal>
  )
}
