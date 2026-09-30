import {
  isAxiosError,
} from 'axios'

import {
  apiClient,
} from './client'

export const complianceAzureEnrollmentStatuses = [
  'Pending',
  'Submitted',
  'Validated',
  'Activated',
  'Expired',
  'Revoked',
  'Failed',
] as const

export type ComplianceAzureEnrollmentStatus =
  (typeof complianceAzureEnrollmentStatuses)[number]

export type ComplianceAzureEnrollmentState =
  Readonly<{
    enrollmentId: string
    targetOrganizationId: string
    artyInstanceId: string
    connectorType: string
    status: ComplianceAzureEnrollmentStatus
    isCurrent: boolean
    identityProviderId: string
    enterpriseApplicationId: string
    directoryTenantId: string
    clientId: string
    servicePrincipalId: string
    sourceConnectionId: string
    sourceConnectionVersionId: string
    cloudEnvironment: string
    requiredActions: readonly string[]
    packageFingerprint: string
    issuedAtUtc: string
    expiresAtUtc: string
    submittedAtUtc: string | null
    consumedAtUtc: string | null
    revokedAtUtc: string | null
    failedCompletionAttempts: number
    selectedSubscriptionIds: readonly string[]
    observedReaderRoleDefinitionId: string | null
    azureConnectionId: string | null
    azureConnectionVersionId: string | null
    concurrencyToken: string
  }>

export type ComplianceAzureMicrosoftSourceOption =
  Readonly<{
    microsoftSourceId: string
    applicationName: string
    cloudEnvironment: string
    versionNumber: number
  }>

export type ComplianceAzurePackageDownload =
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
      'Microsoft Azure onboarding returned an invalid response.',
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
      `Microsoft Azure onboarding returned an invalid ${label}.`,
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
      `Microsoft Azure onboarding returned an invalid ${label}.`,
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
      `Microsoft Azure onboarding returned an invalid ${label}.`,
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
      `Microsoft Azure onboarding returned an invalid ${label}.`,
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
      `Microsoft Azure onboarding returned an invalid ${label}.`,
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
    !complianceAzureEnrollmentStatuses
      .some(
        status =>
          status ===
            result,
      )
  ) {
    throw new Error(
      'Microsoft Azure onboarding returned an unsupported lifecycle status.',
    )
  }

  return result as
    ComplianceAzureEnrollmentStatus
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
      'Microsoft Azure onboarding returned invalid permission state.',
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

  /*
   * STEP240RE2R3R3R3_AZURE_REQUIRED_ACTIONS_AUTHORITY
   *
   * Azure onboarding has exactly two governed ARM read actions.
   * Response ordering is not authoritative. Missing, duplicate,
   * or additional actions fail closed.
   */
  const expected =
    [
      'Microsoft.Resources/subscriptions/resources/read',
      'Microsoft.Authorization/roleAssignments/read',
    ].sort()

  const actual =
    [
      ...result,
    ].sort()

  if (
    actual.length !==
      expected.length ||
    actual.some(
      (
        action,
        index,
      ) =>
        action !==
          expected[index],
    )
  ) {
    throw new Error(
      'Microsoft Azure onboarding returned unexpected required permissions.',
    )
  }

  return result
}
/*
 * STEP240RE2R3R3R3R3_AZURE_SUBSCRIPTION_ID_ARRAY_AUTHORITY
 *
 * Selected subscription identifiers are lifecycle observations, not
 * Azure permission/action identifiers. Pending enrollment legitimately
 * has an empty subscription set. Non-empty entries must remain valid,
 * unique GUID identifiers.
 */
function subscriptionIds(
  value: unknown,
) {
  if (
    !Array.isArray(
      value,
    )
  ) {
    throw new Error(
      'Microsoft Azure onboarding returned invalid selected-subscription state.',
    )
  }

  const result =
    value.map(
      item =>
        id(
          item,
          'selected subscription identifier',
        ),
    )

  const normalized =
    result.map(
      value =>
        value.toLowerCase(),
    )

  if (
    new Set(
      normalized,
    ).size !==
      normalized.length
  ) {
    throw new Error(
      'Microsoft Azure onboarding returned duplicate selected subscriptions.',
    )
  }

  return result
}
function parseEnrollment(
  value: unknown,
  expectedOrganizationId: string,
): ComplianceAzureEnrollmentState {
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
      'Microsoft Azure onboarding returned state for a different Organization.',
    )
  }

  const status =
    enrollmentStatus(
      item.status,
    )

  const azureConnectionId =
    optionalId(
      item.azureConnectionId,
      'Azure connection identifier',
    )

  const azureConnectionVersionId =
    optionalId(
      item.azureConnectionVersionId,
      'Azure connection-version identifier',
    )

  if (
    status ===
      'Activated' &&
    (
      !azureConnectionId ||
      !azureConnectionVersionId
    )
  ) {
    throw new Error(
      'Activated Microsoft Azure onboarding state is missing its canonical connection identity.',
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
      'Microsoft Azure onboarding returned an invalid failed-completion count.',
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

    requiredActions:
      permissions(
        item.requiredActions,
      ),

    selectedSubscriptionIds:
      subscriptionIds(
        item.selectedSubscriptionIds,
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

    observedReaderRoleDefinitionId:
      optionalId(
        item.observedReaderRoleDefinitionId,
        'Reader role-definition identifier',
      ),

    azureConnectionId,

    azureConnectionVersionId,

    concurrencyToken:
      id(
        item.concurrencyToken,
        'concurrency token',
      ),
  }
}

function parseMicrosoftSource(
  value: unknown,
): ComplianceAzureMicrosoftSourceOption {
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
      'Microsoft Azure onboarding returned an invalid Microsoft source version.',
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
      'Microsoft Azure onboarding requires a valid Organization identifier.',
    )
  }

  return (
    `/api/organizations/${organizationId}` +
    '/compliance-operations/connections/azure/enrollments'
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
    return 'Arty-Azure-Onboarding.zip'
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
    'Arty-Azure-Onboarding.zip'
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
        'Microsoft Azure onboarding package generation failed.',
      )
}

export function
  complianceAzureEnrollmentErrorMessage(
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

  return 'Microsoft Azure onboarding could not be completed.'
}

export async function
  listComplianceAzureMicrosoftSources(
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
      'Microsoft Azure onboarding returned an invalid Enterprise Application source catalog.',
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
      'Microsoft Azure onboarding returned duplicate Enterprise Application sources.',
    )
  }

  return result
}

export async function
  getCurrentComplianceAzureEnrollment(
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
  downloadComplianceAzureOnboardingPackage(
    organizationId: string,
    microsoftSourceId:
      string | null,
    signal?: AbortSignal,
  ): Promise<
    ComplianceAzurePackageDownload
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
        'Microsoft Azure onboarding did not return the expected ZIP package.',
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
        'Microsoft Azure onboarding returned an invalid package SHA-256.',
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
  activateComplianceAzureEnrollment(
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
  revokeComplianceAzureEnrollment(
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
