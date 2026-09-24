import {
  apiClient,
} from './client'

import {
  getComplianceOperationsAccess,
} from './complianceOperationsAccess'

import {
  canComplianceOperation,
  complianceScopeKey,
  type ComplianceRequestScope,
} from '../../features/compliance/security/complianceOperationsAccess'

import {
  complianceOperationsPermissions as P,
  type ComplianceOperationsPermission,
} from '../../features/compliance/security/complianceOperationsPermissions'

import {
  validComplianceInventoryRecordId,
} from '../../features/compliance/models/complianceOperationsInventoryDetailModel'

import {
  isComplianceServiceAccountSubtype,
  type ComplianceInventoryOwnerCandidate,
} from '../../features/compliance/models/complianceOperationsInventoryGovernanceModel'

import {
  readServiceAccountSchedulePreview,
  type ServiceAccountReviewScheduleInput,
  type ServiceAccountReviewSchedulePreview,
} from '../../features/compliance/models/complianceOperationsServiceAccountScheduleModel'

type ReadScope =
  () =>
    ComplianceRequestScope
    | null

type JsonObject =
  Record<string, unknown>

export type ComplianceInventoryGovernanceCapabilities =
  Readonly<{
    organizationMutationAvailable: boolean
    canUsersClassify: boolean
    canDevicesClassify: boolean
    canServiceAccountsGovern: boolean
    canServiceAccountsConfirm: boolean
    canServiceAccountsExclude: boolean
    canSoftwareAuthorizeProduct: boolean
    canSoftwareAuthorizeVersion: boolean
    canSoftwareMarkUnauthorized: boolean
  }>

/*
 * STEP240OBR32FC3B_CLASSIFICATION_API
 */
export type SetComplianceClassificationRequest =
  Readonly<{
    expectedConcurrencyToken: string
    classificationKey: string
    reason: string | null
  }>

export type GovernComplianceServiceAccountRequest =
  Readonly<{
    expectedConcurrencyToken: string
    purpose: string | null
    businessOwnerUserId: string | null
    technicalOwnerUserId: string | null
    associatedApplicationService: string | null
    interactiveSignInAllowed: boolean | null
    expectedPrivilegeLevel: string | null
    expectedSystems: readonly string[]
    expirationOrReviewDateUtc: string | null
    reviewCadence: string | null
    nextReviewAtUtc: string | null
    notes: string | null
    exceptionJustification: string | null
    reason: string | null
    reviewSchedule?: ServiceAccountReviewScheduleInput
  }>

export type ConfirmComplianceServiceAccountRequest =
  Readonly<{
    expectedConcurrencyToken: string
    subtype: string
    reason: string | null
    governance?: GovernComplianceServiceAccountRequest
  }>

export type ExcludeComplianceServiceAccountRequest =
  Readonly<{
    expectedConcurrencyToken: string
    reason: string
  }>

export type ComplianceSoftwareGovernanceDecision =
  'authorize'
  | 'exception'
  | 'unauthorized'

export type ComplianceSoftwareGovernanceRequest =
  Readonly<{
    expectedConcurrencyToken: string
    reason: string | null
  }>

function object(
  value: unknown,
): value is JsonObject {
  return (
    value !==
      null &&
    typeof value ===
      'object' &&
    !Array.isArray(
      value,
    )
  )
}

function optionalString(
  value: unknown,
) {
  return typeof value ===
      'string' &&
    value.trim().length >
      0
    ? value.trim()
    : null
}

function requireGuid(
  value: string,
  label: string,
) {
  if (
    !validComplianceInventoryRecordId(
      value,
    )
  ) {
    throw new Error(
      `${label} is invalid.`,
    )
  }

  return value
}

function organizationScope(
  value:
    ComplianceRequestScope
    | null,
) {
  if (
    !value ||
    value.target.kind !==
      'Organization' ||
    !validComplianceInventoryRecordId(
      value.target.id,
    ) ||
    !validComplianceInventoryRecordId(
      value.targetOrganizationId,
    ) ||
    value.target.id.toLowerCase() !==
      value.targetOrganizationId.toLowerCase()
  ) {
    return null
  }

  return value
}

async function authorizeMutation(
  readScope: ReadScope,
  permission:
    ComplianceOperationsPermission,
  signal?: AbortSignal,
) {
  const issued =
    organizationScope(
      readScope(),
    )

  const issuedKey =
    issued
      ? complianceScopeKey(
          issued,
        )
      : null

  if (
    !issued ||
    !issuedKey ||
    signal?.aborted
  ) {
    throw new Error(
      'Compliance Operations governance mutations require an authorized Organization target.',
    )
  }

  const access =
    await getComplianceOperationsAccess(
      readScope,
      signal,
    )

  if (
    !canComplianceOperation(
      access,
      issued,
      permission,
    )
  ) {
    throw new Error(
      'The current security context does not authorize this Compliance Operations governance action.',
    )
  }

  return {
    issued,
    issuedKey,
  }
}

