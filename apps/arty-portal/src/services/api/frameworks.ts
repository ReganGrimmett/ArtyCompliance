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

export type FrameworkImportRequest = {
  code: string
  name: string
  description: string | null
  versionLabel: string
  revision: string
  level: string | null
  profile: string | null
  terminologyJson: string | null
  nodes: FrameworkNodeInput[]
  scoringProfile:
    FrameworkScoringProfileInput |
    null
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

export async function importFramework(
  organizationId: string,
  request: FrameworkImportRequest,
) {
  const response =
    await apiClient.post<FrameworkDetail>(
      `${frameworkBase(organizationId)}/import`,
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
  const response =
    await apiClient.post<FrameworkDetail>(
      `${frameworkBase(
        organizationId,
      )}/${frameworkId}/archive`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function unarchiveFramework(
  organizationId: string,
  frameworkId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<FrameworkDetail>(
      `${frameworkBase(
        organizationId,
      )}/${frameworkId}/unarchive`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}
export type FrameworkDeletionReferenceSummary = {
  assessmentCount: number
  assessmentLineageCount: number
  assessmentNodeCount: number
  artifactDefinitionMappingCount: number
  organizationArtifactMappingCount: number
  evidenceBindingCount: number
  sourceDocumentLinkCount: number
  semanticBridgeCount: number
  totalReferenceCount: number
}

export type FrameworkDeletionEligibility = {
  frameworkId: string
  canDeletePermanently: boolean
  code: string
  message: string
  versionCount: number
  concurrencyToken: string
  references:
    FrameworkDeletionReferenceSummary
}

export async function getFrameworkDeletionEligibility(
  organizationId: string,
  frameworkId: string,
) {
  const response =
    await apiClient.get<
      FrameworkDeletionEligibility
    >(
      `${frameworkBase(
        organizationId,
      )}/${frameworkId}/deletion-eligibility`,
    )

  return response.data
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
/*
 * STEP238IA_FRAMEWORK_DRILLDOWN_API
 *
 * Read-only enterprise Framework workspace projections.
 * Existing full-version APIs remain intact for authoring and
 * consumers that require the complete immutable node snapshot.
 */

export type FrameworkDrilldownVersion = {
  id: string
  frameworkId: string
  versionLabel: string
  revision: string
  level: string | null
  profile: string | null
  status: string
  isCurrentPublished: boolean
  concurrencyToken: string
  createdAtUtc: string
  updatedAtUtc: string | null
  publishedAtUtc: string | null
}

export type FrameworkDrilldownScoringSummary = {
  name: string
  method: string
  presetKey: string | null
  initialScore: number
  allowNegativeScores: boolean
  minimumScore: number | null
  maximumScore: number | null
  ruleCount: number
  scoreBearingNodeCount: number
}

export type FrameworkDrilldownRelationshipSummary = {
  frameworkId: string
  frameworkVersionId: string | null
  logicalNodeId: string | null
  isNodeScoped: boolean
  assessmentCount: number
  assessmentNodeCount: number
  artifactDefinitionMappingCount: number
  organizationArtifactMappingCount: number
  evidenceBindingCount: number
  sourceDocumentLinkCount: number
  versionSemanticBridgeCount: number
}

export type FrameworkDrilldownOverview = {
  frameworkId: string
  code: string
  name: string
  description: string | null
  layer: string
  originOrganizationId: string
  currentPublishedVersionId: string | null
  isArchived: boolean
  version: FrameworkDrilldownVersion | null
  nodeCount: number
  domainCount: number
  controlCount: number
  objectiveCount: number
  otherNodeCount: number
  scoring: FrameworkDrilldownScoringSummary | null
  relationships: FrameworkDrilldownRelationshipSummary
}

export type FrameworkDrilldownBreadcrumbItem = {
  id: string
  logicalNodeId: string
  code: string
  title: string
  canonicalType: string
  displayType: string
}

export type FrameworkDrilldownHierarchyItem = {
  id: string
  logicalNodeId: string
  parentNodeId: string | null
  key: string
  canonicalType: string
  displayType: string
  code: string
  title: string
  sortOrder: number
  isAssessable: boolean
  isScoreBearing: boolean
  allowNotApplicable: boolean
  rollupFromChildren: boolean
  inheritanceAllowed: boolean
  isSupplemental: boolean
  childCount: number
  descendantDomainCount: number
  descendantControlCount: number
  descendantObjectiveCount: number
  breadcrumbs: FrameworkDrilldownBreadcrumbItem[]
}

export type FrameworkDrilldownHierarchySort =
  | 'sortOrder'
  | 'code'
  | 'title'
  | 'type'

export type FrameworkDrilldownSortDirection =
  | 'asc'
  | 'desc'

export type FrameworkDrilldownHierarchyQuery = {
  parentNodeId?: string | null
  searchAll?: boolean
  search?: string
  canonicalType?: string
  sortBy?: FrameworkDrilldownHierarchySort
  sortDirection?: FrameworkDrilldownSortDirection
  page?: number
  pageSize?: number
}

export type FrameworkDrilldownHierarchyResponse = {
  frameworkId: string
  frameworkVersionId: string
  parentNodeId: string | null
  searchAll: boolean
  search: string | null
  canonicalType: string | null
  sortBy: string
  sortDirection: string
  totalCount: number
  page: number
  pageSize: number
  items: FrameworkDrilldownHierarchyItem[]
}

export type FrameworkDrilldownScoringRule = {
  id: string
  metDelta: number
  notMetDelta: number
  needsEvidenceDelta: number
  notApplicableDelta: number
  isRequiredForCompletion: boolean
}

export type FrameworkDrilldownNodeDetail = {
  frameworkId: string
  frameworkCode: string
  frameworkName: string
  frameworkVersionId: string
  versionLabel: string
  revision: string
  level: string | null
  profile: string | null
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
  discussion: string | null
  furtherDiscussion: string | null
  sourceDocument: string | null
  sourceVersion: string | null
  sourcePublication: string | null
  sourceUrl: string | null
  sourceSha256: string | null
  sourceReference: string | null
  sourcePageStart: number | null
  sourcePageEnd: number | null
  objectiveSourcePage: number | null
  discussionSourcePage: number | null
  furtherDiscussionSourcePageStart: number | null
  furtherDiscussionSourcePageEnd: number | null
  sortOrder: number
  isAssessable: boolean
  isScoreBearing: boolean
  allowNotApplicable: boolean
  rollupFromChildren: boolean
  inheritanceAllowed: boolean
  isSupplemental: boolean
  childCount: number
  descendantDomainCount: number
  descendantControlCount: number
  descendantObjectiveCount: number
  breadcrumbs: FrameworkDrilldownBreadcrumbItem[]
  scoringRule: FrameworkDrilldownScoringRule | null
}

export type FrameworkDrilldownAssessmentUsage = {
  assessmentId: string
  name: string
  assessmentType: string
  status: string
  isFinalized: boolean
  progressPercent: number
  readinessPercent: number | null
  createdAtUtc: string
  updatedAtUtc: string | null
}

export type FrameworkDrilldownUsageSort =
  | 'name'
  | 'status'
  | 'type'
  | 'progress'
  | 'created'
  | 'updated'

export type FrameworkDrilldownUsageQuery = {
  logicalNodeId?: string | null
  search?: string
  status?: string
  assessmentType?: string
  sortBy?: FrameworkDrilldownUsageSort
  sortDirection?: FrameworkDrilldownSortDirection
  page?: number
  pageSize?: number
}

export type FrameworkDrilldownUsageResponse = {
  frameworkId: string
  frameworkVersionId: string
  logicalNodeId: string | null
  search: string | null
  status: string | null
  assessmentType: string | null
  sortBy: string
  sortDirection: string
  totalCount: number
  page: number
  pageSize: number
  items: FrameworkDrilldownAssessmentUsage[]
}

function drilldownParams(
  values:
    Record<
      string,
      string |
      number |
      boolean |
      null |
      undefined
    >,
) {
  const params =
    new URLSearchParams()

  for (
    const [
      key,
      value,
    ] of Object.entries(
      values,
    )
  ) {
    if (
      value === undefined ||
      value === null ||
      value === ''
    ) {
      continue
    }

    params.set(
      key,
      String(value),
    )
  }

  const query =
    params.toString()

  return query
    ? `?${query}`
    : ''
}

export async function getFrameworkDrilldownWorkspace(
  organizationId: string,
  frameworkId: string,
  versionId?: string | null,
) {
  const query =
    drilldownParams({
      versionId:
        versionId ?? undefined,
    })

  const response =
    await apiClient.get<
      FrameworkDrilldownOverview
    >(
      `${frameworkBase(
        organizationId,
      )}/${frameworkId}/workspace${query}`,
    )

  return response.data
}

export async function getFrameworkDrilldownHierarchy(
  organizationId: string,
  frameworkId: string,
  versionId: string,
  query:
    FrameworkDrilldownHierarchyQuery = {},
) {
  const queryString =
    drilldownParams({
      parentNodeId:
        query.parentNodeId ??
        undefined,
      searchAll:
        query.searchAll ||
        undefined,
      search:
        query.search?.trim() ||
        undefined,
      canonicalType:
        query.canonicalType?.trim() ||
        undefined,
      sortBy:
        query.sortBy,
      sortDirection:
        query.sortDirection,
      page:
        query.page,
      pageSize:
        query.pageSize,
    })

  const response =
    await apiClient.get<
      FrameworkDrilldownHierarchyResponse
    >(
      `${frameworkBase(
        organizationId,
      )}/${frameworkId}/versions/${versionId}/hierarchy${queryString}`,
    )

  return response.data
}

export async function getFrameworkDrilldownNode(
  organizationId: string,
  frameworkId: string,
  versionId: string,
  nodeId: string,
) {
  const response =
    await apiClient.get<
      FrameworkDrilldownNodeDetail
    >(
      `${frameworkBase(
        organizationId,
      )}/${frameworkId}/versions/${versionId}/nodes/${nodeId}`,
    )

  return response.data
}

export async function getFrameworkDrilldownRelationships(
  organizationId: string,
  frameworkId: string,
  versionId: string,
  logicalNodeId?: string | null,
) {
  const query =
    drilldownParams({
      logicalNodeId:
        logicalNodeId ??
        undefined,
    })

  const response =
    await apiClient.get<
      FrameworkDrilldownRelationshipSummary
    >(
      `${frameworkBase(
        organizationId,
      )}/${frameworkId}/versions/${versionId}/relationships${query}`,
    )

  return response.data
}

export async function getFrameworkDrilldownUsage(
  organizationId: string,
  frameworkId: string,
  versionId: string,
  query:
    FrameworkDrilldownUsageQuery = {},
) {
  const queryString =
    drilldownParams({
      logicalNodeId:
        query.logicalNodeId ??
        undefined,
      search:
        query.search?.trim() ||
        undefined,
      status:
        query.status?.trim() ||
        undefined,
      assessmentType:
        query.assessmentType
          ?.trim() ||
        undefined,
      sortBy:
        query.sortBy,
      sortDirection:
        query.sortDirection,
      page:
        query.page,
      pageSize:
        query.pageSize,
    })

  const response =
    await apiClient.get<
      FrameworkDrilldownUsageResponse
    >(
      `${frameworkBase(
        organizationId,
      )}/${frameworkId}/versions/${versionId}/usage${queryString}`,
    )

  return response.data
}