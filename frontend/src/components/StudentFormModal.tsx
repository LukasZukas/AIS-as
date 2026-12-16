import { useState, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import { studentsApi, type StudentInput } from '../api/endpoints'
import { Field } from './FormField'
import { Modal } from './Modal'
import { errorMessage, useToast } from './Toast'

/** Add a student to a module, or edit a student's name and e-mail. */
export function StudentFormModal({ moduleId, student, onClose, onSaved }: {
  moduleId: number
  student?: { studentId: number; firstName: string; lastName: string; email: string }
  onClose: () => void
  onSaved: () => void
}) {
  const toast = useToast()
  const [form, setForm] = useState<StudentInput>({
    firstName: student?.firstName ?? '',
    lastName: student?.lastName ?? '',
    email: student?.email ?? '',
  })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [busy, setBusy] = useState(false)

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    const local: Record<string, string> = {}
    if (!form.firstName.trim()) local.firstName = 'Įveskite vardą.'
    if (!form.lastName.trim()) local.lastName = 'Įveskite pavardę.'
    if (!/^\S+@\S+\.\S+$/.test(form.email)) local.email = 'Įveskite teisingą el. paštą.'
    setErrors(local)
    if (Object.keys(local).length) return

    setBusy(true)
    try {
      if (student) await studentsApi.update(moduleId, student.studentId, form)
      else await studentsApi.create(moduleId, form)
      toast.success(student ? 'Studento duomenys atnaujinti.' : 'Studentas pridėtas prie modulio.')
      onSaved()
    } catch (err) {
      if (err instanceof ApiError && err.status === 409)
        setErrors({ email: student ? 'Šį el. paštą jau naudoja kitas studentas.' : 'Šis studentas jau yra modulyje.' })
      else if (err instanceof ApiError && Object.keys(err.fieldErrors).length) setErrors(err.fieldErrors)
      else toast.error(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={student ? 'Redaguoti studentą' : 'Pridėti studentą'}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn btn--ghost" onClick={onClose}>Atšaukti</button>
          <button type="submit" form="student-form" className="btn btn--primary" disabled={busy}>
            {busy ? 'Saugoma...' : 'Išsaugoti'}
          </button>
        </>
      }
    >
      <form id="student-form" className="form" onSubmit={onSubmit} noValidate>
        {!student && <p className="muted">Jei studentas su šiuo el. paštu jau yra sistemoje, jis bus priskirtas moduliui.</p>}
        <div className="form__row">
          <Field label="Vardas" htmlFor="s-first" error={errors.firstName}>
            <input id="s-first" maxLength={100} value={form.firstName} onChange={(e) => setForm({ ...form, firstName: e.target.value })} />
          </Field>
          <Field label="Pavardė" htmlFor="s-last" error={errors.lastName}>
            <input id="s-last" maxLength={100} value={form.lastName} onChange={(e) => setForm({ ...form, lastName: e.target.value })} />
          </Field>
        </div>
        <Field label="El. paštas" htmlFor="s-email" error={errors.email}>
          <input id="s-email" type="email" maxLength={200} value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
        </Field>
      </form>
    </Modal>
  )
}