function assertMutationScopeStable(
  readScope: ReadScope,
  issuedKey: string,
  signal?: AbortSignal,
) {
  const live =
    readScope()

  if (
    signal?.aborted ||
    !live ||
    complianceScopeKey(
      live,
    ) !==
      issuedKey
  ) {
    throw new Error(
      'Compliance Operations workspace changed while the governance action was executing.',
    )
  }
}

async function postMutation(
  readScope: ReadScope,
  permission:
    ComplianceOperationsPermission,
  path:
    (
      organizationId:
        string,
    ) => string,
  request: unknown,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    await authorizeMutation(
      readScope,
      permission,
      signal,
    )

  const response =
    await apiClient.post<unknown>(
      path(
        issued.target.id,
      ),
      request,
      {
        signal,
      },
    )

  assertMutationScopeStable(
    readScope,
    issuedKey,
    signal,
  )

  return response.data
}

async function putMutation(
  readScope: ReadScope,
  permission:
    ComplianceOperationsPermission,
  path:
    (
      organizationId:
        string,
    ) => string,
  request: unknown,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    await authorizeMutation(
      readScope,
      permission,
      signal,
    )

  const response =
    await apiClient.put<unknown>(
      path(
        issued.target.id,
      ),
      request,
      {
        signal,
      },
    )

  assertMutationScopeStable(
    readScope,
    issuedKey,
    signal,
  )

  return response.data
}

export async function getComplianceInventoryGovernanceCapabilities(
  readScope: ReadScope,
  signal?: AbortSignal,
): Promise<ComplianceInventoryGovernanceCapabilities> {
  const issued =
    organizationScope(
      readScope(),
    )

  if (
    !issued ||
    signal?.aborted
  ) {
    return {
      organizationMutationAvailable:
        false,
      canUsersClassify:
        false,
      canDevicesClassify:
        false,
      canServiceAccountsGovern:
        false,
      canServiceAccountsConfirm:
        false,
      canServiceAccountsExclude:
        false,
      canSoftwareAuthorizeProduct:
        false,
      canSoftwareAuthorizeVersion:
        false,
      canSoftwareMarkUnauthorized:
        false,
    }
  }

  const access =
    await getComplianceOperationsAccess(
      readScope,
      signal,
    )

  const can =
    (
      permission:
        ComplianceOperationsPermission,
    ) =>
      canComplianceOperation(
        access,
        issued,
        permission,
      )

  /*
   * Governance editing can replace owner identifiers. Requiring Users.View
   * prevents a caller from unknowingly clearing hidden owner state and gives
   * the UI a canonical owner picker instead of raw GUID entry.
   */
  const canViewUsers =
    can(
      P.usersView,
    )

  return {
    organizationMutationAvailable:
      true,
    canUsersClassify:
      can(
        P.usersClassify,
      ),
    canDevicesClassify:
      can(
        P.devicesClassify,
      ),
    canServiceAccountsGovern:
      can(
        P.serviceAccountsGovern,
      ) &&
      canViewUsers,
    canServiceAccountsConfirm:
      can(
        P.serviceAccountsConfirm,
      ),
    canServiceAccountsExclude:
      can(
        P.serviceAccountsExclude,
      ),
    canSoftwareAuthorizeProduct:
      can(
        P.softwareAuthorizeProduct,
      ),
    canSoftwareAuthorizeVersion:
      can(
        P.softwareAuthorizeVersion,
      ),
    canSoftwareMarkUnauthorized:
      can(
        P.softwareMarkUnauthorized,
      ),
  }
}

export async function searchComplianceInventoryOwnerCandidates(
  readScope: ReadScope,
  search: string,
  signal?: AbortSignal,
): Promise<readonly ComplianceInventoryOwnerCandidate[]> {
  const {
    issued,
    issuedKey,
  } =
    await authorizeMutation(
      readScope,
      P.usersView,
      signal,
    )

  const query =
    new URLSearchParams()

  const normalizedSearch =
    search.trim()

  if (normalizedSearch) {
    query.set(
      'search',
      normalizedSearch,
    )
  }

  query.set(
    'page',
    '1',
  )
  query.set(
    'pageSize',
    '25',
  )
  query.set(
    'sort',
    'name',
  )
  query.set(
    'direction',
    'asc',
  )

  const response =
    await apiClient.get<unknown>(
      `/api/compliance-operations/targets/Organization/${encodeURIComponent(
        issued.target.id,
      )}/inventory/users?${query.toString()}`,
      {
        signal,
      },
    )

  assertMutationScopeStable(
    readScope,
    issuedKey,
    signal,
  )

  if (
    !object(
      response.data,
    ) ||
    !Array.isArray(
      response.data.items,
    )
  ) {
    throw new Error(
      'Compliance Operations owner search response is invalid.',
    )
  }

  return response.data.items
    .filter(
      object,
    )
    .map(
      value => {
        const id =
          typeof value.id ===
            'string'
            ? value.id
            : ''

        const displayName =
          optionalString(
            value.displayName,
          )

        if (
          !validComplianceInventoryRecordId(
            id,
          ) ||
          !displayName
        ) {
          return null
        }

        return {
          id,
          displayName,
          userPrincipalName:
            optionalString(
              value.userPrincipalName,
            ),
          email:
            optionalString(
              value.email,
            ),
        }
      },
    )
    .filter(
      (
        value,
      ): value is ComplianceInventoryOwnerCandidate =>
        value !==
        null,
    )
}

