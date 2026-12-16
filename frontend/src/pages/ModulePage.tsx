import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ArrowLeft, BookOpen, ClipboardList, GraduationCap, Pencil, Plus, Trash2, UserMinus, UserPlus, UserRound, Users } from 'lucide-react'
import { modulesApi, studentsApi } from '../api/endpoints'
import { hasLink, type GradebookGrade, type GradebookStudent, type Module } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { EmptyState, ErrorState, formatAverage, formatDate, GradeChip, Spinner } from '../components/Feedback'
import { GradeFormModal } from '../components/GradeFormModal'
import { ConfirmDialog } from '../components/Modal'
import { ModuleFormModal } from '../components/ModuleFormModal'
import { StudentFormModal } from '../components/StudentFormModal'
import { errorMessage, useToast } from '../components/Toast'
import { useAsync } from '../hooks'

type Dialog =
  | { kind: 'edit-module' }
  | { kind: 'delete-module' }
  | { kind: 'add-student' }
  | { kind: 'edit-student'; student: GradebookStudent }
  | { kind: 'remove-student'; student: GradebookStudent }
  | { kind: 'grade'; student: GradebookStudent; grade?: GradebookGrade }

/** One module: its details, and for its lecturer the gradebook with students and grades. */
export function ModulePage() {
  const moduleId = Number(useParams().moduleId)
  const { user } = useAuth()
  const { data: module, setData: setModule, error, loading, reload } = useAsync(() => modulesApi.get(moduleId), [moduleId])

  if (loading && !module) return <Spinner />
  if (error || !module) return <ErrorState message={errorMessage(error)} onRetry={reload} />

  return (
    <div className="page">
      <Link to="/modules" className="back-link"><ArrowLeft size={16} aria-hidden /> Visi moduliai</Link>
      <ModuleHeader module={module} onChanged={setModule} />
      {hasLink(module, 'gradebook') ? (
        <GradebookSection moduleId={moduleId} />
      ) : user?.role === 'Parent' ? (
        <ChildrenInModule moduleId={moduleId} />
      ) : (
        <div className="card notice">Šio modulio studentus ir pažymius mato tik modulio dėstytojas.</div>
      )}
    </div>
  )
}

function ModuleHeader({ module, onChanged }: { module: Module; onChanged: (m: Module) => void }) {
  const toast = useToast()
  const navigate = useNavigate()
  const [dialog, setDialog] = useState<'edit' | 'delete' | null>(null)
  const [busy, setBusy] = useState(false)

  const onDelete = async () => {
    setBusy(true)
    try {
      await modulesApi.remove(module.id)
      toast.success('Modulis ištrintas.')
      navigate('/modules')
    } catch (err) {
      toast.error(errorMessage(err))
      setBusy(false)
    }
  }

  return (
    <section className="card module-header">
      <div className="module-header__main">
        <span className="badge badge--code">{module.code}</span>
        <h1><BookOpen size={26} aria-hidden /> {module.name}</h1>
        <p className="muted">{module.description ?? 'Aprašymo nėra.'}</p>
        <div className="meta">
          <span><GraduationCap size={16} aria-hidden /> {module.credits} kreditai</span>
          <span><UserRound size={16} aria-hidden /> {module.lecturerEmail ?? 'Dėstytojas nepriskirtas'}</span>
        </div>
      </div>
      {(hasLink(module, 'update') || hasLink(module, 'delete')) && (
        <div className="module-header__actions">
          {hasLink(module, 'update') && (
            <button className="btn btn--ghost" onClick={() => setDialog('edit')}><Pencil size={16} aria-hidden /> Redaguoti</button>
          )}
          {hasLink(module, 'delete') && (
            <button className="btn btn--danger-ghost" onClick={() => setDialog('delete')}><Trash2 size={16} aria-hidden /> Ištrinti</button>
          )}
        </div>
      )}
      {dialog === 'edit' && (
        <ModuleFormModal module={module} onClose={() => setDialog(null)} onSaved={(m) => { onChanged(m); setDialog(null) }} />
      )}
      {dialog === 'delete' && (
        <ConfirmDialog
          title="Ištrinti modulį?"
          message={`Modulis „${module.name}" bus ištrintas kartu su visais studentų priskyrimais ir pažymiais.`}
          busy={busy}
          onConfirm={onDelete}
          onClose={() => setDialog(null)}
        />
      )}
    </section>
  )
}

