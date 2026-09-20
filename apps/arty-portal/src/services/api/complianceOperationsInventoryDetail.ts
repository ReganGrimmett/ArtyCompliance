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
  complianceInventoryDetailDefinition,
  validComplianceInventoryRecordId,
  type ComplianceInventoryDetailArea,
} from '../../features/compliance/models/complianceOperationsInventoryDetailModel'

export type ComplianceInventoryDetailJsonObject =
  Record<string, unknown>

export type ComplianceInventoryDetailSectionAvailability =
  'available'
  | 'restricted'
  | 'unavailable'

export type ComplianceInventoryDetailSectionState =
  Readonly<{
    key: string
    label: string
    availability:
      ComplianceInventoryDetailSectionAvailability
  }>

export type ComplianceInventoryDetailSummary =
  Readonly<{
    title: string
    subtitle: string | null
    status: string | null
    classification: string | null
    lastObservedAtUtc: string | null
  }>

export type ComplianceOperationsInventoryDetailResponse =
  Readonly<{
    area: ComplianceInventoryDetailArea
    recordId: string
    summary: ComplianceInventoryDetailSummary
    sections:
      readonly ComplianceInventoryDetailSectionState[]
    data:
      ComplianceInventoryDetailJsonObject
  }>

const guid =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

function object(
  value: unknown,
): value is ComplianceInventoryDetailJsonObject {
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

function requiredString(
  value: unknown,
  field: string,
) {
  if (
    !object(
      value,
    ) ||
    typeof value[
      field
    ] !==
      'string' ||
    (
      value[
        field
      ] as string
    ).trim().length ===
      0
  ) {
    throw new Error(
      `Compliance Operations detail response field '${field}' is invalid.`,
    )
  }

  return value[
    field
  ] as string
}

function optionalString(
  value: unknown,
  field: string,
) {
  if (
    !object(
      value,
    )
  ) {
    throw new Error(
      'Compliance Operations detail response object is invalid.',
    )
  }

  const candidate =
    value[
      field
    ]

  if (
    candidate ===
      null ||
    candidate ===
      undefined
  ) {
    return null
  }

  if (
    typeof candidate !==
      'string'
  ) {
    throw new Error(
      `Compliance Operations detail response field '${field}' is invalid.`,
    )
  }

  return candidate
}

function requiredBoolean(
  value: unknown,
  field: string,
) {
  if (
    !object(
      value,
    ) ||
    typeof value[
      field
    ] !==
      'boolean'
  ) {
    throw new Error(
      `Compliance Operations detail response field '${field}' is invalid.`,
    )
  }

  return value[
    field
  ] as boolean
}

function requiredDate(
  value: unknown,
  field: string,
) {
  const candidate =
    requiredString(
      value,
      field,
    )

  if (
    !Number.isFinite(
      Date.parse(
        candidate,
      ),
    )
  ) {
    throw new Error(
      `Compliance Operations detail response field '${field}' is not a valid date.`,
    )
  }

  return candidate
}

function requiredGuid(
  value: unknown,
  field: string,
) {
  const candidate =
    requiredString(
      value,
      field,
    )

  if (
    !guid.test(
      candidate,
    ) ||
    !validComplianceInventoryRecordId(
      candidate,
    )
  ) {
    throw new Error(
      `Compliance Operations detail response field '${field}' is not a valid identifier.`,
    )
  }

  return candidate
}

function sameRecord(
  actual: string,
  expected: string,
) {
  if (
    actual.toLowerCase() !==
    expected.toLowerCase()
  ) {
    throw new Error(
      'Compliance Operations detail response does not match the requested canonical record.',
    )
  }
}

function sectionStates(
  area: ComplianceInventoryDetailArea,
  value: ComplianceInventoryDetailJsonObject,
) {
  return complianceInventoryDetailDefinition(
    area,
  ).tabs.map(
    tab => {
      if (
        tab.responseKey ===
        null
      ) {
        return {
          key:
            tab.key,
          label:
            tab.label,
          availability:
            'available' as const,
        }
      }

      if (
        !Object.hasOwn(
          value,
          tab.responseKey,
        )
      ) {
        return {
          key:
            tab.key,
          label:
            tab.label,
          availability:
            'unavailable' as const,
        }
      }

      return {
        key:
          tab.key,
        label:
          tab.label,
        availability:
          value[
            tab.responseKey
          ] ===
            null
            ? 'restricted' as const
            : 'available' as const,
      }
    },
  )
}

function userSummary(
  value: ComplianceInventoryDetailJsonObject,
  recordId: string,
): ComplianceInventoryDetailSummary {
  const overview =
    value.overview

  const identity =
    value.identity

  sameRecord(
    requiredGuid(
      overview,
      'id',
    ),
    recordId,
  )

  return {
    title:
      requiredString(
        overview,
        'displayName',
      ),
    subtitle:
      optionalString(
        identity,
        'userPrincipalName',
      ) ??
      requiredString(
        overview,
        'userType',
      ),
    status:
      requiredString(
        overview,
        'status',
      ),
    classification:
      requiredString(
        overview,
        'classificationKey',
      ),
    lastObservedAtUtc:
      requiredDate(
        overview,
        'lastObservedAtUtc',
      ),
  }
}

function deviceSummary(
  value: ComplianceInventoryDetailJsonObject,
  recordId: string,
): ComplianceInventoryDetailSummary {
  const overview =
    value.overview

  const identity =
    value.identityAndHardware

  sameRecord(
    requiredGuid(
      overview,
      'id',
    ),
    recordId,
  )

  return {
    title:
      requiredString(
        overview,
        'displayName',
      ),
    subtitle:
      optionalString(
        identity,
        'hostName',
      ) ??
      optionalString(
        identity,
        'operatingSystem',
      ),
    status:
      optionalString(
        identity,
        'complianceState',
      ),
    classification:
      requiredString(
        overview,
        'classificationKey',
      ),
    lastObservedAtUtc:
      requiredDate(
        overview,
        'lastObservedAtUtc',
      ),
  }
}

function groupSummary(
  value: ComplianceInventoryDetailJsonObject,
  recordId: string,
): ComplianceInventoryDetailSummary {
  const overview =
    value.overview

  sameRecord(
    requiredGuid(
      overview,
      'id',
    ),
    recordId,
  )

  return {
    title:
      requiredString(
        overview,
        'displayName',
      ),
    subtitle:
      `${requiredString(
        overview,
        'groupType',
      )} · ${requiredString(
        overview,
        'membershipType',
      )}`,
    status:
      requiredBoolean(
        overview,
        'isSecurityEnabled',
      )
        ? 'Security enabled'
        : 'Security disabled',
    classification:
      null,
    lastObservedAtUtc:
      requiredDate(
        overview,
        'lastObservedAtUtc',
      ),
  }
}

function privilegedSummary(
  value: ComplianceInventoryDetailJsonObject,
  recordId: string,
): ComplianceInventoryDetailSummary {
  const overview =
    value.overview

  const user =
    value.user

  sameRecord(
    requiredGuid(
      overview,
      'assignmentId',
    ),
    recordId,
  )

  return {
    title:
      optionalString(
        user,
        'displayName',
      ) ??
      optionalString(
        user,
        'userPrincipalName',
      ) ??
      'Privileged assignment',
    subtitle:
      requiredString(
        overview,
        'roleDisplayName',
      ),
    status:
      requiredString(
        overview,
        'assignmentState',
      ),
    classification:
      null,
    lastObservedAtUtc:
      requiredDate(
        overview,
        'lastObservedAtUtc',
      ),
  }
}

function serviceAccountSummary(
  value: ComplianceInventoryDetailJsonObject,
  recordId: string,
): ComplianceInventoryDetailSummary {
  sameRecord(
    requiredGuid(
      value,
      'profileId',
    ),
    recordId,
  )

  requiredBoolean(
    value,
    'isActive',
  )

  if (
    !Array.isArray(
      value.candidateSignals,
    ) ||
    !value.candidateSignals.every(
      item =>
        typeof item ===
        'string',
    )
  ) {
    throw new Error(
      'Compliance Operations Service Account candidate signals are invalid.',
    )
  }

  return {
    title:
      requiredString(
        value,
        'displayName',
      ),
    subtitle:
      optionalString(
        value,
        'userPrincipalName',
      ) ??
      optionalString(
        value,
        'subtype',
      ),
    status:
      requiredString(
        value,
        'detectionStatus',
      ),
    classification:
      null,
    lastObservedAtUtc:
      requiredDate(
        value,
        'updatedAtUtc',
      ),
  }
}

function softwareSummary(
  value: ComplianceInventoryDetailJsonObject,
  recordId: string,
): ComplianceInventoryDetailSummary {
  const overview =
    value.overview

  sameRecord(
    requiredGuid(
      overview,
      'productId',
    ),
    recordId,
  )

  return {
    title:
      requiredString(
        overview,
        'displayName',
      ),
    subtitle:
      optionalString(
        overview,
        'publisher',
      ) ??
      requiredString(
        overview,
        'normalizedKey',
      ),
    status:
      requiredString(
        overview,
        'governanceStatus',
      ),
    classification:
      null,
    lastObservedAtUtc:
      requiredDate(
        overview,
        'lastObservedAtUtc',
      ),
  }
}

export function parseComplianceOperationsInventoryDetail(
  area: ComplianceInventoryDetailArea,
  recordId: string,
  value: unknown,
): ComplianceOperationsInventoryDetailResponse {
  if (
    !validComplianceInventoryRecordId(
      recordId,
    ) ||
    !object(
      value,
    )
  ) {
    throw new Error(
      'Compliance Operations inventory detail response is invalid.',
    )
  }

  const summary =
    area ===
      'users'
      ? userSummary(
          value,
          recordId,
        )
      : area ===
          'devices'
        ? deviceSummary(
            value,
            recordId,
          )
        : area ===
            'groups'
          ? groupSummary(
              value,
              recordId,
            )
          : area ===
              'privileged-access'
            ? privilegedSummary(
                value,
                recordId,
              )
            : area ===
                'service-accounts'
              ? serviceAccountSummary(
                  value,
                  recordId,
                )
              : softwareSummary(
                  value,
                  recordId,
                )

  return {
    area,
    recordId,
    summary,
    sections:
      sectionStates(
        area,
        value,
      ),
    data:
      value,
  }
}

export async function getComplianceOperationsInventoryDetail(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  area: ComplianceInventoryDetailArea,
  recordId: string,
  signal?: AbortSignal,
): Promise<ComplianceOperationsInventoryDetailResponse> {
  if (
    !validComplianceInventoryRecordId(
      recordId,
    )
  ) {
    throw new Error(
      'A valid Compliance Operations inventory record identifier is required.',
    )
  }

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
    complianceInventoryDetailDefinition(
      area,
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

  const path =
    `/api/compliance-operations/targets/${encodeURIComponent(
      issued.target.kind,
    )}/${encodeURIComponent(
      issued.target.id,
    )}/inventory/${definition.endpoint}/${encodeURIComponent(
      recordId,
    )}`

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
      'Compliance Operations workspace changed while inventory detail was loading.',
    )
  }

  return parseComplianceOperationsInventoryDetail(
    area,
    recordId,
    response.data,
  )
}
