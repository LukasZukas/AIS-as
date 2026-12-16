import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ArrowLeft, CalendarDays, MessageSquare, Plus, UserRound } from 'lucide-react'
import { gradesApi, modulesApi, studentsApi } from '../api/endpoints'
import { hasLink, type Grade } from '../api/types'
import { EmptyState, ErrorState, formatDate, GradeChip, Pagination, Spinner } from '../components/Feedback'
import { Field } from '../components/FormField'
import { GradeFormModal } from '../components/GradeFormModal'
import { Modal } from '../components/Modal'
import { errorMessage } from '../components/Toast'
import { useAsync } from '../hooks'

/** One student's grades in one module, with filters. Parents read; the module's lecturer can also edit. */
export function StudentGradesPage() {
  const params = useParams()
  const moduleId = Number(params.moduleId)
  const studentId = Number(params.studentId)
  const [page, setPage] = useState(1)
  const [value, setValue] = useState<number | ''>('')
  const [dateFrom, setDateFrom] = useState('')
  const [dateTo, setDateTo] = useState('')
  const [openGradeId, setOpenGradeId] = useState<number | null>(null)
  const [editing, setEditing] = useState<Grade | 'new' | null>(null)

  const header = useAsync(
    () => Promise.all([modulesApi.get(moduleId), studentsApi.get(moduleId, studentId)]),
    [moduleId, studentId],
  )
  const grades = useAsync(
    () => gradesApi.list(moduleId, studentId, { page, pageSize: 10, value, dateFrom, dateTo }),
    [moduleId, studentId, page, value, dateFrom, dateTo],
  )

  if (header.loading && !header.data) return <Spinner />
  if (header.error || !header.data) return <ErrorState message={errorMessage(header.error)} onRetry={header.reload} />
  const [module, student] = header.data
  const studentName = `${student.firstName} ${student.lastName}`
  const canManage = hasLink(student, 'update')
  const filter = <T,>(setter: (v: T) => void) => (v: T) => { setter(v); setPage(1) }

  return (
    <div className="page">
      <Link to={`/modules/${moduleId}`} className="back-link"><ArrowLeft size={16} aria-hidden /> {module.code} {module.name}</Link>
      <div className="page__header">
        <div>
          <h1><UserRound size={28} aria-hidden /> {studentName}</h1>
          <p className="muted">Pažymiai modulyje „{module.name}"</p>
        </div>
        <div className="page__actions">
          {hasLink(student, 'summary') && (
            <Link className="btn btn--ghost" to={`/children/${studentId}`}>Pažymių suvestinė</Link>
          )}
          {canManage && (
            <button className="btn btn--primary" onClick={() => setEditing('new')}><Plus size={18} aria-hidden /> Įrašyti pažymį</button>
          )}
        </div>
      </div>

      <div className="filters card">
        <Field label="Pažymys" htmlFor="f-value">
          <select id="f-value" value={value} onChange={(e) => filter(setValue)(e.target.value ? Number(e.target.value) : '')}>
            <option value="">Visi</option>
            {Array.from({ length: 10 }, (_, i) => 10 - i).map((v) => <option key={v} value={v}>{v}</option>)}
          </select>
        </Field>
        <Field label="Nuo" htmlFor="f-from">
          <input id="f-from" type="date" value={dateFrom} max={dateTo || undefined} onChange={(e) => filter(setDateFrom)(e.target.value)} />
        </Field>
        <Field label="Iki" htmlFor="f-to">
          <input id="f-to" type="date" value={dateTo} min={dateFrom || undefined} onChange={(e) => filter(setDateTo)(e.target.value)} />
        </Field>
      </div>

      {grades.loading && !grades.data ? (
        <Spinner />
      ) : grades.error || !grades.data ? (
        <ErrorState message={errorMessage(grades.error)} onRetry={grades.reload} />
      ) : grades.data.items.length === 0 ? (
        <EmptyState title="Pažymių nerasta">{value || dateFrom || dateTo ? 'Pakeiskite filtrus.' : 'Šiame modulyje pažymių dar nėra.'}</EmptyState>
      ) : (
        <>
          <ul className={`grade-rows ${grades.loading ? 'is-loading' : ''}`}>
            {grades.data.items.map((g) => (
              <li key={g.id}>
                <button className="card grade-row" onClick={() => setOpenGradeId(g.id)}>
                  <GradeChip value={g.value} />
                  <span className="grade-row__comment">{g.comment ?? 'Be komentaro'}</span>
                  <span className="muted"><CalendarDays size={16} aria-hidden /> {formatDate(g.date)}</span>
                </button>
              </li>
            ))}
          </ul>
          <div className="list-footer">
            <span className="muted">Rasta: {grades.data.totalCount}</span>
            <Pagination page={grades.data.page} totalPages={grades.data.totalPages} onChange={setPage} />
          </div>
        </>
      )}

      {openGradeId !== null && (
        <GradeDetailModal
          moduleId={moduleId} studentId={studentId} gradeId={openGradeId}
          onClose={() => setOpenGradeId(null)}
          onEdit={(g) => { setOpenGradeId(null); setEditing(g) }}
        />
      )}
      {editing && (
        <GradeFormModal
          moduleId={moduleId} studentId={studentId} studentName={studentName}
          grade={editing === 'new' ? undefined : editing}
          onClose={() => setEditing(null)}
          onSaved={() => { setEditing(null); void grades.reload() }}
        />
      )}
    </div>
  )
}

/** Details of one grade (GET .../grades/{gradeId}). */
function GradeDetailModal({ moduleId, studentId, gradeId, onClose, onEdit }: {
  moduleId: number; studentId: number; gradeId: number; onClose: () => void; onEdit: (g: Grade) => void
}) {
  const { data: grade, error, loading } = useAsync(() => gradesApi.get(moduleId, studentId, gradeId), [gradeId])
  return (
    <Modal
      title="Pažymio informacija"
      size="sm"
      onClose={onClose}
      footer={
        <>
          {grade && hasLink(grade, 'update') && <button className="btn btn--ghost" onClick={() => onEdit(grade)}>Redaguoti</button>}
          <button className="btn btn--primary" onClick={onClose}>Uždaryti</button>
        </>
      }
    >
      {loading ? <Spinner /> : error || !grade ? <ErrorState message={errorMessage(error)} /> : (
        <div className="grade-detail">
          <GradeChip value={grade.value} />
          <dl>
            <dt><CalendarDays size={16} aria-hidden /> Data</dt><dd>{formatDate(grade.date)}</dd>
            <dt><MessageSquare size={16} aria-hidden /> Komentaras</dt><dd>{grade.comment ?? '–'}</dd>
          </dl>
        </div>
      )}
    </Modal>
  )
}
