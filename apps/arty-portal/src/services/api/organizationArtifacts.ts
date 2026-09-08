import {
  apiClient,
} from './client'

export type OrganizationArtifactLibrarySortField =
  | 'name'
  | 'artifactType'
  | 'framework'
  | 'objectiveMappingCount'
  | 'assessmentUseCount'
  | 'collectionMethod'
  | 'lastUpdated'
  | 'status'

export type OrganizationArtifactLibrarySortDirection =
  'asc' |
  'desc'

export type OrganizationArtifactLibraryItem = {
  artifactId: string
  ownerOrganizationId: string
  ownershipKind: string
  accessClassification: string
  name: string
  description: string | null
  artifactType: string
  status: string
  isArchived: boolean
  isDeleted: boolean
  deletedAtUtc: string | null
  archivedFromStatus: string | null
  archiveReason: string | null
  restoredAtUtc: string | null
  collectionMethod: string
  sourceType: string
  sourceSystem: string | null
  artifactDefinitionId: string | null
  artifactDefinitionVersionId: string | null
  currentVersionId: string | null
  currentFinalizedVersionId: string | null
  versionCount: number
  assessmentUseCount: number
  createdAtUtc: string
  updatedAtUtc: string | null
  concurrencyToken: string
  frameworkId: string | null
  frameworkName: string | null
  frameworkVersionId: string | null
  objectiveMappingCount: number
}

export type OrganizationArtifactLibraryResult = {
  items: OrganizationArtifactLibraryItem[]
  totalCount: number
  page: number
  pageSize: number
}

export type OrganizationArtifactAssessmentPrimaryResource = {
  assignmentId: string
  roleKey: string
  roleName: string
  assignedUserId: string
  displayName?: string | null
}

export type OrganizationArtifactAssessmentUse = {
  associationId: string
  assessmentId: string
  artifactVersionId: string | null
  isActive: boolean
  assessmentFrameworkNodeIds: string[]
  linkedAtUtc: string
  assessmentName?: string | null
  assessmentType?: string | null
  assessmentStatus?: string | null
  artifactDueDate?: string | null
  lastActivityAtUtc?: string | null
  primaryResources?:
    OrganizationArtifactAssessmentPrimaryResource[]
  submissionStatus?: string | null
  evidenceRequestCount?: number
}
export type OrganizationArtifactRecentActivity = {
  auditEventId: string
  eventType: string
  assessmentId: string | null
  artifactVersionId: string | null
  userId: string
  actorOrganizationId: string
  accessPath: string
  designation: string | null
  occurredAtUtc: string
}

export type OrganizationArtifactApplicabilityValueSelection = {
  valueId: string
  stableKey: string
  name: string
}

export type OrganizationArtifactApplicabilitySelection = {
  definitionId: string
  stableKey: string
  name: string
  selectionMode:
    | 'Single'
    | 'Multiple'
  values:
    OrganizationArtifactApplicabilityValueSelection[]
}

export type OrganizationArtifactApplicabilitySelectionInput = {
  definitionId: string
  valueIds: readonly string[]
}

export type ReplaceOrganizationArtifactApplicabilityRequest = {
  expectedConcurrencyToken: string
  selections:
    readonly OrganizationArtifactApplicabilitySelectionInput[]
}

export type OrganizationArtifactApplicabilityMutationResult = {
  artifactId: string
  concurrencyToken: string
  applicability:
    OrganizationArtifactApplicabilitySelection[]
}

export type OrganizationArtifactObjectiveMappingInput = {
  frameworkId: string
  frameworkVersionId: string
  frameworkNodeId: string
  logicalNodeId: string
  mappingRationale?: string | null
}

export type OrganizationArtifactRichTextDocument = {
  schemaVersion: number
  contentJson: string
}

export type OrganizationArtifactRichTextInput = {
  description:
    OrganizationArtifactRichTextDocument | null
  collectionInstructions:
    OrganizationArtifactRichTextDocument | null
  reviewerGuidance:
    OrganizationArtifactRichTextDocument | null
}

export type OrganizationArtifactRichText =
  OrganizationArtifactRichTextInput
