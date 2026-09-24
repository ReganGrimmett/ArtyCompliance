import {
  validComplianceInventoryRecordId,
} from './complianceOperationsInventoryDetailModel'

import type {
  ComplianceOperationsInventoryDetailResponse,
} from '../../../services/api/complianceOperationsInventoryDetail'

type JsonObject =
  Record<string, unknown>

export type ComplianceInventoryOwnerCandidate =
  Readonly<{
    id: string
    displayName: string
    userPrincipalName: string | null
    email: string | null
  }>

export type ComplianceServiceAccountGovernanceSnapshot =
  Readonly<{
    concurrencyToken: string | null
    purpose: string
    businessOwner:
      ComplianceInventoryOwnerCandidate
      | null
    technicalOwner:
      ComplianceInventoryOwnerCandidate
      | null
    associatedApplicationService: string
    interactiveSignInAllowed:
      boolean
      | null
    expectedPrivilegeLevel: string
    expectedSystems: readonly string[]
    expirationOrReviewDate: string
    reviewAnchorDate: string
    governanceExpirationDate: string
    reviewCadence: string
    nextReviewDate: string
    notes: string
    exceptionJustification: string
    detectionStatus: string
    subtype: string
    confirmationReady: boolean
    confirmationMissingFields:
      readonly string[]
    confirmationBlockedReason:
      string
      | null
  }>

export type ComplianceSoftwareVersionGovernanceTarget =
  Readonly<{
    versionId: string
    displayVersion: string
    governanceStatus: string
    concurrencyToken: string
  }>

/*
 * STEP240OBR32FC3B_CLASSIFICATION_MODEL
 *
 * These values mirror the stable persisted Compliance Operations
 * classification contract. They are not provider-observed values.
 */
export type ComplianceClassificationGovernanceArea =
  'users'
  | 'devices'

export type ComplianceClassificationGovernanceSnapshot =
  Readonly<{
    area:
      ComplianceClassificationGovernanceArea
    classificationKey: string
    concurrencyToken: string
    options:
      readonly string[]
  }>

export const complianceUserClassificationKeys =
  Object.freeze([
    'CUI',
    'SPA',
    'CRMA',
    'OOS',
    'Unclassified',
  ] as const)

export const complianceDeviceClassificationKeys =
  Object.freeze([
    'CUI',
    'SPA',
    'CRMA',
    'SA',
    'OT',
    'GFE',
    'OOS',
    'Unclassified',
  ] as const)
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
      'string'
    ? value
    : ''
}

function optionalNullableString(
  value: unknown,
) {
  const normalized =
    optionalString(
      value,
    ).trim()

  return normalized.length >
      0
    ? normalized
    : null
}

function optionalBoolean(
  value: unknown,
) {
  return typeof value ===
      'boolean'
    ? value
    : null
}

function guid(
  value: unknown,
) {
  return validComplianceInventoryRecordId(
    value,
  )
    ? value
    : null
}

function dateInput(
  value: unknown,
) {
  if (
    typeof value !==
      'string' ||
    !Number.isFinite(
      Date.parse(
        value,
      ),
    )
  ) {
    return ''
  }

  return new Date(
    value,
  )
    .toISOString()
    .slice(
      0,
      10,
    )
}

function owner(
  value: unknown,
) {
  if (
    !object(
      value,
    ) ||
    value.visible !==
      true
  ) {
    return null
  }

  const id =
    guid(
      value.userId,
    )

  if (!id) {
    return null
  }

  return {
    id,
    displayName:
      optionalString(
        value.displayName,
      ).trim() ||
      optionalString(
        value.userPrincipalName,
      ).trim() ||
      id,
    userPrincipalName:
      optionalNullableString(
        value.userPrincipalName,
      ),
    email:
      optionalNullableString(
        value.email,
      ),
  } satisfies ComplianceInventoryOwnerCandidate
}

