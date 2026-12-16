import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { BookOpen, GraduationCap, Plus, Search, UserRound } from 'lucide-react'
import { modulesApi } from '../api/endpoints'
import { useAuth } from '../auth/AuthContext'
import { EmptyState, ErrorState, Pagination, SkeletonCards } from '../components/Feedback'
import { ModuleFormModal } from '../components/ModuleFormModal'
import { errorMessage } from '../components/Toast'
import { useAsync, useDebounced } from '../hooks'

const PAGE_SIZE = 9

/** Module list with filters and pages. Parents see only their children's modules. */
export function ModulesPage() {
  const { user } = useAuth()
  const [searchParams] = useSearchParams()
  const [page, setPage] = useState(1)
  const [name, setName] = useState('')
  const [code, setCode] = useState('')
  const [credits, setCredits] = useState<number | ''>('')
  // /modules?studentId=5 opens the list filtered to one child (link from "Mano vaikai").
  const [studentId, setStudentId] = useState<number | ''>(Number(searchParams.get('studentId')) || '')
  const [creating, setCreating] = useState(false)
  const debouncedName = useDebounced(name)
  const debouncedCode = useDebounced(code)

  const { data, error, loading, reload } = useAsync(
    () => modulesApi.list({ page, pageSize: PAGE_SIZE, name: debouncedName, code: debouncedCode, credits, studentId }),
    [page, debouncedName, debouncedCode, credits, studentId],
  )
  const canCreate = user?.role === 'Admin' || user?.role === 'Lecturer'
  const resetPage = <T,>(setter: (v: T) => void) => (v: T) => { setter(v); setPage(1) }

  return (
    <div className="page">
      <div className="page__header">
        <div>
          <h1><BookOpen size={28} aria-hidden /> Moduliai</h1>
          <p className="muted">
            {user?.role === 'Parent' ? 'Moduliai, kuriuos lanko jūsų vaikai.' : 'Visi moduliai. Valdyti galite tik savo modulius.'}
          </p>
        </div>
        {canCreate && (
          <button className="btn btn--primary" onClick={() => setCreating(true)}>
            <Plus size={18} aria-hidden /> Naujas modulis
          </button>
        )}
      </div>

      <div className="filters card">
        <div className="input-icon">
          <Search size={18} aria-hidden />
          <input aria-label="Pavadinimas" placeholder="Ieškoti pagal pavadinimą" value={name} onChange={(e) => resetPage(setName)(e.target.value)} />
        </div>
        <input aria-label="Kodas" placeholder="Kodas" value={code} onChange={(e) => resetPage(setCode)(e.target.value)} />
        <select aria-label="Kreditai" value={credits} onChange={(e) => resetPage(setCredits)(e.target.value ? Number(e.target.value) : '')}>
          <option value="">Visi kreditai</option>
          {[4, 5, 6].map((c) => <option key={c} value={c}>{c} kr.</option>)}
        </select>
        {user?.role === 'Parent' && user.children.length > 1 && (
          <select aria-label="Vaikas" value={studentId} onChange={(e) => resetPage(setStudentId)(e.target.value ? Number(e.target.value) : '')}>
            <option value="">Visi vaikai</option>
            {user.children.map((c) => <option key={c.id} value={c.id}>{c.firstName} {c.lastName}</option>)}
          </select>
        )}
      </div>

      {loading && !data ? (
        <SkeletonCards />
      ) : error ? (
        <ErrorState message={errorMessage(error)} onRetry={reload} />
      ) : data && data.items.length === 0 ? (
        <EmptyState title="Modulių nerasta">
          {user?.role === 'Parent' && user.children.length === 0
            ? 'Administratorius dar nepriskyrė jums vaikų.'
            : 'Pakeiskite paieškos kriterijus.'}
        </EmptyState>
      ) : data && (
        <>
          <div className={`card-grid ${loading ? 'is-loading' : ''}`}>
            {data.items.map((m) => (
              <Link key={m.id} to={`/modules/${m.id}`} className="card module-card">
                <div className="module-card__top">
                  <span className="badge badge--code">{m.code}</span>
                  <span className="module-card__credits"><GraduationCap size={16} aria-hidden /> {m.credits} kr.</span>
                </div>
                <h3>{m.name}</h3>
                <p className="muted module-card__description">{m.description ?? 'Aprašymo nėra.'}</p>
                <span className="module-card__lecturer">
                  <UserRound size={16} aria-hidden /> {m.lecturerEmail ?? 'Dėstytojas nepriskirtas'}
                </span>
              </Link>
            ))}
          </div>
          <div className="list-footer">
            <span className="muted">Rasta: {data.totalCount}</span>
            <Pagination page={data.page} totalPages={data.totalPages} onChange={setPage} />
          </div>
        </>
      )}

      {creating && (
        <ModuleFormModal onClose={() => setCreating(false)} onSaved={() => { setCreating(false); setPage(1); void reload() }} />
      )}
    </div>
  )
}
