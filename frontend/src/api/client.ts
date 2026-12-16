import type { TokenResponse } from './types'

/**
 * HTTP client for the AISas API.
 *
 * Tokens: the access token (15 min) is sent in the Authorization header. When the API answers
 * 401, the client uses the refresh token once to get a new pair and repeats the request, so the
 * user does not have to log in again. Both tokens are kept in localStorage so a page reload or a
 * second tab keeps the session; refreshing is serialized across tabs with the Web Locks API,
 * because the API rotates refresh tokens and treats reuse of an old one as theft.
 */

export const API_URL = (import.meta.env.VITE_API_URL ?? 'http://localhost:5201').replace(/\/$/, '')
const STORAGE_KEY = 'aisas.session'

interface Session {
  accessToken: string
  refreshToken: string
}

export class ApiError extends Error {
  readonly status: number
  readonly title: string
  readonly fieldErrors: Record<string, string>

  constructor(status: number, title: string, detail: string, fieldErrors: Record<string, string> = {}) {
    super(detail || title)
    this.status = status
    this.title = title
    this.fieldErrors = fieldErrors
  }
}

function load(): Session | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    return raw ? (JSON.parse(raw) as Session) : null
  } catch {
    return null
  }
}

let session: Session | null = load()
type SessionListener = (loggedIn: boolean, fromOtherTab: boolean) => void
const listeners = new Set<SessionListener>()

/** Called when the session starts or ends here or in another tab (logout, expired refresh token). */
export function onSessionChange(listener: SessionListener) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

export function setSession(tokens: Pick<TokenResponse, 'accessToken' | 'refreshToken'> | null) {
  session = tokens ? { accessToken: tokens.accessToken, refreshToken: tokens.refreshToken } : null
  if (session) localStorage.setItem(STORAGE_KEY, JSON.stringify(session))
  else localStorage.removeItem(STORAGE_KEY)
  listeners.forEach((l) => l(!!session, false))
}

export const hasSession = () => !!session

// Another tab logged in, refreshed or logged out.
window.addEventListener('storage', (e) => {
  if (e.key !== STORAGE_KEY) return
  session = load()
  listeners.forEach((l) => l(!!session, true))
})

async function withRefreshLock<T>(fn: () => Promise<T>): Promise<T> {
  return navigator.locks ? navigator.locks.request('aisas-refresh', fn) : fn()
}

/** Gets a new token pair. Returns false if the session cannot be renewed. */
async function refresh(failedAccessToken: string): Promise<boolean> {
  return withRefreshLock(async () => {
    const stored = load()
    if (!stored) return false
    // Another tab (or an earlier request) already refreshed: use its tokens.
    if (stored.accessToken !== failedAccessToken) {
      session = stored
      return true
    }
    const response = await fetch(`${API_URL}/api/auth/refresh`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken: stored.refreshToken }),
    })
    if (!response.ok) return false
    setSession((await response.json()) as TokenResponse)
    return true
  })
}

async function toError(response: Response): Promise<ApiError> {
  let title = response.statusText
  let detail = ''
  const fieldErrors: Record<string, string> = {}
  try {
    const body = await response.json()
    title = body.title ?? title
    detail = body.detail ?? ''
    // ValidationProblemDetails: { errors: { "Email": ["..."], "$.value": ["..."] } }
    for (const [key, messages] of Object.entries((body.errors ?? {}) as Record<string, string[]>)) {
      const field = key.replace(/^\$\./, '')
      fieldErrors[field.charAt(0).toLowerCase() + field.slice(1)] = messages[0]
    }
  } catch {
    // no JSON body
  }
  if (!detail) {
    if (response.status === 429) detail = 'Per daug užklausų. Pabandykite po minutės.'
    else if (Object.keys(fieldErrors).length) detail = 'Patikrinkite formos laukus.'
  }
  return new ApiError(response.status, title, detail, fieldErrors)
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  /** Send the access token (default true). */
  auth?: boolean
}

/** Sends a request and returns the parsed JSON (or undefined for 204 No Content). */
export async function api<T>(path: string, { method = 'GET', body, auth = true }: RequestOptions = {}): Promise<T> {
  const send = (accessToken: string | undefined) =>
    fetch(`${API_URL}${path}`, {
      method,
      headers: {
        Accept: 'application/json',
        ...(body !== undefined ? { 'Content-Type': 'application/json' } : {}),
        ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
      },
      body: body !== undefined ? JSON.stringify(body) : undefined,
    })

  let response: Response
  try {
    const token = auth ? session?.accessToken : undefined
    response = await send(token)
    if (response.status === 401 && auth && token) {
      if (await refresh(token)) response = await send(session?.accessToken)
      else setSession(null)
    }
  } catch {
    throw new ApiError(0, 'Network error', 'Nepavyko susisiekti su serveriu. Patikrinkite interneto ryšį.')
  }

  if (!response.ok) throw await toError(response)
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

/** Builds a query string, skipping empty values. */
export function query(params: Record<string, string | number | undefined | null>) {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params))
    if (value !== undefined && value !== null && value !== '') search.set(key, String(value))
  const text = search.toString()
  return text ? `?${text}` : ''
}