function strings(
  value: unknown,
) {
  return Array.isArray(
    value,
  )
    ? value
        .filter(
          (
            item,
          ): item is string =>
            typeof item ===
              'string',
        )
        .map(
          item =>
            item.trim(),
        )
        .filter(
          item =>
            item.length >
            0,
        )
    : []
}

// STEP240OBR33CR2A_CANONICAL_SUBTYPE_KEYS
export const complianceServiceAccountSubtypes =
  Object.freeze([
    'BreakGlass',
    'Automation',
    'Application',
    'Integration',
    'SharedTechnical',
    'Other',
  ] as const)

export type ComplianceServiceAccountSubtype =
  (typeof complianceServiceAccountSubtypes)[number]

const serviceAccountSubtypeLabels:
  Readonly<Record<ComplianceServiceAccountSubtype, string>> =
    Object.freeze({
      BreakGlass: 'Break-Glass Account',
      Automation: 'Automation Account',
      Application: 'Application Account',
      Integration: 'Integration Account',
      SharedTechnical: 'Shared Technical Account',
      Other: 'Other',
    })

export function isComplianceServiceAccountSubtype(
  value: unknown,
): value is ComplianceServiceAccountSubtype {
  return (
    typeof value === 'string' &&
    complianceServiceAccountSubtypes.some(key => key === value)
  )
}

export function complianceServiceAccountSubtypeLabel(
  value: string,
): string {
  return isComplianceServiceAccountSubtype(value)
    ? serviceAccountSubtypeLabels[value]
    : 'Unsupported subtype'
}

export function classificationGovernanceSnapshot(
  detail:
    ComplianceOperationsInventoryDetailResponse,
): ComplianceClassificationGovernanceSnapshot | null {
  if (
    detail.area !==
      'users' &&
    detail.area !==
      'devices'
  ) {
    return null
  }

  if (
    !object(
      detail.data.overview,
    )
  ) {
    return null
  }

  const classificationKey =
    optionalString(
      detail.data
        .overview
        .classificationKey,
    ).trim()

  const concurrencyToken =
    guid(
      detail.data
        .overview
        .concurrencyToken,
    )

  const options:
    readonly string[] =
      detail.area ===
        'users'
        ? complianceUserClassificationKeys
        : complianceDeviceClassificationKeys

  if (
    !classificationKey ||
    !concurrencyToken ||
    !options.some(
      value =>
        value ===
        classificationKey,
    )
  ) {
    return null
  }

  return {
    area:
      detail.area,
    classificationKey,
    concurrencyToken,
    options,
  }
}

export function classificationTransitionRequiresReason(
  currentClassificationKey:
    string,
  nextClassificationKey:
    string,
) {
  return (
    currentClassificationKey ===
      'OOS' ||
    nextClassificationKey ===
      'OOS'
  )
}

