import { useEffect, useState } from 'react'
import { Link2, ShieldCheck, ShieldOff, UserPlus, X } from 'lucide-react'
import { modulesApi, studentsApi, usersApi } from '../api/endpoints'
import type { Module, Role, Student, User } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { ErrorState, Spinner } from '../components/Feedback'
import { Field } from '../components/FormField'
import { roleNames } from '../components/Layout'
import { ConfirmDialog, Modal } from '../components/Modal'
import { errorMessage, useToast } from '../components/Toast'
import { useAsync } from '../hooks'

const roles: Role[] = ['Admin', 'Lecturer', 'Parent']

/** Admin: users, their roles, parent-child links and 2FA reset. */
export function UsersPage() {
  const { user: me } = useAuth()
  const toast = useToast()
  const [roleFilter, setRoleFilter] = useState<Role | ''>('')
  const { data: users, error, loading, reload } = useAsync(() => usersApi.list(roleFilter), [roleFilter])
  const [linkFor, setLinkFor] = useState<User | null>(null)
  const [roleChange, setRoleChange] = useState<{ user: User; role: Role } | null>(null)
  const [resetFor, setResetFor] = useState<User | null>(null)
  const [busy, setBusy] = useState(false)

  const run = async (action: () => Promise<unknown>, message: string) => {
    setBusy(true)
    try {
      await action()
      toast.success(message)
      await reload()
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setBusy(false)
      setRoleChange(null)
      setResetFor(null)
    }
  }

  return (
    <div className="page">
      <div className="page__header">
        <div>
          <h1><ShieldCheck size={28} aria-hidden /> Naudotojai</h1>
          <p className="muted">Rolės, tėvų ir vaikų susiejimas, 2FA atstatymas.</p>
        </div>
      </div>

      <fieldset className="segmented" aria-label="Filtruoti pagal rolę">
        {(['', ...roles] as const).map((r) => (
          <label key={r || 'all'} className={roleFilter === r ? 'is-selected' : ''}>
            <input type="radio" name="role-filter" value={r} checked={roleFilter === r} onChange={() => setRoleFilter(r)} />
            {r ? roleNames[r] : 'Visi'}
          </label>
        ))}
      </fieldset>

      {loading && !users ? <Spinner /> : error || !users ? <ErrorState message={errorMessage(error)} onRetry={reload} /> : (
        <div className="table table--users card">
          <div className="table__row table__head" role="row">
            <span>Naudotojas</span><span>Rolė</span><span>Vaikai</span><span className="table__actions">2FA</span>
          </div>
          {users.map((u) => (
            <div key={u.id} className="table__row" role="row">
              <span className="table__student"><strong>{u.email}</strong><span className="muted">ID {u.id}</span></span>
              <span data-label="Rolė">
                <select aria-label={`Rolė: ${u.email}`} value={u.role} disabled={u.id === me?.id}
                  onChange={(e) => setRoleChange({ user: u, role: e.target.value as Role })}>
                  {roles.map((r) => <option key={r} value={r}>{roleNames[r]}</option>)}
                </select>
              </span>
              <span data-label="Vaikai" className="chips">
                {u.role === 'Parent' ? (
                  <>
                    {u.children.map((c) => (
                      <span key={c.id} className="chip">
                        {c.firstName} {c.lastName}
                        <button className="chip__remove" aria-label={`Atsieti ${c.firstName}`} disabled={busy}
                          onClick={() => run(() => usersApi.removeChild(u.id, c.id), 'Vaikas atsietas.')}><X size={14} /></button>
                      </span>
                    ))}
                    <button className="btn btn--ghost btn--sm" onClick={() => setLinkFor(u)}><Link2 size={14} aria-hidden /> Priskirti</button>
                  </>
                ) : <span className="muted">–</span>}
              </span>
              <span className="table__actions">
                {u.twoFactorEnabled ? (
                  <button className="btn btn--danger-ghost btn--sm" onClick={() => setResetFor(u)}><ShieldOff size={14} aria-hidden /> Išjungti</button>
                ) : <span className="muted">Išjungta</span>}
              </span>
            </div>
          ))}
        </div>
      )}

      {roleChange && (
        <ConfirmDialog
          title="Pakeisti rolę?"
          message={`${roleChange.user.email} taps: ${roleNames[roleChange.role]}. Naudotojas bus atjungtas ir turės prisijungti iš naujo.`}
          confirmLabel="Pakeisti" busy={busy}
          onConfirm={() => run(() => usersApi.changeRole(roleChange.user.id, roleChange.role), 'Rolė pakeista.')}
          onClose={() => setRoleChange(null)}
        />
      )}
      {resetFor && (
        <ConfirmDialog
          title="Išjungti 2FA?"
          message={`${resetFor.email} galės prisijungti tik su slaptažodžiu (pvz., praradus telefoną).`}
          confirmLabel="Išjungti" busy={busy}
          onConfirm={() => run(() => usersApi.resetTwoFactor(resetFor.id), '2FA išjungta.')}
          onClose={() => setResetFor(null)}
        />
      )}
      {linkFor && <LinkChildModal parent={linkFor} onClose={() => setLinkFor(null)} onLinked={() => { setLinkFor(null); void reload() }} />}
    </div>
  )
}

