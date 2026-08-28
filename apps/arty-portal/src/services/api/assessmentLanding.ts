import {
  apiClient,
} from './client'

export type AssessmentLandingSortField =
  | 'name'
  | 'assessmentDate'
  | 'status'
  | 'framework'
  | 'progress'
  | 'readiness'
  | 'score'
  | 'updated'

export type AssessmentLandingSortDirection =
  | 'asc'
  | 'desc'

export type AssessmentLandingQuery = {
  search: string
  statuses: string[]
  frameworkIds: string[]
  serviceAgreementIds: string[]
  technologyIds: string[]
  assessmentDateFrom: string
  assessmentDateTo: string
  activeOnly: boolean
  sort: AssessmentLandingSortField
  direction: AssessmentLandingSortDirection
  page: number
  pageSize: number
}

export type AssessmentLandingSummary = {
  total: number
  active: number
  scheduled: number
  inProgress: number
  completed: number
}

export type AssessmentLandingReadinessCounts = {
  completed: number
  total: number
}

export type AssessmentLandingAssignedResource = {
  assignmentId: string
  resourceRoleDefinitionId: string
  roleKey: string
  roleName: string
  assignedUserId: string
  displayName: string | null
  effectiveFromUtc: string
  assignedAtUtc: string
}

export type AssessmentLandingItem = {
  id: string
  name: string
  description: string | null
  frameworkId: string | null
  framework: string
  level: string
  revision: string
  assessmentType: string
  status: string
  assessmentDate: string | null
  progressPercent: number
  readinessPercent: number | null
  currentScore: number | null
  maximumScore: number | null
  scoringComplete: boolean
  isFinalized: boolean
  domainReadiness: AssessmentLandingReadinessCounts
  controlReadiness: AssessmentLandingReadinessCounts
  objectiveReadiness: AssessmentLandingReadinessCounts
  primaryAssignedResources: AssessmentLandingAssignedResource[]
  createdAtUtc: string
  updatedAtUtc: string | null
}
export type AssessmentLandingResult = {
  items: AssessmentLandingItem[]
  totalCount: number
  page: number
  pageSize: number
  summary: AssessmentLandingSummary
}

export type AssessmentLandingFilterOption = {
  id: string
  name: string
}

export type AssessmentLandingFilterOptions = {
  statuses: string[]
  frameworks: AssessmentLandingFilterOption[]
  serviceAgreements: AssessmentLandingFilterOption[]
  technologies: AssessmentLandingFilterOption[]
}

export function buildAssessmentLandingQuery(
  query: AssessmentLandingQuery,
) {
  const parameters =
    new URLSearchParams()

  const search =
    query.search.trim()

  if (search) {
    parameters.set(
      'search',
      search,
    )
  }

  if (query.statuses.length > 0) {
    parameters.set(
      'statuses',
      query.statuses.join(','),
    )
  }

  if (query.frameworkIds.length > 0) {
    parameters.set(
      'frameworkIds',
      query.frameworkIds.join(','),
    )
  }

  if (
    query.serviceAgreementIds.length >
    0
  ) {
    parameters.set(
      'serviceAgreementIds',
      query.serviceAgreementIds.join(','),
    )
  }

  if (query.technologyIds.length > 0) {
    parameters.set(
      'technologyIds',
      query.technologyIds.join(','),
    )
  }

  if (query.assessmentDateFrom) {
    parameters.set(
      'assessmentDateFrom',
      query.assessmentDateFrom,
    )
  }

  if (query.assessmentDateTo) {
    parameters.set(
      'assessmentDateTo',
      query.assessmentDateTo,
    )
  }

  if (query.activeOnly) {
    parameters.set(
      'activeOnly',
      'true',
    )
  }

  parameters.set(
    'sort',
    query.sort,
  )

  parameters.set(
    'direction',
    query.direction,
  )

  parameters.set(
    'page',
    String(query.page),
  )

  parameters.set(
    'pageSize',
    String(query.pageSize),
  )

  return `?${parameters.toString()}`
}

export async function getAssessmentLanding(
  organizationId: string,
  query: AssessmentLandingQuery,
) {
  const response =
    await apiClient.get<
      AssessmentLandingResult
    >(
      `/api/organizations/${organizationId}/assessments/landing${buildAssessmentLandingQuery(
        query,
      )}`,
    )

  return response.data
}

export async function getAssessmentLandingFilterOptions(
  organizationId: string,
) {
  const response =
    await apiClient.get<
      AssessmentLandingFilterOptions
    >(
      `/api/organizations/${organizationId}/assessments/landing/filter-options`,
    )

  return response.data
}