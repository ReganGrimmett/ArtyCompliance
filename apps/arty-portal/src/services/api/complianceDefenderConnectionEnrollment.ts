import {
  isAxiosError,
} from 'axios'

import {
  apiClient,
} from './client'

export const complianceDefenderEnrollmentStatuses = [
  'Pending',
  'Submitted',
  'Validated',
  'Activated',
  'Expired',
  'Revoked',
  'Failed',
] as const

export type ComplianceDefenderEnrollmentStatus =
  (typeof complianceDefenderEnrollmentStatuses)[number]

export type ComplianceDefenderEnrollmentState =
  Readonly<{
    enrollmentId: string
    targetOrganizationId: string
    artyInstanceId: string
    connectorType: string
    status: ComplianceDefenderEnrollmentStatus
    isCurrent: boolean
    identityProviderId: string
    enterpriseApplicationId: string
    directoryTenantId: string
    clientId: string
    servicePrincipalId: string
    sourceConnectionId: string
    sourceConnectionVersionId: string
    cloudEnvironment: string
    requiredPermissions: readonly string[]
    packageFingerprint: string
    issuedAtUtc: string
    expiresAtUtc: string
    submittedAtUtc: string | null
    consumedAtUtc: string | null
    revokedAtUtc: string | null
    failedCompletionAttempts: number
    defenderConnectionId: string | null
    defenderConnectionVersionId: string | null
    concurrencyToken: string
  }>

export type ComplianceDefenderMicrosoftSourceOption =
  Readonly<{
    microsoftSourceId: string
    applicationName: string
    cloudEnvironment: string
    versionNumber: number
  }>

export type ComplianceDefenderPackageDownload =
  Readonly<{
    blob: Blob
    fileName: string
    enrollmentId: string
    expiresAtUtc: string
    sha256: string
  }>

type UnknownRecord =
  Record<string, unknown>

const guidPattern =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i

const sha256Pattern =
  /^[0-9a-f]{64}$/i

function record(
  value: unknown,
): UnknownRecord {
  if (
    value === null ||
    typeof value !==
      'object' ||
    Array.isArray(
      value,
    )
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned an invalid response.',
    )
  }

  return value as UnknownRecord
}

function text(
  value: unknown,
  label: string,
) {
  if (
    typeof value !==
      'string' ||
    !value.trim()
  ) {
    throw new Error(
      `Microsoft Defender onboarding returned an invalid ${label}.`,
    )
  }

  return value.trim()
}

function id(
  value: unknown,
  label: string,
) {
  const result =
    text(
      value,
      label,
    )

  if (
    !guidPattern.test(
      result,
    )
  ) {
    throw new Error(
      `Microsoft Defender onboarding returned an invalid ${label}.`,
    )
  }

  return result
}

function optionalId(
  value: unknown,
  label: string,
) {
  return value ===
      null
    ? null
    : id(
        value,
        label,
      )
}

function date(
  value: unknown,
  label: string,
) {
  const result =
    text(
      value,
      label,
    )

  if (
    Number.isNaN(
      Date.parse(
        result,
      ),
    )
  ) {
    throw new Error(
      `Microsoft Defender onboarding returned an invalid ${label}.`,
    )
  }

  return result
}

function optionalDate(
  value: unknown,
  label: string,
) {
  return value ===
      null
    ? null
    : date(
        value,
        label,
      )
}

function integer(
  value: unknown,
  label: string,
) {
  if (
    typeof value !==
      'number' ||
    !Number.isSafeInteger(
      value,
    )
  ) {
    throw new Error(
      `Microsoft Defender onboarding returned an invalid ${label}.`,
    )
  }

  return value
}

function booleanValue(
  value: unknown,
  label: string,
) {
  if (
    typeof value !==
      'boolean'
  ) {
    throw new Error(
      `Microsoft Defender onboarding returned an invalid ${label}.`,
    )
  }

  return value
}

