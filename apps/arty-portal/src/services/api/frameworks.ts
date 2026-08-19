import { apiClient } from './client'

export type FrameworkSummary = {
  id: string
  code: string
  name: string
  layer: string
  originOrganizationId: string
  currentPublishedVersionId: string | null
  isArchived: boolean
  concurrencyToken: string
  createdAtUtc: string
  updatedAtUtc: string | null
}

export type FrameworkVersionSummary = {
  id: string
  versionLabel: string
  revision: string
  level: string | null
  profile: string | null
  status: string
  concurrencyToken: string
  createdAtUtc: string
  publishedAtUtc: string | null
}

export type FrameworkNode = {
  id: string
  logicalNodeId: string
  parentNodeId: string | null
  key: string
  canonicalType: string
  displayType: string
  code: string
  title: string
  description: string | null
  guidance: string | null
  sortOrder: number
  isAssessable: boolean
  isScoreBearing: boolean
  allowNotApplicable: boolean
  rollupFromChildren: boolean
  inheritanceAllowed: boolean
  isSupplemental: boolean
}

export type FrameworkScoringRule = {
  id: string
  frameworkNodeId: string
  metDelta: number
  notMetDelta: number
  needsEvidenceDelta: number
  notApplicableDelta: number
  isRequiredForCompletion: boolean
}

export type FrameworkScoringProfile = {
  id: string
  name: string
  method: string
  presetKey: string | null
  initialScore: number
  allowNegativeScores: boolean
  minimumScore: number | null
  maximumScore: number | null
  rules: FrameworkScoringRule[]
}

export type FrameworkVersionDetail = {
  id: string
  frameworkId: string
  versionLabel: string
  revision: string
  level: string | null
  profile: string | null
  status: string
  terminologyJson: string | null
  concurrencyToken: string
  createdByUserId: string
  updatedByUserId: string | null
  publishedByUserId: string | null
  createdAtUtc: string
  updatedAtUtc: string | null
  publishedAtUtc: string | null
  nodes: FrameworkNode[]
  scoringProfile: FrameworkScoringProfile | null
}

export type FrameworkDetail = {
  id: string
  code: string
  name: string
  description: string | null
  layer: string
  originOrganizationId: string
  currentPublishedVersionId: string | null
  isArchived: boolean
  concurrencyToken: string
  createdByUserId: string
  updatedByUserId: string | null
  createdAtUtc: string
  updatedAtUtc: string | null
  versions: FrameworkVersionSummary[]
}

export type FrameworkNodeInput = {
  key: string
  parentKey: string | null
  canonicalType: string
  displayType: string
  code: string
  title: string
  description: string | null
  guidance: string | null
  sortOrder: number
  isAssessable: boolean
  isScoreBearing: boolean
  inheritanceAllowed: boolean
  isSupplemental: boolean
  logicalNodeId: string | null
  allowNotApplicable: boolean
  rollupFromChildren: boolean
}

export type FrameworkScoringRuleInput = {
  nodeKey: string
  metDelta: number
  notMetDelta: number
  needsEvidenceDelta: number
  notApplicableDelta: number
  isRequiredForCompletion: boolean
}

export type FrameworkScoringProfileInput = {
  name: string
  method: string
  presetKey: string | null
  initialScore: number
  allowNegativeScores: boolean
  minimumScore: number | null
  maximumScore: number | null
  rules: FrameworkScoringRuleInput[]
}

export type ReplaceFrameworkVersionRequest = {
  expectedConcurrencyToken: string
  versionLabel: string
  revision: string
  level: string | null
  profile: string | null
  terminologyJson: string | null
  nodes: FrameworkNodeInput[]
  scoringProfile: FrameworkScoringProfileInput
}

export type FrameworkValidationResponse = {
  isValid: boolean
  errors: string[]
  warnings: string[]
}

export type FrameworkScorePreviewResponse = {
  score: number
  maximumScore: number
  isComplete: boolean
  requiredCount: number
  resolvedRequiredCount: number
}

export type FrameworkAuditEvent = {
  id: string
  frameworkId: string
  frameworkVersionId: string | null
  eventType: string
  userId: string
  targetOrganizationId: string
  actorOrganizationId: string | null
  accessPath: string
  designation: string | null
  accessGrantId: string | null
  detailsJson: string | null
  occurredAtUtc: string
}

