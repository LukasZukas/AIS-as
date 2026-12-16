import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { hasSession, onSessionChange, setSession } from '../api/client'
import { authApi } from '../api/endpoints'
import type { User } from '../api/types'

type Status = 'loading' | 'authenticated' | 'anonymous'

/** Result of the first login step: either logged in, or a code from the authenticator app is needed. */
export type LoginResult = { done: true } | { done: false; twoFactorToken: string }

interface AuthState {
  user: User | null
  status: Status
  /** True after the user pressed "log out" (as opposed to the session expiring). */
  loggedOut: boolean
  login: (email: string, password: string) => Promise<LoginResult>
  verifyTwoFactor: (twoFactorToken: string, code: string) => Promise<void>
  register: (email: string, password: string) => Promise<void>
  logout: () => Promise<void>
  reloadUser: () => Promise<void>
}

const AuthContext = createContext<AuthState | null>(null)

/**
 * Global login state. The logged-in user is loaded from GET /api/auth/me; the tokens themselves
 * live in the API client. Pages read the state with useAuth().
 */
export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [status, setStatus] = useState<Status>(hasSession() ? 'loading' : 'anonymous')
  const [loggedOut, setLoggedOut] = useState(false)
  const userRef = useRef<User | null>(null)
  userRef.current = user

  const reloadUser = useCallback(async () => {
    try {
      setUser(await authApi.me())
      setStatus('authenticated')
    } catch {
      setSession(null)
      setUser(null)
      setStatus('anonymous')
    }
  }, [])

  useEffect(() => {
    if (hasSession()) void reloadUser()
    // Session ended (refresh token expired, logout in another tab) or started in another tab.
    return onSessionChange((loggedIn, fromOtherTab) => {
      if (!loggedIn) {
        setUser(null)
        setStatus('anonymous')
      } else if (fromOtherTab && !userRef.current) void reloadUser() // logged in in another tab
    })
  }, [reloadUser])

  const login = useCallback(async (email: string, password: string): Promise<LoginResult> => {
    const result = await authApi.login(email, password)
    setLoggedOut(false)
    if ('requiresTwoFactor' in result) return { done: false, twoFactorToken: result.twoFactorToken }
    setSession(result)
    await reloadUser()
    return { done: true }
  }, [reloadUser])

  const verifyTwoFactor = useCallback(async (twoFactorToken: string, code: string) => {
    setSession(await authApi.loginTwoFactor(twoFactorToken, code))
    await reloadUser()
  }, [reloadUser])

  const register = useCallback(async (email: string, password: string) => {
    await authApi.register(email, password)
    await login(email, password)
  }, [login])

  const logout = useCallback(async () => {
    setLoggedOut(true)
    try {
      await authApi.logout() // revokes the session on the server
    } finally {
      setSession(null)
    }
  }, [])

  const value = useMemo(
    () => ({ user, status, loggedOut, login, verifyTwoFactor, register, logout, reloadUser }),
    [user, status, loggedOut, login, verifyTwoFactor, register, logout, reloadUser],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}