export type OrganizationArtifactConfigurationInput = {
  expectedFileNamePattern?: string | null
  expectedFileExtensions?: readonly string[]
  collectionInstructions?: string | null
  reviewerGuidance?: string | null
}


export type OrganizationArtifactObjectiveMapping = {
  mappingId: string
  frameworkId: string
  frameworkVersionId: string
  frameworkNodeId: string
  logicalNodeId: string
  objectiveCode: string
  objectiveTitle: string
  controlCode: string | null
  controlTitle: string | null
  domainTitle: string | null
  mappingRationale: string | null
  createdAtUtc: string
  updatedAtUtc: string | null
}

export type OrganizationArtifactConfiguration = {
  expectedFileNamePattern: string | null
  expectedFileExtensions: string[]
  collectionInstructions: string | null
  reviewerGuidance: string | null
  artimationDefinitionId: string | null
  artimationVersionId: string | null
  integrationConnectionId: string | null
  scheduleExpression: string | null
  automationConfigurationJson: string
  concurrencyToken: string
}

export type CreateOrganizationArtifactRequest = {
  name: string
  description?: string | null
  artifactType?: string | null
  collectionMethod?: string | null
  sourceType?: string | null
  sourceSystem?: string | null
  artifactDefinitionId?: string | null
  artifactDefinitionVersionId?: string | null
  originOperationId?: string | null
  metadataJson?: string | null
  provenanceJson?: string | null
  applicabilitySelections?:
    readonly OrganizationArtifactApplicabilitySelectionInput[]
  objectiveMappings?:
    readonly OrganizationArtifactObjectiveMappingInput[]
  configuration?:
    OrganizationArtifactConfigurationInput | null
}

export type UpdateOrganizationArtifactRequest = {
  name: string
  description: string | null
  artifactType: string
  collectionMethod:
    | 'Manual'
    | 'Automatic'
  sourceType: string
  sourceSystem: string | null
  configuration:
    OrganizationArtifactConfigurationInput | null
  expectedConcurrencyToken: string
  richText?:
    OrganizationArtifactRichTextInput | null
  editLeaseToken?: string | null
  editLeaseClientInstanceId?: string | null}
export type DuplicateOrganizationArtifactRequest = {
  name: string
  expectedConcurrencyToken: string
  operationId: string
}

export type OrganizationArtifactLifecycleMutationResult = {
  artifactId: string
  status: string
  isArchived: boolean
  isDeleted: boolean
  deletedAtUtc: string | null
  archivedFromStatus: string | null
  archiveReason: string | null
  restoredAtUtc: string | null
  concurrencyToken: string
}

export type OrganizationArtifactDetail = {
  artifact:
    OrganizationArtifactLibraryItem
  assessmentUses:
    OrganizationArtifactAssessmentUse[]
  applicability?:
    OrganizationArtifactApplicabilitySelection[]
  objectiveMappings?:
    OrganizationArtifactObjectiveMapping[]
  configuration?:
    OrganizationArtifactConfiguration | null
  recentActivity?:
    OrganizationArtifactRecentActivity[]
  richText?:
    OrganizationArtifactRichText | null
}
export type OrganizationArtifactLibraryQuery = {
  search?: string
  includeArchived?: boolean
  includeDeleted?: boolean
  deletedOnly?: boolean
  page?: number
  pageSize?: number
  status?: string
  artifactType?: string
  framework?: string
  collectionMethod?: string
  assessmentUsage?: 'used' | 'unused'
  updatedWithinDays?: number
  sourceType?: string
  applicability?: readonly string[]

  sortField?: OrganizationArtifactLibrarySortField
  sortDirection?: OrganizationArtifactLibrarySortDirection
}

export type LinkOrganizationArtifactToAssessmentRequest = {
  artifactVersionId?: string | null
  assessmentFrameworkNodeIds:
    readonly string[]
  linkReason?: string | null
}

export type OrganizationArtifactAssessmentLinkResult = {
  associationId: string
  assessmentId: string
  artifactId: string
  artifactVersionId: string | null
  [key: string]: unknown
}

export function organizationArtifactLibraryBase(
  organizationId: string,
) {
  return (
    `/api/organizations/${organizationId}` +
    '/artifacts/library'
  )
}