function frameworkBase(
  organizationId: string,
) {
  return `/api/organizations/${organizationId}/frameworks`
}

export async function listFrameworks(
  organizationId: string,
) {
  const response =
    await apiClient.get<FrameworkSummary[]>(
      frameworkBase(organizationId),
    )

  return response.data
}

export async function getFramework(
  organizationId: string,
  frameworkId: string,
) {
  const response =
    await apiClient.get<FrameworkDetail>(
      `${frameworkBase(organizationId)}/${frameworkId}`,
    )

  return response.data
}

export async function createFramework(
  organizationId: string,
  request: {
    code: string
    name: string
    description: string | null
  },
) {
  const response =
    await apiClient.post<FrameworkSummary>(
      frameworkBase(organizationId),
      request,
    )

  return response.data
}

export async function createFrameworkVersion(
  organizationId: string,
  frameworkId: string,
  request: {
    versionLabel: string
    revision: string
    level: string | null
    profile: string | null
    sourceVersionId: string | null
  },
) {
  const response =
    await apiClient.post<FrameworkVersionSummary>(
      `${frameworkBase(organizationId)}/${frameworkId}/versions`,
      request,
    )

  return response.data
}

export async function getFrameworkVersion(
  organizationId: string,
  frameworkId: string,
  versionId: string,
) {
  const response =
    await apiClient.get<FrameworkVersionDetail>(
      `${frameworkBase(organizationId)}/${frameworkId}/versions/${versionId}`,
    )

  return response.data
}

export async function replaceFrameworkVersion(
  organizationId: string,
  frameworkId: string,
  versionId: string,
  request: ReplaceFrameworkVersionRequest,
) {
  const response =
    await apiClient.put<FrameworkVersionDetail>(
      `${frameworkBase(organizationId)}/${frameworkId}/versions/${versionId}`,
      request,
    )

  return response.data
}

export async function validateFrameworkVersion(
  organizationId: string,
  frameworkId: string,
  versionId: string,
) {
  const response =
    await apiClient.post<FrameworkValidationResponse>(
      `${frameworkBase(organizationId)}/${frameworkId}/versions/${versionId}/validate`,
    )

  return response.data
}

export async function previewFrameworkScore(
  organizationId: string,
  frameworkId: string,
  versionId: string,
  determinations: {
    nodeKey: string
    evaluationState: string
  }[],
) {
  const response =
    await apiClient.post<FrameworkScorePreviewResponse>(
      `${frameworkBase(organizationId)}/${frameworkId}/versions/${versionId}/score-preview`,
      {
        determinations,
      },
    )

  return response.data
}

export async function publishFrameworkVersion(
  organizationId: string,
  frameworkId: string,
  versionId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<FrameworkVersionDetail>(
      `${frameworkBase(organizationId)}/${frameworkId}/versions/${versionId}/publish`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function archiveFrameworkVersion(
  organizationId: string,
  frameworkId: string,
  versionId: string,
  expectedConcurrencyToken: string,
) {
  await apiClient.post(
    `${frameworkBase(organizationId)}/${frameworkId}/versions/${versionId}/archive`,
    {
      expectedConcurrencyToken,
    },
  )
}

export async function archiveFramework(
  organizationId: string,
  frameworkId: string,
  expectedConcurrencyToken: string,
) {
  await apiClient.post(
    `${frameworkBase(organizationId)}/${frameworkId}/archive`,
    {
      expectedConcurrencyToken,
    },
  )
}

export async function deleteUnusedFramework(
  organizationId: string,
  frameworkId: string,
  expectedConcurrencyToken: string,
) {
  await apiClient.delete(
    `${frameworkBase(organizationId)}/${frameworkId}`,
    {
      params: {
        expectedConcurrencyToken,
      },
    },
  )
}
export async function getFrameworkAudit(
  organizationId: string,
  frameworkId: string,
) {
  const response =
    await apiClient.get<FrameworkAuditEvent[]>(
      `${frameworkBase(organizationId)}/${frameworkId}/audit`,
    )

  return response.data
}