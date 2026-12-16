import { api, query } from './client'
import type {
  Child, Grade, Gradebook, Module, Paged, Role, Student, StudentSummary, TokenResponse,
  TwoFactorRequired, TwoFactorSetup, User,
} from './types'

// --- Auth ---------------------------------------------------------------------------------
export const authApi = {
  register: (email: string, password: string) =>
    api<User>('/api/auth/register', { method: 'POST', body: { email, password }, auth: false }),
  login: (email: string, password: string) =>
    api<TokenResponse | TwoFactorRequired>('/api/auth/login', { method: 'POST', body: { email, password }, auth: false }),
  loginTwoFactor: (twoFactorToken: string, code: string) =>
    api<TokenResponse>('/api/auth/login/2fa', { method: 'POST', body: { twoFactorToken, code }, auth: false }),
  logout: () => api<void>('/api/auth/logout', { method: 'POST' }),
  logoutAll: () => api<void>('/api/auth/logout-all', { method: 'POST' }),
  me: () => api<User>('/api/auth/me'),
  setupTwoFactor: () => api<TwoFactorSetup>('/api/auth/2fa/setup', { method: 'POST' }),
  enableTwoFactor: (code: string) => api<void>('/api/auth/2fa/enable', { method: 'POST', body: { code } }),
  disableTwoFactor: (code: string) => api<void>('/api/auth/2fa/disable', { method: 'POST', body: { code } }),
}

// --- Modules ------------------------------------------------------------------------------
export interface ModuleInput {
  name: string
  code: string
  description: string | null
  credits: number
  lecturerId: number | null
}

export interface ModuleQuery {
  page?: number
  pageSize?: number
  name?: string
  code?: string
  credits?: number | ''
  studentId?: number | ''
}

export const modulesApi = {
  list: (q: ModuleQuery) => api<Paged<Module>>(`/api/modules${query({ ...q })}`),
  get: (moduleId: number) => api<Module>(`/api/modules/${moduleId}`),
  gradebook: (moduleId: number) => api<Gradebook>(`/api/modules/${moduleId}/gradebook`),
  create: (input: ModuleInput) => api<Module>('/api/modules', { method: 'POST', body: input }),
  update: (moduleId: number, input: ModuleInput) => api<Module>(`/api/modules/${moduleId}`, { method: 'PUT', body: input }),
  remove: (moduleId: number) => api<void>(`/api/modules/${moduleId}`, { method: 'DELETE' }),
}

// --- Students of a module -----------------------------------------------------------------
export interface StudentInput {
  firstName: string
  lastName: string
  email: string
}

export const studentsApi = {
  list: (moduleId: number, q: { page?: number; pageSize?: number; firstName?: string; lastName?: string; email?: string } = {}) =>
    api<Paged<Student>>(`/api/modules/${moduleId}/students${query({ ...q })}`),
  get: (moduleId: number, studentId: number) => api<Student>(`/api/modules/${moduleId}/students/${studentId}`),
  create: (moduleId: number, input: StudentInput) =>
    api<Student>(`/api/modules/${moduleId}/students`, { method: 'POST', body: input }),
  update: (moduleId: number, studentId: number, input: StudentInput) =>
    api<Student>(`/api/modules/${moduleId}/students/${studentId}`, { method: 'PUT', body: input }),
  remove: (moduleId: number, studentId: number) =>
    api<void>(`/api/modules/${moduleId}/students/${studentId}`, { method: 'DELETE' }),
  summary: (studentId: number) => api<StudentSummary>(`/api/students/${studentId}/summary`),
}

// --- Grades -------------------------------------------------------------------------------
export interface GradeInput {
  value: number
  date: string | null
  comment: string | null
}

export interface GradeQuery {
  page?: number
  pageSize?: number
  value?: number | ''
  dateFrom?: string
  dateTo?: string
}

const gradesPath = (moduleId: number, studentId: number) => `/api/modules/${moduleId}/students/${studentId}/grades`

export const gradesApi = {
  list: (moduleId: number, studentId: number, q: GradeQuery = {}) =>
    api<Paged<Grade>>(`${gradesPath(moduleId, studentId)}${query({ ...q })}`),
  get: (moduleId: number, studentId: number, gradeId: number) =>
    api<Grade>(`${gradesPath(moduleId, studentId)}/${gradeId}`),
  create: (moduleId: number, studentId: number, input: GradeInput) =>
    api<Grade>(gradesPath(moduleId, studentId), { method: 'POST', body: input }),
  update: (moduleId: number, studentId: number, gradeId: number, input: GradeInput) =>
    api<Grade>(`${gradesPath(moduleId, studentId)}/${gradeId}`, { method: 'PUT', body: input }),
  remove: (moduleId: number, studentId: number, gradeId: number) =>
    api<void>(`${gradesPath(moduleId, studentId)}/${gradeId}`, { method: 'DELETE' }),
}

// --- Users (admin) ------------------------------------------------------------------------
export const usersApi = {
  list: (role?: Role | '') => api<User[]>(`/api/users${query({ role })}`),
  changeRole: (userId: number, role: Role) => api<void>(`/api/users/${userId}/role`, { method: 'PUT', body: { role } }),
  addChild: (userId: number, studentId: number) =>
    api<Child[]>(`/api/users/${userId}/children`, { method: 'POST', body: { studentId } }),
  removeChild: (userId: number, studentId: number) =>
    api<void>(`/api/users/${userId}/children/${studentId}`, { method: 'DELETE' }),
  resetTwoFactor: (userId: number) => api<void>(`/api/users/${userId}/two-factor`, { method: 'DELETE' }),
}