export function organizationArtifactLibraryItemRoute(
  organizationId: string,
  artifactId: string,
) {
  return (
    `${organizationArtifactLibraryBase(
      organizationId,
    )}/${artifactId}`
  )
}

function setTextQueryParameter(
  params: URLSearchParams,
  key: string,
  value: string | undefined,
) {
  const normalized =
    value?.trim()

  if (normalized) {
    params.set(
      key,
      normalized,
    )
  }
}

export function buildOrganizationArtifactLibraryQuery(
  query: OrganizationArtifactLibraryQuery,
) {
  const params =
    new URLSearchParams()

  setTextQueryParameter(
    params,
    'search',
    query.search,
  )

  if (
    query.includeArchived !== undefined
  ) {
    params.set(
      'includeArchived',
      String(query.includeArchived),
    )
  }

  if (
    query.includeDeleted !== undefined
  ) {
    params.set(
      'includeDeleted',
      String(query.includeDeleted),
    )
  }

  if (
    query.deletedOnly !== undefined
  ) {
    params.set(
      'deletedOnly',
      String(query.deletedOnly),
    )
  }

  if (
    query.page !== undefined
  ) {
    params.set(
      'page',
      String(query.page),
    )
  }

  if (
    query.pageSize !== undefined
  ) {
    params.set(
      'pageSize',
      String(query.pageSize),
    )
  }

  setTextQueryParameter(
    params,
    'status',
    query.status,
  )

  setTextQueryParameter(
    params,
    'artifactType',
    query.artifactType,
  )

  setTextQueryParameter(
    params,
    'framework',
    query.framework,
  )

  setTextQueryParameter(
    params,
    'collectionMethod',
    query.collectionMethod,
  )

  setTextQueryParameter(
    params,
    'assessmentUsage',
    query.assessmentUsage,
  )

  if (
    query.updatedWithinDays !== undefined
  ) {
    params.set(
      'updatedWithinDays',
      String(query.updatedWithinDays),
    )
  }

  setTextQueryParameter(
    params,
    'sourceType',
    query.sourceType,
  )

  for (
    const applicabilityFilter
    of query.applicability ?? []
  ) {
    const normalized =
      applicabilityFilter.trim()

    if (normalized) {
      params.append(
        'applicability',
        normalized,
      )
    }
  }

  setTextQueryParameter(
    params,
    'sortField',
    query.sortField,
  )

  setTextQueryParameter(
    params,
    'sortDirection',
    query.sortDirection,
  )

  return params
}

export async function listOrganizationArtifacts(
  organizationId: string,
  query: OrganizationArtifactLibraryQuery = {},
) {
  const response =
    await apiClient.get<
      OrganizationArtifactLibraryResult
    >(
      organizationArtifactLibraryBase(
        organizationId,
      ),
      {
        params:
          buildOrganizationArtifactLibraryQuery(
            query,
          ),
      },
    )

  return response.data
}

export async function createOrganizationArtifact(
  organizationId: string,
  request:
    CreateOrganizationArtifactRequest,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactLibraryItem
    >(
      organizationArtifactLibraryBase(
        organizationId,
      ),
      request,
    )

  return response.data
}

export async function getOrganizationArtifact(
  organizationId: string,
  artifactId: string,
) {
  const response =
    await apiClient.get<
      OrganizationArtifactDetail
    >(
      organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      ),
    )

  return response.data
}

export async function updateOrganizationArtifact(
  organizationId: string,
  artifactId: string,
  request:
    UpdateOrganizationArtifactRequest,
) {
  const response =
    await apiClient.put<
      OrganizationArtifactDetail
    >(
      organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      ),
      request,
    )

  return response.data
}