function validateClassificationMutation(
  request:
    SetComplianceClassificationRequest,
) {
  requireGuid(
    request.expectedConcurrencyToken,
    'Classification concurrency token',
  )

  if (
    !request.classificationKey
      .trim()
  ) {
    throw new Error(
      'Asset Type classification is required.',
    )
  }

  if (
    request.reason !==
      null &&
    request.reason.length >
      2000
  ) {
    throw new Error(
      'Classification reason cannot exceed 2000 characters.',
    )
  }
}

export function setComplianceUserClassification(
  readScope: ReadScope,
  userId: string,
  request:
    SetComplianceClassificationRequest,
  signal?: AbortSignal,
) {
  requireGuid(
    userId,
    'User identifier',
  )

  validateClassificationMutation(
    request,
  )

  return putMutation(
    readScope,
    P.usersClassify,
    organizationId =>
      `/api/organizations/${encodeURIComponent(
        organizationId,
      )}/compliance-operations/users/${encodeURIComponent(
        userId,
      )}/classification`,
    request,
    signal,
  )
}

export function setComplianceDeviceClassification(
  readScope: ReadScope,
  deviceId: string,
  request:
    SetComplianceClassificationRequest,
  signal?: AbortSignal,
) {
  requireGuid(
    deviceId,
    'Device identifier',
  )

  validateClassificationMutation(
    request,
  )

  return putMutation(
    readScope,
    P.devicesClassify,
    organizationId =>
      `/api/organizations/${encodeURIComponent(
        organizationId,
      )}/compliance-operations/devices/${encodeURIComponent(
        deviceId,
      )}/classification`,
    request,
    signal,
  )
}

export function governComplianceServiceAccount(
  readScope: ReadScope,
  profileId: string,
  request:
    GovernComplianceServiceAccountRequest,
  signal?: AbortSignal,
) {
  requireGuid(
    profileId,
    'Service Account profile identifier',
  )

  requireGuid(
    request.expectedConcurrencyToken,
    'Service Account concurrency token',
  )

  return putMutation(
    readScope,
    P.serviceAccountsGovern,
    organizationId =>
      `/api/organizations/${encodeURIComponent(
        organizationId,
      )}/compliance-operations/service-accounts/${encodeURIComponent(
        profileId,
      )}/govern`,
    request,
    signal,
  )
}

export async function confirmComplianceServiceAccount(
  readScope: ReadScope,
  profileId: string,
  request:
    ConfirmComplianceServiceAccountRequest,
  signal?: AbortSignal,
) {
  requireGuid(
    profileId,
    'Service Account profile identifier',
  )

  requireGuid(
    request.expectedConcurrencyToken,
    'Service Account concurrency token',
  )

  if (
    !request.subtype.trim()
  ) {
    throw new Error(
      'Service Account subtype is required.',
    )
  }

  if (request.governance) {
    if (
      request.governance.expectedConcurrencyToken !== request.expectedConcurrencyToken ||
      !request.governance.reviewSchedule
    ) {
      throw new Error('Confirmation requires one governance draft bound to the opening concurrency token.')
    }
    await authorizeMutation(readScope, P.serviceAccountsGovern, signal)
  }

  // Reject display labels and persistence-only sentinels before issuing a request.
  if (!isComplianceServiceAccountSubtype(request.subtype)) {
    throw new Error('Select a supported Service Account subtype.')
  }

  return postMutation(
    readScope,
    P.serviceAccountsConfirm,
    organizationId =>
      `/api/organizations/${encodeURIComponent(
        organizationId,
      )}/compliance-operations/service-accounts/${encodeURIComponent(
        profileId,
      )}/confirm`,
    request,
    signal,
  )
}

