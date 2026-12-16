import { Link, useParams } from 'react-router-dom'
import { ArrowLeft, BookOpen, ChartColumn, ClipboardList, GraduationCap, Mail, Users } from 'lucide-react'
import { studentsApi } from '../api/endpoints'
import { useAuth } from '../auth/AuthContext'
import { EmptyState, ErrorState, formatAverage, formatDate, GradeChip, Spinner } from '../components/Feedback'
import { errorMessage } from '../components/Toast'
import { useAsync } from '../hooks'

/** The parent's children, from GET /api/auth/me. */
export function ChildrenPage() {
  const { user } = useAuth()
  const children = user?.children ?? []
  return (
    <div className="page">
      <div className="page__header">
        <div>
          <h1><Users size={28} aria-hidden /> Mano vaikai</h1>
          <p className="muted">Pasirinkite vaiką ir peržiūrėkite jo modulius bei pažymius.</p>
        </div>
      </div>
      {children.length === 0 ? (
        <EmptyState title="Vaikų dar nepriskirta">Administratorius susies jūsų paskyrą su vaikų duomenimis.</EmptyState>
      ) : (
        <div className="card-grid">
          {children.map((c) => (
            <div key={c.id} className="card child-card">
              <span className="avatar">{c.firstName[0]}{c.lastName[0]}</span>
              <div className="child-card__body">
                <h3>{c.firstName} {c.lastName}</h3>
                <span className="muted"><Mail size={14} aria-hidden /> {c.email}</span>
                <div className="child-card__actions">
                  <Link className="btn btn--primary btn--sm" to={`/children/${c.id}`}><ChartColumn size={16} aria-hidden /> Suvestinė</Link>
                  <Link className="btn btn--ghost btn--sm" to={`/modules?studentId=${c.id}`}><BookOpen size={16} aria-hidden /> Moduliai</Link>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}

/** A child's grade summary across modules (GET /api/students/{id}/summary). */
export function ChildSummaryPage() {
  const studentId = Number(useParams().studentId)
  const { user } = useAuth()
  const { data, error, loading, reload } = useAsync(() => studentsApi.summary(studentId), [studentId])

  if (loading && !data) return <Spinner />
  if (error || !data) return <ErrorState message={errorMessage(error)} onRetry={reload} />

  return (
    <div className="page">
      {user?.role === 'Parent' && <Link to="/children" className="back-link"><ArrowLeft size={16} aria-hidden /> Mano vaikai</Link>}
      <div className="page__header">
        <div>
          <h1><ChartColumn size={28} aria-hidden /> {data.firstName} {data.lastName}</h1>
          <p className="muted">Pažymių suvestinė</p>
        </div>
      </div>

      <div className="stats">
        <div className="stat card"><GraduationCap size={22} aria-hidden /><div><strong>{formatAverage(data.average)}</strong><span>bendras vidurkis</span></div></div>
        <div className="stat card"><ChartColumn size={22} aria-hidden /><div><strong>{formatAverage(data.creditWeightedAverage)}</strong><span>svertinis (kreditais)</span></div></div>
        <div className="stat card"><BookOpen size={22} aria-hidden /><div><strong>{data.moduleCount}</strong><span>moduliai</span></div></div>
        <div className="stat card"><ClipboardList size={22} aria-hidden /><div><strong>{data.gradeCount}</strong><span>pažymiai</span></div></div>
      </div>

      {data.modules.length === 0 ? (
        <EmptyState title="Vaikas dar nelanko modulių" />
      ) : (
        <div className="summary-list">
          {data.modules.map((m) => (
            <Link key={m.moduleId} to={`/modules/${m.moduleId}/students/${studentId}`} className="card summary-row">
              <div className="summary-row__title">
                <span className="badge badge--code">{m.code}</span>
                <strong>{m.name}</strong>
                <span className="muted">{m.lecturerEmail ?? 'Dėstytojas nepriskirtas'} · {m.credits} kr.</span>
              </div>
              <div className="summary-row__bar" aria-label={`Vidurkis ${formatAverage(m.average)} iš 10`}>
                <span style={{ width: `${(m.average ?? 0) * 10}%` }} />
              </div>
              <div className="summary-row__numbers">
                <span><strong>{formatAverage(m.average)}</strong> vidurkis</span>
                <span>{m.gradeCount} pažym.</span>
                {m.lastGrade && (
                  <span className="summary-row__last">
                    Paskutinis: <GradeChip value={m.lastGrade.value} /> {formatDate(m.lastGrade.date)}
                  </span>
                )}
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  )
}