export async function archiveOrganizationArtifact(
  organizationId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
  reason: string | null,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactLifecycleMutationResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/archive`,
      {
        expectedConcurrencyToken,
        reason,
      },
    )

  return response.data
}

export async function restoreOrganizationArtifact(
  organizationId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactLifecycleMutationResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/restore`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function deleteOrganizationArtifact(
  organizationId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
  reason: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactLifecycleMutationResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/delete`,
      {
        expectedConcurrencyToken,
        reason,
      },
    )

  return response.data
}

export async function restoreDeletedOrganizationArtifact(
  organizationId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactLifecycleMutationResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/restore-deleted`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function duplicateOrganizationArtifact(
  organizationId: string,
  artifactId: string,
  request:
    DuplicateOrganizationArtifactRequest,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactLibraryItem
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/duplicate`,
      request,
    )

  return response.data
}

export async function replaceOrganizationArtifactApplicability(
  organizationId: string,
  artifactId: string,
  request:
    ReplaceOrganizationArtifactApplicabilityRequest,
) {
  const response =
    await apiClient.put<
      OrganizationArtifactApplicabilityMutationResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/applicability`,
      request,
    )

  return response.data
}

export async function linkOrganizationArtifactToAssessment(
  organizationId: string,
  artifactId: string,
  assessmentId: string,
  request:
    LinkOrganizationArtifactToAssessmentRequest,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactAssessmentLinkResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/assessments/${assessmentId}/link`,
      request,
    )

  return response.data
}

export type OrganizationArtifactObjectiveMappingMutationInput = {
  frameworkId: string
  frameworkVersionId: string
  frameworkNodeId: string
  logicalNodeId: string
  mappingRationale?: string | null
}

export type OrganizationArtifactObjectiveMappingMutationResult = {
  artifactId: string
  concurrencyToken: string
  objectiveMappingCount: number
  mappings:
    OrganizationArtifactObjectiveMapping[]
}

export async function addOrganizationArtifactObjectiveMappings(
  organizationId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
  mappings:
    readonly OrganizationArtifactObjectiveMappingMutationInput[],
) {
  const response =
    await apiClient.post<
      OrganizationArtifactObjectiveMappingMutationResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/objective-mappings`,
      {
        expectedConcurrencyToken,
        mappings,
      },
    )

  return response.data
}

export async function updateOrganizationArtifactObjectiveMappingRationale(
  organizationId: string,
  artifactId: string,
  mappingId: string,
  expectedConcurrencyToken: string,
  mappingRationale: string | null,
) {
  const response =
    await apiClient.put<
      OrganizationArtifactObjectiveMappingMutationResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/objective-mappings/${encodeURIComponent(
        mappingId,
      )}/rationale`,
      {
        expectedConcurrencyToken,
        mappingRationale,
      },
    )

  return response.data
}

export async function removeOrganizationArtifactObjectiveMapping(
  organizationId: string,
  artifactId: string,
  mappingId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactObjectiveMappingMutationResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/objective-mappings/${encodeURIComponent(
        mappingId,
      )}/remove`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export type OrganizationArtifactRichTextAssetStatus =
  | 'Created'
  | 'Uploading'
  | 'Quarantined'
  | 'Released'
  | 'Rejected'
  | 'Failed'
  | 'Aborted'

export type OrganizationArtifactRichTextAssetSecurityState =
  | 'Quarantined'
  | 'Released'
  | 'Rejected'

export type OrganizationArtifactRichTextAssetScanStatus =
  | 'Pending'
  | 'Running'
  | 'Clean'
  | 'Malicious'
  | 'Error'
  | null

export type OrganizationArtifactRichTextAssetResult = {
  assetId: string
  artifactId: string
  status:
    OrganizationArtifactRichTextAssetStatus
  securityState:
    OrganizationArtifactRichTextAssetSecurityState
  scanStatus:
    OrganizationArtifactRichTextAssetScanStatus
  fileName: string
  contentType: string
  fileSizeBytes: number
  sha256: string
  partSizeBytes: number
  partCount: number
  completedPartCount: number
  completedBytes: number
  signatureVerified: boolean
  scanAttemptNumber: number
  expiresAtUtc: string
  completedAtUtc: string | null
  releasedAtUtc: string | null
  rejectedAtUtc: string | null
  errorCode: string | null
  errorMessage: string | null
  concurrencyToken: string
}

export type StartOrganizationArtifactRichTextAssetRequest = {
  operationId: string
  fileName: string
  contentType: string
  fileSizeBytes: number
  expectedSha256: string
}

export type OrganizationArtifactRichTextAssetPartAuthorization = {
  uploadUri: string
  expiresAtUtc: string
  requiredHeaders:
    Record<string, string>
}

export type CompleteOrganizationArtifactRichTextAssetPartRequest = {
  bytes: number
  sha256: string
  providerETag: string
}

export type OrganizationArtifactRichTextAssetConcurrencyRequest = {
  expectedConcurrencyToken: string
}

export type OrganizationArtifactRichTextAssetViewAuthorization = {
  assetId: string
  artifactId: string
  contentType: string
  fileSizeBytes: number
  sha256: string
  downloadUri: string
  expiresAtUtc: string
  requiredHeaders:
    Record<string, string>
}

export function organizationArtifactRichTextAssetBase(
  organizationId: string,
  artifactId: string,
) {
  return (
    `${organizationArtifactLibraryItemRoute(
      organizationId,
      artifactId,
    )}/rich-text-assets`
  )
}

export function organizationArtifactRichTextAssetRoute(
  organizationId: string,
  artifactId: string,
  assetId: string,
) {
  return (
    `${organizationArtifactRichTextAssetBase(
      organizationId,
      artifactId,
    )}/${assetId}`
  )
}

export async function startOrganizationArtifactRichTextAsset(
  organizationId: string,
  artifactId: string,
  request:
    StartOrganizationArtifactRichTextAssetRequest,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetResult
    >(
      organizationArtifactRichTextAssetBase(
        organizationId,
        artifactId,
      ),
      request,
    )

  return response.data
}

export async function getOrganizationArtifactRichTextAsset(
  organizationId: string,
  artifactId: string,
  assetId: string,
) {
  const response =
    await apiClient.get<
      OrganizationArtifactRichTextAssetResult
    >(
      organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      ),
    )

  return response.data
}