function enrollmentStatus(
  value: unknown,
) {
  const result =
    text(
      value,
      'status',
    )

  if (
    !complianceDefenderEnrollmentStatuses
      .some(
        status =>
          status ===
            result,
      )
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned an unsupported lifecycle status.',
    )
  }

  return result as
    ComplianceDefenderEnrollmentStatus
}

function permissions(
  value: unknown,
) {
  if (
    !Array.isArray(
      value,
    )
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned invalid permission state.',
    )
  }

  const result =
    value.map(
      item =>
        text(
          item,
          'required permission',
        ),
    )

  if (
    result.length !==
      1 ||
    result[0] !==
      'Machine.Read.All'
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned unexpected required permissions.',
    )
  }

  return result
}

function parseEnrollment(
  value: unknown,
  expectedOrganizationId: string,
): ComplianceDefenderEnrollmentState {
  const item =
    record(
      value,
    )

  const targetOrganizationId =
    id(
      item.targetOrganizationId,
      'Target Organization identifier',
    )

  if (
    targetOrganizationId.toLowerCase() !==
      expectedOrganizationId.toLowerCase()
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned state for a different Organization.',
    )
  }

  const status =
    enrollmentStatus(
      item.status,
    )

  const defenderConnectionId =
    optionalId(
      item.defenderConnectionId,
      'Defender connection identifier',
    )

  const defenderConnectionVersionId =
    optionalId(
      item.defenderConnectionVersionId,
      'Defender connection-version identifier',
    )

  if (
    status ===
      'Activated' &&
    (
      !defenderConnectionId ||
      !defenderConnectionVersionId
    )
  ) {
    throw new Error(
      'Activated Microsoft Defender onboarding state is missing its canonical connection identity.',
    )
  }

  const failedCompletionAttempts =
    integer(
      item.failedCompletionAttempts,
      'failed-completion count',
    )

  if (
    failedCompletionAttempts <
      0
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned an invalid failed-completion count.',
    )
  }

  return {
    enrollmentId:
      id(
        item.enrollmentId,
        'enrollment identifier',
      ),

    targetOrganizationId,

    artyInstanceId:
      id(
        item.artyInstanceId,
        'Arty instance identifier',
      ),

    connectorType:
      text(
        item.connectorType,
        'connector type',
      ),

    status,

    isCurrent:
      booleanValue(
        item.isCurrent,
        'current-enrollment state',
      ),

    identityProviderId:
      id(
        item.identityProviderId,
        'identity-provider identifier',
      ),

    enterpriseApplicationId:
      id(
        item.enterpriseApplicationId,
        'Enterprise Application identifier',
      ),

    directoryTenantId:
      id(
        item.directoryTenantId,
        'Microsoft tenant identifier',
      ),

    clientId:
      id(
        item.clientId,
        'application client identifier',
      ),

    servicePrincipalId:
      id(
        item.servicePrincipalId,
        'service-principal identifier',
      ),

    sourceConnectionId:
      id(
        item.sourceConnectionId,
        'source connection identifier',
      ),

    sourceConnectionVersionId:
      id(
        item.sourceConnectionVersionId,
        'source connection-version identifier',
      ),

    cloudEnvironment:
      text(
        item.cloudEnvironment,
        'cloud environment',
      ),

    requiredPermissions:
      permissions(
        item.requiredPermissions,
      ),

    packageFingerprint:
      text(
        item.packageFingerprint,
        'package fingerprint',
      ),

    issuedAtUtc:
      date(
        item.issuedAtUtc,
        'issued timestamp',
      ),

    expiresAtUtc:
      date(
        item.expiresAtUtc,
        'expiration timestamp',
      ),

    submittedAtUtc:
      optionalDate(
        item.submittedAtUtc,
        'submission timestamp',
      ),

    consumedAtUtc:
      optionalDate(
        item.consumedAtUtc,
        'consumed timestamp',
      ),

    revokedAtUtc:
      optionalDate(
        item.revokedAtUtc,
        'revoked timestamp',
      ),

    failedCompletionAttempts,

    defenderConnectionId,

    defenderConnectionVersionId,

    concurrencyToken:
      id(
        item.concurrencyToken,
        'concurrency token',
      ),
  }
}