export async function previewComplianceServiceAccountReviewSchedule(
  readScope: ReadScope,
  profileId: string,
  expectedConcurrencyToken: string,
  reviewSchedule: ServiceAccountReviewScheduleInput,
  signal?: AbortSignal,
): Promise<ServiceAccountReviewSchedulePreview> {
  requireGuid(profileId, 'Service Account profile identifier')
  requireGuid(expectedConcurrencyToken, 'Service Account concurrency token')
  const data = await postMutation(
    readScope,
    P.serviceAccountsGovern,
    organizationId =>
      `/api/organizations/${encodeURIComponent(organizationId)}/compliance-operations/service-accounts/${encodeURIComponent(profileId)}/review-schedule-preview`,
    { expectedConcurrencyToken, reviewSchedule },
    signal,
  )
  return readServiceAccountSchedulePreview(data, reviewSchedule)
}

export function excludeComplianceServiceAccount(
  readScope: ReadScope,
  profileId: string,
  request:
    ExcludeComplianceServiceAccountRequest,
  signal?: AbortSignal,
) {
  requireGuid(
    profileId,
    'Service Account profile identifier',
  )

  requireGuid(
    request.expectedConcurrencyToken,
    'Service Account concurrency token',
  )

  if (
    !request.reason.trim()
  ) {
    throw new Error(
      'A reason is required when marking a candidate as Not a Service Account.',
    )
  }

  return postMutation(
    readScope,
    P.serviceAccountsExclude,
    organizationId =>
      `/api/organizations/${encodeURIComponent(
        organizationId,
      )}/compliance-operations/service-accounts/${encodeURIComponent(
        profileId,
      )}/not-service-account`,
    request,
    signal,
  )
}

function softwarePath(
  organizationId: string,
  level:
    'products'
    | 'versions',
  id: string,
  decision:
    ComplianceSoftwareGovernanceDecision,
) {
  return `/api/organizations/${encodeURIComponent(
    organizationId,
  )}/compliance-operations/software/${level}/${encodeURIComponent(
    id,
  )}/${decision}`
}

function softwarePermission(
  level:
    'products'
    | 'versions',
  decision:
    ComplianceSoftwareGovernanceDecision,
) {
  if (
    decision ===
    'unauthorized'
  ) {
    return P.softwareMarkUnauthorized
  }

  return level ===
    'products'
    ? P.softwareAuthorizeProduct
    : P.softwareAuthorizeVersion
}

function validateSoftwareDecision(
  request:
    ComplianceSoftwareGovernanceRequest,
  decision:
    ComplianceSoftwareGovernanceDecision,
) {
  requireGuid(
    request.expectedConcurrencyToken,
    'Software concurrency token',
  )

  if (
    (
      decision ===
        'exception' ||
      decision ===
        'unauthorized'
    ) &&
    !request.reason
      ?.trim()
  ) {
    throw new Error(
      'Exception and Unauthorized Software governance decisions require a reason.',
    )
  }
}

export function governComplianceSoftwareProduct(
  readScope: ReadScope,
  productId: string,
  decision:
    ComplianceSoftwareGovernanceDecision,
  request:
    ComplianceSoftwareGovernanceRequest,
  signal?: AbortSignal,
) {
  requireGuid(
    productId,
    'Software product identifier',
  )

  validateSoftwareDecision(
    request,
    decision,
  )

  return postMutation(
    readScope,
    softwarePermission(
      'products',
      decision,
    ),
    organizationId =>
      softwarePath(
        organizationId,
        'products',
        productId,
        decision,
      ),
    request,
    signal,
  )
}

export function governComplianceSoftwareVersion(
  readScope: ReadScope,
  versionId: string,
  decision:
    ComplianceSoftwareGovernanceDecision,
  request:
    ComplianceSoftwareGovernanceRequest,
  signal?: AbortSignal,
) {
  requireGuid(
    versionId,
    'Software version identifier',
  )

  validateSoftwareDecision(
    request,
    decision,
  )

  return postMutation(
    readScope,
    softwarePermission(
      'versions',
      decision,
    ),
    organizationId =>
      softwarePath(
        organizationId,
        'versions',
        versionId,
        decision,
      ),
    request,
    signal,
  )
}

export function complianceInventoryGovernanceErrorMessage(
  error: unknown,
) {
  if (
    object(
      error,
    ) &&
    object(
      error.response,
    )
  ) {
    const status =
      error.response.status

    if (
      status ===
      409
    ) {
      return 'The record changed or its data authority is no longer current. Refresh the record before retrying.'
    }

    const data =
      error.response.data

    if (
      object(
        data,
      )
    ) {
      const serverMessage =
        optionalString(
          data.error,
        ) ??
        optionalString(
          data.title,
        )

      if (serverMessage) {
        return serverMessage
      }
    }
  }

  if (
    error instanceof
      Error &&
    error.message.trim()
  ) {
    return error.message
  }

  return 'The Compliance Operations governance action could not be completed.'
}