function GradebookSection({ moduleId }: { moduleId: number }) {
  const toast = useToast()
  const { data: book, error, loading, reload } = useAsync(() => modulesApi.gradebook(moduleId), [moduleId])
  const [dialog, setDialog] = useState<Dialog | null>(null)
  const [busy, setBusy] = useState(false)

  const close = () => setDialog(null)
  const saved = () => { setDialog(null); void reload() }
  const name = (s: GradebookStudent) => `${s.firstName} ${s.lastName}`

  const removeStudent = async (s: GradebookStudent) => {
    setBusy(true)
    try {
      await studentsApi.remove(moduleId, s.studentId)
      toast.success(`${name(s)} pašalintas iš modulio.`)
      saved()
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  if (loading && !book) return <Spinner label="Kraunamas žurnalas..." />
  if (error || !book) return <ErrorState message={errorMessage(error)} onRetry={reload} />

  return (
    <section className="gradebook">
      <div className="stats">
        <div className="stat card"><Users size={22} aria-hidden /><div><strong>{book.studentCount}</strong><span>studentų</span></div></div>
        <div className="stat card"><ClipboardList size={22} aria-hidden /><div><strong>{book.gradeCount}</strong><span>pažymių</span></div></div>
        <div className="stat card"><GraduationCap size={22} aria-hidden /><div><strong>{formatAverage(book.average)}</strong><span>vidurkis</span></div></div>
      </div>

      <div className="section-header">
        <h2>Studentai ir pažymiai</h2>
        <button className="btn btn--primary" onClick={() => setDialog({ kind: 'add-student' })}>
          <UserPlus size={18} aria-hidden /> Pridėti studentą
        </button>
      </div>

      {book.students.length === 0 ? (
        <EmptyState title="Modulyje dar nėra studentų">Pridėkite pirmąjį studentą.</EmptyState>
      ) : (
        <div className="table card">
          <div className="table__row table__head" role="row">
            <span>Studentas</span><span>Pažymiai</span><span>Vidurkis</span><span className="table__actions">Veiksmai</span>
          </div>
          {book.students.map((s) => (
            <div className="table__row" role="row" key={s.studentId}>
              <span className="table__student">
                <Link to={`/modules/${moduleId}/students/${s.studentId}`}><strong>{name(s)}</strong></Link>
                <span className="muted">{s.email}</span>
              </span>
              <span className="grade-list" data-label="Pažymiai">
                {s.grades.length === 0 && <span className="muted">Pažymių nėra</span>}
                {s.grades.map((g) => (
                  <GradeChip key={g.id} value={g.value} title={`${formatDate(g.date)}${g.comment ? ` – ${g.comment}` : ''}`}
                    onClick={() => setDialog({ kind: 'grade', student: s, grade: g })} />
                ))}
              </span>
              <span data-label="Vidurkis"><strong>{formatAverage(s.average)}</strong></span>
              <span className="table__actions">
                <button className="icon-button icon-button--primary" title="Įrašyti pažymį" aria-label={`Įrašyti pažymį: ${name(s)}`}
                  onClick={() => setDialog({ kind: 'grade', student: s })}><Plus size={18} /></button>
                <button className="icon-button" title="Redaguoti studentą" aria-label={`Redaguoti: ${name(s)}`}
                  onClick={() => setDialog({ kind: 'edit-student', student: s })}><Pencil size={18} /></button>
                <button className="icon-button icon-button--danger" title="Pašalinti iš modulio" aria-label={`Pašalinti: ${name(s)}`}
                  onClick={() => setDialog({ kind: 'remove-student', student: s })}><UserMinus size={18} /></button>
              </span>
            </div>
          ))}
        </div>
      )}

      {dialog?.kind === 'add-student' && <StudentFormModal moduleId={moduleId} onClose={close} onSaved={saved} />}
      {dialog?.kind === 'edit-student' && <StudentFormModal moduleId={moduleId} student={dialog.student} onClose={close} onSaved={saved} />}
      {dialog?.kind === 'remove-student' && (
        <ConfirmDialog
          title="Pašalinti studentą iš modulio?"
          message={`${name(dialog.student)} bus pašalintas iš modulio kartu su jo pažymiais šiame modulyje.`}
          confirmLabel="Pašalinti"
          busy={busy}
          onConfirm={() => removeStudent(dialog.student)}
          onClose={close}
        />
      )}
      {dialog?.kind === 'grade' && (
        <GradeFormModal moduleId={moduleId} studentId={dialog.student.studentId} studentName={name(dialog.student)}
          grade={dialog.grade} onClose={close} onSaved={saved} />
      )}
    </section>
  )
}

/** For a parent: their children who attend this module, with a link to their grades. */
function ChildrenInModule({ moduleId }: { moduleId: number }) {
  const { data, error, loading, reload } = useAsync(() => studentsApi.list(moduleId), [moduleId])
  if (loading && !data) return <Spinner />
  if (error || !data) return <ErrorState message={errorMessage(error)} onRetry={reload} />
  return (
    <section>
      <h2>Jūsų vaikai šiame modulyje</h2>
      <div className="card-grid">
        {data.items.map((s) => (
          <Link key={s.id} to={`/modules/${moduleId}/students/${s.id}`} className="card child-card">
            <span className="avatar">{s.firstName[0]}{s.lastName[0]}</span>
            <div>
              <h3>{s.firstName} {s.lastName}</h3>
              <span className="muted">Žiūrėti pažymius →</span>
            </div>
          </Link>
        ))}
      </div>
    </section>
  )
}
