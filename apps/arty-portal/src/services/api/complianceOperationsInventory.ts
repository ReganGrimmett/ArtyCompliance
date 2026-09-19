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
  buildComplianceInventoryApiQuery,
  complianceInventoryAreaDefinition,
  type ComplianceInventoryQueryState,
} from '../../features/compliance/models/complianceOperationsInventoryWorkspaceModel'

type JsonObject =
  Record<string, unknown>

export type ComplianceOperationsInventoryOperatingSystemSummary = {
  operatingSystem: string
  deviceCount: number
}

export type ComplianceOperationsInventoryUsersSummary = {
  totalUsers: number
  guestUsers: number
  pendingChangeReviews: number | null
}

export type ComplianceOperationsInventoryPrivilegedSummary = {
  distinctPrivilegedUsers: number
  activeAssignments: number
  eligibleAssignments: number
  groupBasedAssignments: number
  pendingChangeReviews: number | null
}

export type ComplianceOperationsInventoryDevicesSummary = {
  totalDevices: number
  operatingSystems:
    readonly ComplianceOperationsInventoryOperatingSystemSummary[]
  pendingChangeReviews: number | null
}

export type ComplianceOperationsInventorySoftwareSummary = {
  totalProducts: number
  reviewRequiredProducts: number
  unauthorizedProducts: number
  pendingChangeReviews: number | null
}

export type ComplianceOperationsInventoryServiceAccountsSummary = {
  confirmedServiceAccounts: number
  candidateServiceAccounts: number
  excludedUsers: number
  pendingChangeReviews: number | null
}

export type ComplianceOperationsInventoryOverviewResponse = {
  evaluatedAtUtc: string
  currentAsOfUtc: string | null
  users:
    ComplianceOperationsInventoryUsersSummary
    | null
  privilegedUsers:
    ComplianceOperationsInventoryPrivilegedSummary
    | null
  devices:
    ComplianceOperationsInventoryDevicesSummary
    | null
  software:
    ComplianceOperationsInventorySoftwareSummary
    | null
  serviceAccounts:
    ComplianceOperationsInventoryServiceAccountsSummary
    | null
  changeReviews:
    JsonObject
    | null
  scheduledReviews:
    JsonObject
    | null
  sourceHealth:
    readonly JsonObject[]
    | null
}

export type ComplianceOperationsInventoryListResponse = {
  summary: JsonObject
  items: readonly JsonObject[]
  page: number
  pageSize: number
  totalCount: number
  sort: string
  direction: string
}

export type ComplianceOperationsInventoryResult =
  | {
      kind: 'overview'
      data: ComplianceOperationsInventoryOverviewResponse
    }
  | {
      kind: 'list'
      data: ComplianceOperationsInventoryListResponse
    }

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

function count(
  value: unknown,
): value is number {
  return (
    typeof value ===
      'number' &&
    Number.isSafeInteger(
      value,
    ) &&
    value >=
      0
  )
}

function nullableCount(
  value: unknown,
): value is number | null {
  return (
    value ===
      null ||
    count(
      value,
    )
  )
}

function utcDate(
  value: unknown,
): value is string {
  return (
    typeof value ===
      'string' &&
    Number.isFinite(
      Date.parse(
        value,
      ),
    )
  )
}

function nullableUtcDate(
  value: unknown,
): value is string | null {
  return (
    value ===
      null ||
    utcDate(
      value,
    )
  )
}

function usersSummary(
  value: unknown,
): value is ComplianceOperationsInventoryUsersSummary {
  return (
    object(
      value,
    ) &&
    count(
      value.totalUsers,
    ) &&
    count(
      value.guestUsers,
    ) &&
    nullableCount(
      value.pendingChangeReviews,
    )
  )
}

function privilegedSummary(
  value: unknown,
): value is ComplianceOperationsInventoryPrivilegedSummary {
  return (
    object(
      value,
    ) &&
    count(
      value.distinctPrivilegedUsers,
    ) &&
    count(
      value.activeAssignments,
    ) &&
    count(
      value.eligibleAssignments,
    ) &&
    count(
      value.groupBasedAssignments,
    ) &&
    nullableCount(
      value.pendingChangeReviews,
    )
  )
}

function deviceSummary(
  value: unknown,
): value is ComplianceOperationsInventoryDevicesSummary {
  return (
    object(
      value,
    ) &&
    count(
      value.totalDevices,
    ) &&
    Array.isArray(
      value.operatingSystems,
    ) &&
    value.operatingSystems.every(
      item =>
        object(
          item,
        ) &&
        typeof item.operatingSystem ===
          'string' &&
        count(
          item.deviceCount,
        ),
    ) &&
    nullableCount(
      value.pendingChangeReviews,
    )
  )
}

function softwareSummary(
  value: unknown,
): value is ComplianceOperationsInventorySoftwareSummary {
  return (
    object(
      value,
    ) &&
    count(
      value.totalProducts,
    ) &&
    count(
      value.reviewRequiredProducts,
    ) &&
    count(
      value.unauthorizedProducts,
    ) &&
    nullableCount(
      value.pendingChangeReviews,
    )
  )
}

