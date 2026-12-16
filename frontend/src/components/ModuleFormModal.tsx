import { useEffect, useState, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import { modulesApi, usersApi, type ModuleInput } from '../api/endpoints'
import type { Module, User } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { Field } from './FormField'
import { Modal } from './Modal'
import { errorMessage, useToast } from './Toast'

/** Create or edit a module. Only an admin chooses the lecturer; a lecturer's module is their own. */
export function ModuleFormModal({ module, onClose, onSaved }: {
  module?: Module
  onClose: () => void
  onSaved: (module: Module) => void
}) {
  const { user } = useAuth()
  const toast = useToast()
  const isAdmin = user?.role === 'Admin'
  const [form, setForm] = useState<ModuleInput>({
    name: module?.name ?? '',
    code: module?.code ?? '',
    description: module?.description ?? '',
    credits: module?.credits ?? 5,
    lecturerId: module?.lecturerId ?? null,
  })
  const [lecturers, setLecturers] = useState<User[]>([])
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (isAdmin) usersApi.list('Lecturer').then(setLecturers).catch(() => setLecturers([]))
  }, [isAdmin])

  const set = <K extends keyof ModuleInput>(key: K, value: ModuleInput[K]) => setForm((f) => ({ ...f, [key]: value }))

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    const local: Record<string, string> = {}
    if (!form.name.trim()) local.name = 'Įveskite pavadinimą.'
    if (!form.code.trim()) local.code = 'Įveskite kodą.'
    if (!(form.credits >= 1 && form.credits <= 60)) local.credits = 'Kreditų skaičius turi būti nuo 1 iki 60.'
    setErrors(local)
    if (Object.keys(local).length) return

    setBusy(true)
    try {
      const input = { ...form, description: form.description?.trim() || null }
      const saved = module ? await modulesApi.update(module.id, input) : await modulesApi.create(input)
      toast.success(module ? 'Modulis atnaujintas.' : 'Modulis sukurtas.')
      onSaved(saved)
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) setErrors({ code: 'Modulis su tokiu kodu jau yra.' })
      else if (err instanceof ApiError && Object.keys(err.fieldErrors).length) setErrors(err.fieldErrors)
      else toast.error(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={module ? 'Redaguoti modulį' : 'Naujas modulis'}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn btn--ghost" onClick={onClose}>Atšaukti</button>
          <button type="submit" form="module-form" className="btn btn--primary" disabled={busy}>
            {busy ? 'Saugoma...' : 'Išsaugoti'}
          </button>
        </>
      }
    >
      <form id="module-form" className="form" onSubmit={onSubmit} noValidate>
        <Field label="Pavadinimas" htmlFor="m-name" error={errors.name}>
          <input id="m-name" maxLength={200} value={form.name} onChange={(e) => set('name', e.target.value)} />
        </Field>
        <div className="form__row">
          <Field label="Kodas" htmlFor="m-code" error={errors.code}>
            <input id="m-code" maxLength={20} value={form.code} onChange={(e) => set('code', e.target.value.toUpperCase())} />
          </Field>
          <Field label="Kreditai" htmlFor="m-credits" error={errors.credits}>
            <input id="m-credits" type="number" min={1} max={60} step={1} value={form.credits}
              onChange={(e) => set('credits', Number(e.target.value))} />
          </Field>
        </div>
        <Field label="Aprašymas" htmlFor="m-description" error={errors.description}>
          <textarea id="m-description" rows={4} maxLength={1000} value={form.description ?? ''}
            onChange={(e) => set('description', e.target.value)} />
        </Field>
        {isAdmin && (
          <Field label="Dėstytojas" htmlFor="m-lecturer" error={errors.lecturerId}>
            <select id="m-lecturer" value={form.lecturerId ?? ''}
              onChange={(e) => set('lecturerId', e.target.value ? Number(e.target.value) : null)}>
              <option value="">– nepriskirtas –</option>
              {lecturers.map((l) => <option key={l.id} value={l.id}>{l.email}</option>)}
            </select>
          </Field>
        )}
      </form>
    </Modal>
  )
}