export function serviceAccountGovernanceSnapshot(
  detail:
    ComplianceOperationsInventoryDetailResponse,
): ComplianceServiceAccountGovernanceSnapshot | null {
  if (
    detail.area !==
      'service-accounts'
  ) {
    return null
  }

  const data =
    detail.data

  const businessOwner =
    owner(
      data.businessOwner,
    )

  const technicalOwner =
    owner(
      data.technicalOwner,
    )

  const purpose =
    optionalString(
      data.purpose,
    )

  const associatedApplicationService =
    optionalString(
      data.associatedApplicationService,
    )

  const reviewCadence =
    optionalString(
      data.reviewCadence,
    )

  // STEP240OBR33B_EXACT_CONFIRMATION_READINESS
  const confirmationMissingFields =
    [
      !purpose.trim()
        ? 'Purpose'
        : null,
      !businessOwner
        ? 'Business Owner'
        : null,
      !technicalOwner
        ? 'Technical Owner'
        : null,
      !associatedApplicationService.trim()
        ? 'Associated Application / Service'
        : null,
      !reviewCadence.trim()
        ? 'Review Cadence'
        : null,
    ]
      .filter(
        (
          value,
        ): value is string =>
          value !==
          null,
      )

  const confirmationReady =
    confirmationMissingFields.length ===
      0

  const confirmationBlockedReason =
    confirmationReady
      ? null
      : `Complete ${confirmationMissingFields.join(
          ', ',
        )} before confirming this Service Account.`
  return {
    concurrencyToken:
      guid(
        data.concurrencyToken,
      ),
    purpose,
    businessOwner,
    technicalOwner,
    associatedApplicationService,
    interactiveSignInAllowed:
      optionalBoolean(
        data.interactiveSignInAllowed,
      ),
    expectedPrivilegeLevel:
      optionalString(
        data.expectedPrivilegeLevel,
      ),
    expectedSystems:
      strings(
        data.expectedSystems,
      ),
    expirationOrReviewDate:
      dateInput(
        data.expirationOrReviewDateUtc,
      ),
    reviewAnchorDate: dateInput(data.reviewAnchorUtc),
    governanceExpirationDate: dateInput(data.governanceExpiresAtUtc),
    reviewCadence,
    nextReviewDate:
      dateInput(
        data.nextReviewAtUtc,
      ),
    notes:
      optionalString(
        data.notes,
      ),
    exceptionJustification:
      optionalString(
        data.exceptionJustification,
      ),
    detectionStatus:
      optionalString(
        data.detectionStatus,
      ),
    subtype:
      optionalString(
        data.subtype,
      ),
    confirmationReady,
    confirmationMissingFields,
    confirmationBlockedReason,
  }
}

export function softwareProductConcurrencyToken(
  detail:
    ComplianceOperationsInventoryDetailResponse,
) {
  if (
    detail.area !==
      'software' ||
    !object(
      detail.data.overview,
    )
  ) {
    return null
  }

  return guid(
    detail.data
      .overview
      .concurrencyToken,
  )
}

export function softwareProductGovernanceStatus(
  detail:
    ComplianceOperationsInventoryDetailResponse,
) {
  if (
    detail.area !==
      'software' ||
    !object(
      detail.data.overview,
    )
  ) {
    return ''
  }

  return optionalString(
    detail.data
      .overview
      .governanceStatus,
  )
}

export function softwareVersionGovernanceTargets(
  detail:
    ComplianceOperationsInventoryDetailResponse,
): readonly ComplianceSoftwareVersionGovernanceTarget[] {
  if (
    detail.area !==
      'software' ||
    !Array.isArray(
      detail.data.versions,
    )
  ) {
    return []
  }

  return detail.data.versions
    .filter(
      object,
    )
    .map(
      row => {
        const versionId =
          guid(
            row.versionId,
          )

        const concurrencyToken =
          guid(
            row.concurrencyToken,
          )

        if (
          !versionId ||
          !concurrencyToken
        ) {
          return null
        }

        return {
          versionId,
          displayVersion:
            optionalString(
              row.displayVersion,
            ).trim() ||
            versionId,
          governanceStatus:
            optionalString(
              row.governanceStatus,
            ),
          concurrencyToken,
        }
      },
    )
    .filter(
      (
        value,
      ): value is ComplianceSoftwareVersionGovernanceTarget =>
        value !==
        null,
    )
}

export function optionalUtcDateFromInput(
  value: string,
) {
  const normalized =
    value.trim()

  if (!normalized) {
    return null
  }

  const parsed =
    Date.parse(
      `${normalized}T00:00:00.000Z`,
    )

  if (
    !Number.isFinite(
      parsed,
    )
  ) {
    throw new Error(
      'A governance date is invalid.',
    )
  }

  return new Date(
    parsed,
  ).toISOString()
}

export function normalizedExpectedSystems(
  value: string,
) {
  return Array.from(
    new Set(
      value
        .split(
          ',',
        )
        .map(
          item =>
            item.trim(),
        )
        .filter(
          item =>
            item.length >
            0,
        ),
    ),
  )
}
