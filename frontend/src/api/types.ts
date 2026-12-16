// Shapes of the JSON returned by the AISas API.

export type Role = 'Admin' | 'Lecturer' | 'Parent'

export interface ApiLink {
  rel: string
  href: string
  method: string
}

export interface Paged<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  links: ApiLink[]
}

export interface Module {
  id: number
  name: string
  code: string
  description: string | null
  credits: number
  lecturerId: number | null
  lecturerEmail: string | null
  links: ApiLink[]
}

export interface Student {
  id: number
  firstName: string
  lastName: string
  email: string
  links: ApiLink[]
}

export interface Grade {
  id: number
  value: number
  date: string
  comment: string | null
  moduleId: number
  studentId: number
  createdByUserId: number | null
  links: ApiLink[]
}

export interface Child {
  id: number
  firstName: string
  lastName: string
  email: string
  links: ApiLink[]
}

export interface User {
  id: number
  email: string
  role: Role
  createdAt: string
  twoFactorEnabled: boolean
  children: Child[]
}

export interface TokenResponse {
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
  tokenType: string
}

export interface TwoFactorRequired {
  requiresTwoFactor: true
  twoFactorToken: string
  expiresAt: string
}

export interface TwoFactorSetup {
  secret: string
  otpAuthUri: string
  qrCodeDataUri: string
}

export interface GradebookGrade {
  id: number
  value: number
  date: string
  comment: string | null
}

export interface GradebookStudent {
  studentId: number
  firstName: string
  lastName: string
  email: string
  average: number | null
  grades: GradebookGrade[]
  links: ApiLink[]
}

export interface Gradebook {
  moduleId: number
  moduleName: string
  moduleCode: string
  credits: number
  lecturerEmail: string | null
  studentCount: number
  gradeCount: number
  average: number | null
  students: GradebookStudent[]
  links: ApiLink[]
}

export interface ModuleGradeSummary {
  moduleId: number
  code: string
  name: string
  credits: number
  lecturerEmail: string | null
  gradeCount: number
  average: number | null
  lastGrade: GradebookGrade | null
  links: ApiLink[]
}

export interface StudentSummary {
  studentId: number
  firstName: string
  lastName: string
  email: string
  moduleCount: number
  gradeCount: number
  average: number | null
  creditWeightedAverage: number | null
  modules: ModuleGradeSummary[]
  links: ApiLink[]
}

/** True if the API offered this action (hypermedia link) for the resource. */
export const hasLink = (resource: { links: ApiLink[] } | null | undefined, rel: string) =>
  !!resource?.links.some((l) => l.rel === rel)
