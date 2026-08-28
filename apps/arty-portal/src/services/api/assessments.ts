import { apiClient } from './client'

export type AssessmentSummary = {
  id: string
  name: string
  frameworkId: string | null
  frameworkVersionId: string | null
  framework: string
  level: string
  revision: string
  assessmentType: string
  status: string
  outcome: string | null
  progressPercent: number
  readinessPercent: number | null
  isFinalized: boolean
  versionNumber: number
  concurrencyToken: string
  createdAtUtc: string
  updatedAtUtc: string | null
}

export type AssessmentTeamMember = {
  id: string
  userId: string
  role: string
  isActive: boolean
}

export type AssessmentCustomField = {
  id: string
  key: string
  label: string
  valueType: string
  value: string | null
  sortOrder: number
}

export type AssessmentLineage = {
  id: string
  sourceAssessmentId: string
  sourceFrameworkId: string | null
  sourceFrameworkVersionId: string | null
  creationMode: string
  reconciliationMode: string
  copiedTeam: boolean
  copiedCustomFields: boolean
  copiedQaOverride: boolean
  carryForwardOpenPoam: boolean
  notes: string | null
  createdByUserId: string
  createdAtUtc: string
}

export type AssessmentDetail = {
  id: string
  name: string
  description: string | null
  frameworkId: string | null
  frameworkVersionId: string | null
  framework: string
  level: string
  revision: string
  assessmentType: string
  status: string
  outcome: string | null
  determination: string | null
  progressPercent: number
  readinessPercent: number | null
  requireArtifactQaApproval: boolean | null
  creationMode: string
  sourceTemplateId: string | null
  sourceTemplateVersionId: string | null
  sourceAssessmentId: string | null
  assessmentDate: string | null
  isFinalized: boolean
  finalizedAtUtc: string | null
  finalizedByUserId: string | null
  reopenedAtUtc: string | null
  reopenedByUserId: string | null
  versionNumber: number
  concurrencyToken: string
  createdByUserId: string | null
  updatedByUserId: string | null
  createdAtUtc: string
  updatedAtUtc: string | null
  teamMembers: AssessmentTeamMember[]
  customFields: AssessmentCustomField[]
  lineage: AssessmentLineage[]
}

export type CreateAssessmentRequest = {
  name: string
  description: string | null
  frameworkId: string
  frameworkVersionId: string
  framework: string
  level: string
  revision: string
  assessmentType: string
  status: string | null
  assessmentDate: string | null
  requireArtifactQaApproval: boolean | null
  creationMode: string
  sourceTemplateId: string | null
  sourceTemplateVersionId: string | null
  sourceAssessmentId: string | null
  previousAssessment: null
  teamMembers: null
  customFields: null
}

function assessmentBase(
  organizationId: string,
) {
  return `/api/organizations/${organizationId}/assessments`
}

export async function listAssessments(
  organizationId: string,
) {
  const response =
    await apiClient.get<AssessmentSummary[]>(
      assessmentBase(organizationId),
    )

  return response.data
}

export async function getAssessment(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentDetail>(
      `${assessmentBase(organizationId)}/${assessmentId}`,
    )

  return response.data
}

export async function createAssessment(
  organizationId: string,
  request: CreateAssessmentRequest,
) {
  const response =
    await apiClient.post<AssessmentDetail>(
      assessmentBase(organizationId),
      request,
    )

  return response.data
}
export type UpdateAssessmentRequest = {
  expectedConcurrencyToken: string
  name: string
  description: string | null
  assessmentType: string
  status: string
  outcome: string | null
  determination: string | null
  progressPercent: number
  readinessPercent: number | null
  assessmentDate: string | null
  requireArtifactQaApproval: boolean | null
  teamMembers: null
  customFields: null
}

export async function updateAssessment(
  organizationId: string,
  assessmentId: string,
  request: UpdateAssessmentRequest,
) {
  const response =
    await apiClient.put<AssessmentDetail>(
      `${assessmentBase(
        organizationId,
      )}/${assessmentId}`,
      request,
    )

  return response.data
}


export async function startAssessment(
  organizationId:string,
  assessmentId:string,
  expectedConcurrencyToken:string,
) {
  const current =
    await getAssessment(
      organizationId,
      assessmentId,
    )

  if (
    current.concurrencyToken !==
    expectedConcurrencyToken
  ) {
    throw new Error(
      'The assessment changed concurrently. Reload it before starting the assessment.',
    )
  }

  return updateAssessment(
    organizationId,
    assessmentId,
    {
      expectedConcurrencyToken:
        current.concurrencyToken,
      name:
        current.name,
      description:
        current.description,
      assessmentType:
        current.assessmentType,
      status:
        'In Progress',
      outcome:
        current.outcome,
      determination:
        current.determination,
      progressPercent:
        current.progressPercent,
      readinessPercent:
        current.readinessPercent,
      assessmentDate:
        current.assessmentDate,
      requireArtifactQaApproval:
        current.requireArtifactQaApproval,
      teamMembers:
        null,
      customFields:
        null,
    },
  )
}