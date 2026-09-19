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
} from '../../features/compliance/security/complianceOperationsPermissions'

export type ComplianceOperationsOperatingSystemSummary = {
  operatingSystem: string
  deviceCount: number
}

export type ComplianceOperationsOverviewAssets = {
  totalUsers: number | null
  distinctPrivilegedUsers: number | null
  totalDevices: number | null
  operatingSystems:
    readonly ComplianceOperationsOperatingSystemSummary[]
    | null
  totalSoftwareProducts: number | null
  confirmedServiceAccounts: number | null
  candidateServiceAccounts: number | null
}

export type ComplianceOperationsChangeReviewCategory = {
  categoryKey: string
  pendingCount: number
}

export type ComplianceOperationsChangeReviewAlert = {
  pendingCount: number
  oldestPendingAtUtc: string | null
  categories:
    readonly ComplianceOperationsChangeReviewCategory[]
  canApprove: boolean
  canDecline: boolean
  canBulkApprove: boolean
}

export type ComplianceOperationsFindingsSummary = {
  activeCount: number
  closedCount: number
  automatedActiveCount: number
  assignedActiveCount: number
}

export type ComplianceOperationsPoamSummary = {
  activePlanCount: number
  activeItemCount: number
  overdueItemCount: number
  closedItemCount: number
  nextTargetCompletionAtUtc: string | null
}

export type ComplianceOperationsVulnerabilitySummary = {
  isAvailable: boolean
  state: string
  message: string
}

export type ComplianceOperationsOverviewCapabilities = {
  canViewFindings: boolean
  canViewPoam: boolean
  canViewVulnerability: boolean
  canApproveChanges: boolean
  canDeclineChanges: boolean
  canBulkApproveChanges: boolean
}

export type ComplianceOperationsOverviewResponse = {
  evaluatedAtUtc: string
  currentAsOfUtc: string | null
  assets: ComplianceOperationsOverviewAssets
  inventory: Record<string, unknown>
  changeReviewAlert:
    ComplianceOperationsChangeReviewAlert
    | null
  findings:
    ComplianceOperationsFindingsSummary
    | null
  poam:
    ComplianceOperationsPoamSummary
    | null
  vulnerability:
    ComplianceOperationsVulnerabilitySummary
    | null
  capabilities:
    ComplianceOperationsOverviewCapabilities
}

