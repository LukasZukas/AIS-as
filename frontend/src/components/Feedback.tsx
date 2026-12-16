import type { ReactNode } from 'react'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import emptyImage from '../assets/empty-state.png'
import emptyImageLarge from '../assets/empty-state@2x.png'

export function Spinner({ label = 'Kraunama...' }: { label?: string }) {
  return (
    <div className="spinner-wrap" role="status">
      <span className="spinner" aria-hidden />
      <span>{label}</span>
    </div>
  )
}

/** Grey placeholder blocks with a shimmer animation, shown while data loads. */
export function SkeletonCards({ count = 6 }: { count?: number }) {
  return (
    <div className="card-grid" aria-hidden>
      {Array.from({ length: count }, (_, i) => (
        <div key={i} className="card skeleton-card">
          <div className="skeleton skeleton--short" />
          <div className="skeleton" />
          <div className="skeleton skeleton--long" />
        </div>
      ))}
    </div>
  )
}

export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="empty-state">
      <img
        className="empty-state__image"
        src={emptyImage}
        srcSet={`${emptyImage} 480w, ${emptyImageLarge} 960w`}
        sizes="(max-width: 768px) 70vw, 320px"
        alt=""
      />
      <h3>{title}</h3>
      {children && <div className="muted">{children}</div>}
    </div>
  )
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className="error-state">
      <p>{message}</p>
      {onRetry && <button className="btn btn--ghost" onClick={onRetry}>Bandyti dar kartą</button>}
    </div>
  )
}

export function Pagination({ page, totalPages, onChange }: { page: number; totalPages: number; onChange: (page: number) => void }) {
  if (totalPages <= 1) return null
  const pages = Array.from({ length: totalPages }, (_, i) => i + 1)
    .filter((p) => p === 1 || p === totalPages || Math.abs(p - page) <= 1)
  return (
    <nav className="pagination" aria-label="Puslapiai">
      <button className="icon-button" disabled={page <= 1} onClick={() => onChange(page - 1)} aria-label="Ankstesnis puslapis">
        <ChevronLeft size={18} />
      </button>
      {pages.map((p, i) => (
        <span key={p} className="pagination__item">
          {i > 0 && p - pages[i - 1] > 1 && <span className="muted">…</span>}
          <button className={`pagination__page ${p === page ? 'is-active' : ''}`} onClick={() => onChange(p)} aria-current={p === page ? 'page' : undefined}>
            {p}
          </button>
        </span>
      ))}
      <button className="icon-button" disabled={page >= totalPages} onClick={() => onChange(page + 1)} aria-label="Kitas puslapis">
        <ChevronRight size={18} />
      </button>
    </nav>
  )
}

/** Coloured chip for a 1-10 grade. */
export function GradeChip({ value, onClick, title }: { value: number; onClick?: () => void; title?: string }) {
  const tone = value >= 9 ? 'excellent' : value >= 7 ? 'good' : value >= 5 ? 'fair' : 'poor'
  const className = `grade-chip grade-chip--${tone}`
  return onClick
    ? <button type="button" className={className} onClick={onClick} title={title}>{value}</button>
    : <span className={className} title={title}>{value}</span>
}

export const formatDate = (iso: string) =>
  new Date(iso.endsWith('Z') || iso.includes('+') ? iso : `${iso}Z`).toLocaleDateString('lt-LT')

export const formatAverage = (value: number | null) => (value === null ? '–' : value.toFixed(2))