function serviceAccountSummary(
  value: unknown,
): value is ComplianceOperationsInventoryServiceAccountsSummary {
  return (
    object(
      value,
    ) &&
    count(
      value.confirmedServiceAccounts,
    ) &&
    count(
      value.candidateServiceAccounts,
    ) &&
    count(
      value.excludedUsers,
    ) &&
    nullableCount(
      value.pendingChangeReviews,
    )
  )
}

export function parseComplianceOperationsInventoryOverview(
  value: unknown,
): ComplianceOperationsInventoryOverviewResponse {
  if (
    !object(
      value,
    ) ||
    !utcDate(
      value.evaluatedAtUtc,
    ) ||
    !nullableUtcDate(
      value.currentAsOfUtc,
    ) ||
    (
      value.users !==
        null &&
      !usersSummary(
        value.users,
      )
    ) ||
    (
      value.privilegedUsers !==
        null &&
      !privilegedSummary(
        value.privilegedUsers,
      )
    ) ||
    (
      value.devices !==
        null &&
      !deviceSummary(
        value.devices,
      )
    ) ||
    (
      value.software !==
        null &&
      !softwareSummary(
        value.software,
      )
    ) ||
    (
      value.serviceAccounts !==
        null &&
      !serviceAccountSummary(
        value.serviceAccounts,
      )
    ) ||
    (
      value.changeReviews !==
        null &&
      !object(
        value.changeReviews,
      )
    ) ||
    (
      value.scheduledReviews !==
        null &&
      !object(
        value.scheduledReviews,
      )
    ) ||
    (
      value.sourceHealth !==
        null &&
      (
        !Array.isArray(
          value.sourceHealth,
        ) ||
        !value.sourceHealth.every(
          object,
        )
      )
    )
  ) {
    throw new Error(
      'Compliance Operations inventory overview response is invalid.',
    )
  }

  return {
    evaluatedAtUtc:
      value.evaluatedAtUtc,
    currentAsOfUtc:
      value.currentAsOfUtc,
    users:
      value.users as
        ComplianceOperationsInventoryUsersSummary
        | null,
    privilegedUsers:
      value.privilegedUsers as
        ComplianceOperationsInventoryPrivilegedSummary
        | null,
    devices:
      value.devices as
        ComplianceOperationsInventoryDevicesSummary
        | null,
    software:
      value.software as
        ComplianceOperationsInventorySoftwareSummary
        | null,
    serviceAccounts:
      value.serviceAccounts as
        ComplianceOperationsInventoryServiceAccountsSummary
        | null,
    changeReviews:
      value.changeReviews as
        JsonObject
        | null,
    scheduledReviews:
      value.scheduledReviews as
        JsonObject
        | null,
    sourceHealth:
      value.sourceHealth as
        readonly JsonObject[]
        | null,
  }
}

export function parseComplianceOperationsInventoryList(
  value: unknown,
): ComplianceOperationsInventoryListResponse {
  if (
    !object(
      value,
    ) ||
    !object(
      value.summary,
    ) ||
    !Array.isArray(
      value.items,
    ) ||
    !value.items.every(
      object,
    ) ||
    !count(
      value.page,
    ) ||
    value.page <
      1 ||
    !count(
      value.pageSize,
    ) ||
    value.pageSize <
      1 ||
    !count(
      value.totalCount,
    ) ||
    typeof value.sort !==
      'string' ||
    typeof value.direction !==
      'string'
  ) {
    throw new Error(
      'Compliance Operations inventory list response is invalid.',
    )
  }

  return {
    summary:
      value.summary,
    items:
      value.items,
    page:
      value.page,
    pageSize:
      value.pageSize,
    totalCount:
      value.totalCount,
    sort:
      value.sort,
    direction:
      value.direction,
  }
}

export async function getComplianceOperationsInventory(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  state:
    ComplianceInventoryQueryState,
  signal?: AbortSignal,
): Promise<ComplianceOperationsInventoryResult> {
  const issued =
    readScope()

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
      'An authorized Compliance Operations target is required.',
    )
  }

  const definition =
    complianceInventoryAreaDefinition(
      state.area,
    )

  const access =
    await getComplianceOperationsAccess(
      readScope,
      signal,
    )

  if (
    !canComplianceOperation(
      access,
      issued,
      definition.permission,
    )
  ) {
    throw new Error(
      `${definition.label} inventory permission is required.`,
    )
  }

  const query =
    buildComplianceInventoryApiQuery(
      state,
    )

  const queryText =
    query.toString()

  const path =
    `/api/compliance-operations/targets/${encodeURIComponent(
      issued.target.kind,
    )}/${encodeURIComponent(
      issued.target.id,
    )}/inventory/${definition.endpoint}${
      queryText
        ? `?${queryText}`
        : ''
    }`

  const response =
    await apiClient.get<unknown>(
      path,
      {
        signal,
      },
    )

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
      'Compliance Operations workspace changed while Asset Inventory was loading.',
    )
  }

  if (
    state.area ===
    'overview'
  ) {
    return {
      kind:
        'overview',
      data:
        parseComplianceOperationsInventoryOverview(
          response.data,
        ),
    }
  }

  return {
    kind:
      'list',
    data:
      parseComplianceOperationsInventoryList(
        response.data,
      ),
  }
}
