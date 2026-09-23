export type ComplianceCapabilityLimitationPresentation = {
  title: string
  detail: string
}

export type ComplianceSourceFailurePresentation = {
  message: string
  code: string | null
}

const CAPABILITY_PRESENTATIONS: Readonly<
  Record<string, ComplianceCapabilityLimitationPresentation>
> = {
  'compliance.entra.pim.license_required': {
    title: 'Privileged Identity Management is unavailable',
    detail:
      'Base Microsoft Entra directory-role assignments continue to synchronize. PIM eligibility data is unavailable because the tenant does not have the required Microsoft capability.',
  },
  'compliance.entra.pim.permissions_not_configured': {
    title: 'Privileged Identity Management permissions are not configured',
    detail:
      'Base Microsoft Entra directory-role assignments continue to synchronize. Configure the optional PIM read permissions to collect eligibility data.',
  },
  'compliance.entra.licenses.metadata_permission_not_configured': {
    title: 'Readable Microsoft license names are unavailable',
    detail:
      'License assignments remain tracked by source identifier. Configure the license metadata permission to resolve Microsoft product names.',
  },
}

function asRecord(
  value: unknown,
): Record<string, unknown> | null {
  if (
    typeof value !== 'object' ||
    value === null ||
    Array.isArray(value)
  ) {
    return null
  }

  return value as Record<string, unknown>
}

function nonEmptyString(
  value: unknown,
): string | null {
  if (typeof value !== 'string') {
    return null
  }

  const normalized = value.trim()

  return normalized.length > 0
    ? normalized
    : null
}

export function complianceCapabilityLimitationPresentation(
  code: string,
): ComplianceCapabilityLimitationPresentation {
  return (
    CAPABILITY_PRESENTATIONS[code] ?? {
      title: 'Optional source capability is unavailable',
      detail:
        'Core synchronization can continue when the source remains healthy. Review Technical Details if an administrator needs the provider capability code.',
    }
  )
}

export function complianceSourceFailurePresentation(
  caught: unknown,
  dispatched: boolean,
): ComplianceSourceFailurePresentation {
  const root = asRecord(caught)
  const response = asRecord(root?.response)
  const data = asRecord(response?.data)

  const code =
    nonEmptyString(data?.code) ??
    nonEmptyString(data?.title)

  const serverMessage =
    nonEmptyString(data?.error) ??
    nonEmptyString(data?.detail)

  if (
    code ===
    'compliance.microsoft.connection.not_executable'
  ) {
    return {
      code,
      message:
        'The configured Microsoft connection version is no longer the current executable version. Update the Compliance Operations Data Sources binding to the current published connection version, then retry Sync.',
    }
  }

  if (serverMessage) {
    return {
      code,
      message: serverMessage,
    }
  }

  return {
    code,
    message: dispatched
      ? 'The synchronization outcome could not be confirmed. Refresh source health before retrying the retained request. No automatic retry was issued.'
      : 'The synchronization request could not be safely retained. No external request was started.',
  }
}