type JsonObject =
  Record<string, unknown>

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
    Number.isInteger(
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

function dateOrNull(
  value: unknown,
): value is string | null {
  return (
    value ===
      null ||
    (
      typeof value ===
        'string' &&
      Number.isFinite(
        Date.parse(
          value,
        ),
      )
    )
  )
}

function dateValue(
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

function operatingSystems(
  value: unknown,
): value is ComplianceOperationsOperatingSystemSummary[] {
  return (
    Array.isArray(
      value,
    ) &&
    value.every(
      item =>
        object(
          item,
        ) &&
        typeof item.operatingSystem ===
          'string' &&
        item.operatingSystem.length >
          0 &&
        count(
          item.deviceCount,
        ),
    )
  )
}

function assets(
  value: unknown,
): value is ComplianceOperationsOverviewAssets {
  return (
    object(
      value,
    ) &&
    nullableCount(
      value.totalUsers,
    ) &&
    nullableCount(
      value.distinctPrivilegedUsers,
    ) &&
    nullableCount(
      value.totalDevices,
    ) &&
    (
      value.operatingSystems ===
        null ||
      operatingSystems(
        value.operatingSystems,
      )
    ) &&
    nullableCount(
      value.totalSoftwareProducts,
    ) &&
    nullableCount(
      value.confirmedServiceAccounts,
    ) &&
    nullableCount(
      value.candidateServiceAccounts,
    )
  )
}

function changeReviewCategory(
  value: unknown,
): value is ComplianceOperationsChangeReviewCategory {
  return (
    object(
      value,
    ) &&
    typeof value.categoryKey ===
      'string' &&
    value.categoryKey.length >
      0 &&
    count(
      value.pendingCount,
    )
  )
}

function changeReviewAlert(
  value: unknown,
): value is ComplianceOperationsChangeReviewAlert {
  return (
    object(
      value,
    ) &&
    count(
      value.pendingCount,
    ) &&
    dateOrNull(
      value.oldestPendingAtUtc,
    ) &&
    Array.isArray(
      value.categories,
    ) &&
    value.categories.every(
      changeReviewCategory,
    ) &&
    typeof value.canApprove ===
      'boolean' &&
    typeof value.canDecline ===
      'boolean' &&
    typeof value.canBulkApprove ===
      'boolean'
  )
}

function findings(
  value: unknown,
): value is ComplianceOperationsFindingsSummary {
  return (
    object(
      value,
    ) &&
    count(
      value.activeCount,
    ) &&
    count(
      value.closedCount,
    ) &&
    count(
      value.automatedActiveCount,
    ) &&
    count(
      value.assignedActiveCount,
    )
  )
}

function poam(
  value: unknown,
): value is ComplianceOperationsPoamSummary {
  return (
    object(
      value,
    ) &&
    count(
      value.activePlanCount,
    ) &&
    count(
      value.activeItemCount,
    ) &&
    count(
      value.overdueItemCount,
    ) &&
    count(
      value.closedItemCount,
    ) &&
    dateOrNull(
      value.nextTargetCompletionAtUtc,
    )
  )
}

function vulnerability(
  value: unknown,
): value is ComplianceOperationsVulnerabilitySummary {
  return (
    object(
      value,
    ) &&
    typeof value.isAvailable ===
      'boolean' &&
    typeof value.state ===
      'string' &&
    value.state.length >
      0 &&
    typeof value.message ===
      'string' &&
    value.message.length >
      0
  )
}

function capabilities(
  value: unknown,
): value is ComplianceOperationsOverviewCapabilities {
  return (
    object(
      value,
    ) &&
    typeof value.canViewFindings ===
      'boolean' &&
    typeof value.canViewPoam ===
      'boolean' &&
    typeof value.canViewVulnerability ===
      'boolean' &&
    typeof value.canApproveChanges ===
      'boolean' &&
    typeof value.canDeclineChanges ===
      'boolean' &&
    typeof value.canBulkApproveChanges ===
      'boolean'
  )
}

export function parseComplianceOperationsOverview(
  value: unknown,
): ComplianceOperationsOverviewResponse {
  if (
    !object(
      value,
    ) ||
    !dateValue(
      value.evaluatedAtUtc,
    ) ||
    !dateOrNull(
      value.currentAsOfUtc,
    ) ||
    !assets(
      value.assets,
    ) ||
    !object(
      value.inventory,
    ) ||
    (
      value.changeReviewAlert !==
        null &&
      !changeReviewAlert(
        value.changeReviewAlert,
      )
    ) ||
    (
      value.findings !==
        null &&
      !findings(
        value.findings,
      )
    ) ||
    (
      value.poam !==
        null &&
      !poam(
        value.poam,
      )
    ) ||
    (
      value.vulnerability !==
        null &&
      !vulnerability(
        value.vulnerability,
      )
    ) ||
    !capabilities(
      value.capabilities,
    )
  ) {
    throw new Error(
      'Compliance Operations overview response is invalid.',
    )
  }

  return value as
    ComplianceOperationsOverviewResponse
}

export async function getComplianceOperationsOverview(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  signal?: AbortSignal,
): Promise<ComplianceOperationsOverviewResponse> {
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

  const access =
    await getComplianceOperationsAccess(
      readScope,
      signal,
    )

  if (
    !canComplianceOperation(
      access,
      issued,
      P.inventoryViewOverview,
    )
  ) {
    throw new Error(
      'Compliance Operations overview permission is required.',
    )
  }

  const response =
    await apiClient.get<unknown>(
      `/api/compliance-operations/targets/${encodeURIComponent(
        issued.target.kind,
      )}/${encodeURIComponent(
        issued.target.id,
      )}/overview`,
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
      'Compliance Operations workspace changed while the overview was loading.',
    )
  }

  return parseComplianceOperationsOverview(
    response.data,
  )
}