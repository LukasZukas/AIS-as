import { useState, type FormEvent } from 'react'
import { Trash2 } from 'lucide-react'
import { ApiError } from '../api/client'
import { gradesApi } from '../api/endpoints'
import type { GradebookGrade } from '../api/types'
import { Field } from './FormField'
import { ConfirmDialog, Modal } from './Modal'
import { errorMessage, useToast } from './Toast'

const today = () => new Date().toISOString().slice(0, 10)

/** Create, edit or delete a grade. The value is picked with radio buttons 1-10, the date with a date picker. */
export function GradeFormModal({ moduleId, studentId, studentName, grade, onClose, onSaved }: {
  moduleId: number
  studentId: number
  studentName: string
  grade?: GradebookGrade
  onClose: () => void
  onSaved: () => void
}) {
  const toast = useToast()
  const [value, setValue] = useState<number | null>(grade?.value ?? null)
  const [date, setDate] = useState(grade ? grade.date.slice(0, 10) : today())
  const [comment, setComment] = useState(grade?.comment ?? '')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    if (value === null) return setError('Pasirinkite pažymį.')
    setBusy(true)
    try {
      const input = { value, date: date || null, comment: comment.trim() || null }
      if (grade) await gradesApi.update(moduleId, studentId, grade.id, input)
      else await gradesApi.create(moduleId, studentId, input)
      toast.success(grade ? 'Pažymys atnaujintas.' : 'Pažymys įrašytas.')
      onSaved()
    } catch (err) {
      setError(err instanceof ApiError && err.status === 422 ? 'Pažymys turi būti nuo 1 iki 10.' : errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  const onDelete = async () => {
    if (!grade) return
    setBusy(true)
    try {
      await gradesApi.remove(moduleId, studentId, grade.id)
      toast.success('Pažymys ištrintas.')
      onSaved()
    } catch (err) {
      toast.error(errorMessage(err))
      setBusy(false)
    }
  }

  if (confirmDelete)
    return (
      <ConfirmDialog
        title="Ištrinti pažymį?"
        message={`Pažymys ${grade?.value} (${studentName}) bus ištrintas visam laikui.`}
        busy={busy}
        onConfirm={onDelete}
        onClose={() => setConfirmDelete(false)}
      />
    )

  return (
    <Modal
      title={grade ? 'Redaguoti pažymį' : 'Įrašyti pažymį'}
      onClose={onClose}
      footer={
        <>
          {grade && (
            <button type="button" className="btn btn--danger-ghost footer-left" onClick={() => setConfirmDelete(true)}>
              <Trash2 size={16} aria-hidden /> Ištrinti
            </button>
          )}
          <button type="button" className="btn btn--ghost" onClick={onClose}>Atšaukti</button>
          <button type="submit" form="grade-form" className="btn btn--primary" disabled={busy}>
            {busy ? 'Saugoma...' : 'Išsaugoti'}
          </button>
        </>
      }
    >
      <form id="grade-form" className="form" onSubmit={onSubmit}>
        <p className="muted">Studentas: <strong>{studentName}</strong></p>
        <fieldset className="field">
          <legend>Pažymys</legend>
          <div className="grade-picker" role="radiogroup">
            {Array.from({ length: 10 }, (_, i) => i + 1).map((v) => (
              <label key={v} className={`grade-picker__option ${value === v ? 'is-selected' : ''}`}>
                <input type="radio" name="grade-value" value={v} checked={value === v} onChange={() => { setValue(v); setError('') }} />
                <span>{v}</span>
              </label>
            ))}
          </div>
          {error && <span className="field__error">{error}</span>}
        </fieldset>
        <Field label="Data" htmlFor="g-date">
          <input id="g-date" type="date" max={today()} value={date} onChange={(e) => setDate(e.target.value)} />
        </Field>
        <Field label="Komentaras" htmlFor="g-comment" hint="Pvz., už ką parašytas pažymys.">
          <textarea id="g-comment" rows={3} maxLength={500} value={comment} onChange={(e) => setComment(e.target.value)} />
        </Field>
      </form>
    </Modal>
  )
}