/** Pick a module, then a student of that module, and link them to the parent. */
function LinkChildModal({ parent, onClose, onLinked }: { parent: User; onClose: () => void; onLinked: () => void }) {
  const toast = useToast()
  const [modules, setModules] = useState<Module[]>([])
  const [students, setStudents] = useState<Student[]>([])
  const [moduleId, setModuleId] = useState<number | ''>('')
  const [studentId, setStudentId] = useState<number | ''>('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    modulesApi.list({ pageSize: 100 }).then((p) => setModules(p.items)).catch((err) => toast.error(errorMessage(err)))
  }, [toast])

  useEffect(() => {
    setStudentId('')
    setStudents([])
    if (moduleId) studentsApi.list(moduleId, { pageSize: 100 }).then((p) => setStudents(p.items)).catch((err) => toast.error(errorMessage(err)))
  }, [moduleId, toast])

  const onSubmit = async () => {
    if (!studentId) return
    setBusy(true)
    try {
      await usersApi.addChild(parent.id, studentId)
      toast.success('Vaikas priskirtas.')
      onLinked()
    } catch (err) {
      toast.error(errorMessage(err))
      setBusy(false)
    }
  }

  return (
    <Modal
      title={`Priskirti vaiką: ${parent.email}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn btn--ghost" onClick={onClose}>Atšaukti</button>
          <button className="btn btn--primary" disabled={!studentId || busy} onClick={onSubmit}>
            <UserPlus size={16} aria-hidden /> {busy ? 'Priskiriama...' : 'Priskirti'}
          </button>
        </>
      }
    >
      <div className="form">
        <Field label="Modulis" htmlFor="l-module" hint="Pasirinkite modulį, kurį lanko vaikas.">
          <select id="l-module" value={moduleId} onChange={(e) => setModuleId(e.target.value ? Number(e.target.value) : '')}>
            <option value="">– pasirinkite –</option>
            {modules.map((m) => <option key={m.id} value={m.id}>{m.code} {m.name}</option>)}
          </select>
        </Field>
        <Field label="Studentas" htmlFor="l-student">
          <select id="l-student" value={studentId} disabled={!moduleId} onChange={(e) => setStudentId(e.target.value ? Number(e.target.value) : '')}>
            <option value="">– pasirinkite –</option>
            {students.filter((s) => !parent.children.some((c) => c.id === s.id)).map((s) => (
              <option key={s.id} value={s.id}>{s.lastName} {s.firstName} ({s.email})</option>
            ))}
          </select>
        </Field>
      </div>
    </Modal>
  )
}