function parseMicrosoftSource(
  value: unknown,
): ComplianceDefenderMicrosoftSourceOption {
  const item =
    record(
      value,
    )

  const versionNumber =
    integer(
      item.versionNumber,
      'Microsoft source version',
    )

  if (
    versionNumber <
      1
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned an invalid Microsoft source version.',
    )
  }

  return {
    microsoftSourceId:
      id(
        item.microsoftSourceId,
        'Microsoft source identifier',
      ),

    applicationName:
      text(
        item.applicationName,
        'Enterprise Application name',
      ),

    cloudEnvironment:
      text(
        item.cloudEnvironment,
        'cloud environment',
      ),

    versionNumber,
  }
}

function base(
  organizationId: string,
) {
  if (
    !guidPattern.test(
      organizationId,
    )
  ) {
    throw new Error(
      'Microsoft Defender onboarding requires a valid Organization identifier.',
    )
  }

  return (
    `/api/organizations/${organizationId}` +
    '/compliance-operations/connections/defender/enrollments'
  )
}

function header(
  headers: unknown,
  name: string,
) {
  if (
    headers ===
      null ||
    typeof headers !==
      'object'
  ) {
    return null
  }

  const source =
    headers as
      Record<string, unknown>

  const value =
    source[
      name.toLowerCase()
    ] ??
    source[name]

  return typeof value ===
      'string'
    ? value
    : null
}

function downloadFileName(
  contentDisposition: string | null,
) {
  if (
    !contentDisposition
  ) {
    return 'Arty-Defender-Onboarding.zip'
  }

  const encoded =
    /filename\*=UTF-8''([^;]+)/i
      .exec(
        contentDisposition,
      )?.[1]

  if (encoded) {
    try {
      const decoded =
        decodeURIComponent(
          encoded,
        )

      if (decoded.trim()) {
        return decoded.trim()
      }
    } catch {
      // Fall through to the ordinary filename form.
    }
  }

  const ordinary =
    /filename="?([^";]+)"?/i
      .exec(
        contentDisposition,
      )?.[1]

  return ordinary?.trim() ||
    'Arty-Defender-Onboarding.zip'
}

async function packageError(
  caught: unknown,
) {
  if (
    isAxiosError(
      caught,
    ) &&
    caught.response?.data
      instanceof Blob
  ) {
    try {
      const raw =
        await caught.response.data
          .text()

      const parsed =
        JSON.parse(
          raw,
        ) as UnknownRecord

      const message =
        typeof parsed.detail ===
          'string'
          ? parsed.detail
          : (
              typeof parsed.title ===
                'string'
                ? parsed.title
                : null
            )

      if (message) {
        return new Error(
          message,
        )
      }
    } catch {
      // Preserve the ordinary transport error below.
    }
  }

  return caught instanceof
      Error
    ? caught
    : new Error(
        'Microsoft Defender onboarding package generation failed.',
      )
}

export function
  complianceDefenderEnrollmentErrorMessage(
    caught: unknown,
  ) {
  if (
    caught instanceof
      Error &&
    caught.message.trim()
  ) {
    return caught.message
  }

  if (
    isAxiosError(
      caught,
    )
  ) {
    const data =
      caught.response?.data

    if (
      data !==
        null &&
      typeof data ===
        'object' &&
      !Array.isArray(
        data,
      )
    ) {
      const problem =
        data as
          Record<string, unknown>

      for (
        const value of [
          problem.detail,
          problem.title,
        ]
      ) {
        if (
          typeof value ===
            'string' &&
          value.trim()
        ) {
          return value.trim()
        }
      }
    }
  }

  return 'Microsoft Defender onboarding could not be completed.'
}