export async function authorizeOrganizationArtifactRichTextAssetPart(
  organizationId: string,
  artifactId: string,
  assetId: string,
  partNumber: number,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetPartAuthorization
    >(
      `${organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      )}/parts/${partNumber}/authorize`,
    )

  return response.data
}

export async function completeOrganizationArtifactRichTextAssetPart(
  organizationId: string,
  artifactId: string,
  assetId: string,
  partNumber: number,
  request:
    CompleteOrganizationArtifactRichTextAssetPartRequest,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetResult
    >(
      `${organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      )}/parts/${partNumber}/complete`,
      request,
    )

  return response.data
}

export async function completeOrganizationArtifactRichTextAsset(
  organizationId: string,
  artifactId: string,
  assetId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetResult
    >(
      `${organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      )}/complete`,
      {
        expectedConcurrencyToken,
      } satisfies
        OrganizationArtifactRichTextAssetConcurrencyRequest,
    )

  return response.data
}

export async function retryOrganizationArtifactRichTextAssetScan(
  organizationId: string,
  artifactId: string,
  assetId: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetResult
    >(
      `${organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      )}/scan/retry`,
    )

  return response.data
}

export async function refreshOrganizationArtifactRichTextAssetScan(
  organizationId: string,
  artifactId: string,
  assetId: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetResult
    >(
      `${organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      )}/scan/refresh`,
    )

  return response.data
}

export async function authorizeOrganizationArtifactRichTextAssetView(
  organizationId: string,
  artifactId: string,
  assetId: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetViewAuthorization
    >(
      `${organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      )}/view-authorization`,
    )

  return response.data
}

export async function abortOrganizationArtifactRichTextAsset(
  organizationId: string,
  artifactId: string,
  assetId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetResult
    >(
      `${organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      )}/abort`,
      {
        expectedConcurrencyToken,
      } satisfies
        OrganizationArtifactRichTextAssetConcurrencyRequest,
    )

  return response.data
}

export type OrganizationArtifactRichTextAssetPreviewAuthorization = {
  assetId: string
  artifactId: string
  contentType: string
  fileSizeBytes: number
  sha256: string
  width: number
  height: number
  downloadUri: string
  expiresAtUtc: string
  requiredHeaders:
    Record<string, string>
}

export async function authorizeOrganizationArtifactRichTextAssetPreview(
  organizationId: string,
  artifactId: string,
  assetId: string,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactRichTextAssetPreviewAuthorization
    >(
      `${organizationArtifactRichTextAssetRoute(
        organizationId,
        artifactId,
        assetId,
      )}/preview-authorization`,
    )

  return response.data
}