export async function
  listComplianceDefenderMicrosoftSources(
    organizationId: string,
    signal?: AbortSignal,
  ) {
  const response =
    await apiClient.get<
      unknown
    >(
      `${base(
        organizationId,
      )}/microsoft-sources`,
      {
        signal,
      },
    )

  if (
    !Array.isArray(
      response.data,
    )
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned an invalid Enterprise Application source catalog.',
    )
  }

  const result =
    response.data.map(
      parseMicrosoftSource,
    )

  if (
    new Set(
      result.map(
        item =>
          item.microsoftSourceId,
      ),
    ).size !==
      result.length
  ) {
    throw new Error(
      'Microsoft Defender onboarding returned duplicate Enterprise Application sources.',
    )
  }

  return result
}

export async function
  getCurrentComplianceDefenderEnrollment(
    organizationId: string,
    signal?: AbortSignal,
  ) {
  const response =
    await apiClient.get<
      unknown
    >(
      `${base(
        organizationId,
      )}/current`,
      {
        signal,
      },
    )

  if (
    response.status ===
      204
  ) {
    return null
  }

  return parseEnrollment(
    response.data,
    organizationId,
  )
}

export async function
  downloadComplianceDefenderOnboardingPackage(
    organizationId: string,
    microsoftSourceId:
      string | null,
    signal?: AbortSignal,
  ): Promise<
    ComplianceDefenderPackageDownload
  > {
  if (
    microsoftSourceId !==
      null &&
    !guidPattern.test(
      microsoftSourceId,
    )
  ) {
    throw new Error(
      'Select a valid Microsoft Enterprise Application source.',
    )
  }

  try {
    const response =
      await apiClient.post<
        Blob
      >(
        `${base(
          organizationId,
        )}/package`,
        {
          microsoftSourceId,
        },
        {
          signal,
          responseType:
            'blob',
        },
      )

    const contentType =
      header(
        response.headers,
        'content-type',
      )
        ?.split(
          ';',
        )[0]
        .trim()
        .toLowerCase()

    if (
      contentType !==
        'application/zip' ||
      !(response.data
        instanceof Blob)
    ) {
      throw new Error(
        'Microsoft Defender onboarding did not return the expected ZIP package.',
      )
    }

    const enrollmentId =
      id(
        header(
          response.headers,
          'x-arty-enrollment-id',
        ),
        'package enrollment identifier',
      )

    const expiresAtUtc =
      date(
        header(
          response.headers,
          'x-arty-enrollment-expires-at',
        ),
        'package expiration timestamp',
      )

    const sha256 =
      text(
        header(
          response.headers,
          'x-arty-package-sha256',
        ),
        'package SHA-256',
      )

    if (
      !sha256Pattern.test(
        sha256,
      )
    ) {
      throw new Error(
        'Microsoft Defender onboarding returned an invalid package SHA-256.',
      )
    }

    return {
      blob:
        response.data,

      fileName:
        downloadFileName(
          header(
            response.headers,
            'content-disposition',
          ),
        ),

      enrollmentId,

      expiresAtUtc,

      sha256,
    }
  } catch (caught) {
    throw await packageError(
      caught,
    )
  }
}

export async function
  activateComplianceDefenderEnrollment(
    organizationId: string,
    enrollmentId: string,
    expectedConcurrencyToken: string,
    signal?: AbortSignal,
  ) {
  const response =
    await apiClient.post<
      unknown
    >(
      `${base(
        organizationId,
      )}/${id(
        enrollmentId,
        'enrollment identifier',
      )}/activate`,
      {
        expectedConcurrencyToken:
          id(
            expectedConcurrencyToken,
            'concurrency token',
          ),
      },
      {
        signal,
      },
    )

  return parseEnrollment(
    response.data,
    organizationId,
  )
}

export async function
  revokeComplianceDefenderEnrollment(
    organizationId: string,
    enrollmentId: string,
    expectedConcurrencyToken: string,
    signal?: AbortSignal,
  ) {
  const response =
    await apiClient.post<
      unknown
    >(
      `${base(
        organizationId,
      )}/${id(
        enrollmentId,
        'enrollment identifier',
      )}/revoke`,
      {
        expectedConcurrencyToken:
          id(
            expectedConcurrencyToken,
            'concurrency token',
          ),
      },
      {
        signal,
      },
    )

  return parseEnrollment(
    response.data,
    organizationId,
  )
}