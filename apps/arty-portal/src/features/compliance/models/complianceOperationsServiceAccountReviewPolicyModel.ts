export const serviceAccountReviewCadenceOptions = [
  { key: 'Weekly', label: 'Weekly', recurrenceRule: 'FREQ=WEEKLY;INTERVAL=1' },
  { key: 'Biweekly', label: 'Every two weeks', recurrenceRule: 'FREQ=WEEKLY;INTERVAL=2' },
  { key: 'Monthly', label: 'Monthly', recurrenceRule: 'FREQ=MONTHLY;INTERVAL=1' },
  { key: 'Quarterly', label: 'Quarterly', recurrenceRule: 'FREQ=MONTHLY;INTERVAL=3' },
  { key: 'SemiAnnual', label: 'Every six months', recurrenceRule: 'FREQ=MONTHLY;INTERVAL=6' },
  { key: 'Annual', label: 'Annually', recurrenceRule: 'FREQ=YEARLY;INTERVAL=1' },
] as const

export type ServiceAccountReviewCadenceKey =
  (typeof serviceAccountReviewCadenceOptions)[number]['key']

type Configuration = Readonly<Record<string, unknown>>

export type ServiceAccountReviewPolicyState = Readonly<{
  status: 'unconfigured' | 'ready' | 'incomplete' | 'invalid'
  allowedReviewCadenceKeys: readonly ServiceAccountReviewCadenceKey[]
  defaultReviewCadenceKey: ServiceAccountReviewCadenceKey | null
  message: string | null
}>

export function isServiceAccountReviewCadenceKey(
  value: unknown,
): value is ServiceAccountReviewCadenceKey {
  return typeof value === 'string' &&
    serviceAccountReviewCadenceOptions.some(option => option.key === value)
}

export function serviceAccountReviewCadenceLabel(value: unknown): string {
  return serviceAccountReviewCadenceOptions.find(option => option.key === value)
    ?.label ?? 'Not configured'
}

function isConfiguration(value: unknown): value is Configuration {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
}

function invalid(message: string): ServiceAccountReviewPolicyState {
  return {
    status: 'invalid',
    allowedReviewCadenceKeys: [],
    defaultReviewCadenceKey: null,
    message,
  }
}

export function readServiceAccountReviewPolicy(
  value: unknown,
): ServiceAccountReviewPolicyState {
  if (!isConfiguration(value)) {
    return invalid('Review policy configuration is unavailable.')
  }

  const allowed = value.allowedReviewCadenceKeys === undefined
    ? []
    : value.allowedReviewCadenceKeys

  if (
    !Array.isArray(allowed) ||
    allowed.length > serviceAccountReviewCadenceOptions.length ||
    !allowed.every(isServiceAccountReviewCadenceKey) ||
    new Set(allowed).size !== allowed.length
  ) {
    return invalid('The saved review policy contains invalid or duplicate cadence keys.')
  }

  const rawDefault = value.defaultReviewCadenceKey
  if (
    rawDefault !== undefined &&
    rawDefault !== null &&
    typeof rawDefault !== 'string'
  ) {
    return invalid('The saved default review cadence is invalid.')
  }

  const defaultKey = typeof rawDefault === 'string' && rawDefault.trim()
    ? rawDefault.trim()
    : null

  if (defaultKey !== null && !isServiceAccountReviewCadenceKey(defaultKey)) {
    return invalid('The saved default review cadence is unsupported.')
  }

  if (
    value.governanceExpirationCadenceKey !== undefined &&
    value.governanceExpirationCadenceKey !== null &&
    (!isServiceAccountReviewCadenceKey(value.governanceExpirationCadenceKey) || allowed.length === 0)
  ) {
    return invalid('The governance expiration period must be supported and requires a review policy.')
  }

  const canonicalAllowed = serviceAccountReviewCadenceOptions
    .map(option => option.key)
    .filter(key => allowed.includes(key))

  if (canonicalAllowed.length === 0 && defaultKey === null) {
    return {
      status: 'unconfigured',
      allowedReviewCadenceKeys: [],
      defaultReviewCadenceKey: null,
      message: 'No review cadence policy has been configured for this workspace.',
    }
  }

  if (defaultKey === null || !canonicalAllowed.includes(defaultKey)) {
    return {
      status: 'incomplete',
      allowedReviewCadenceKeys: canonicalAllowed,
      defaultReviewCadenceKey: defaultKey,
      message: 'Select a default review cadence from the allowed cadences.',
    }
  }

  return {
    status: 'ready',
    allowedReviewCadenceKeys: canonicalAllowed,
    defaultReviewCadenceKey: defaultKey,
    message: null,
  }
}

export function withServiceAccountAllowedReviewCadences(
  configuration: Configuration,
  keys: readonly ServiceAccountReviewCadenceKey[],
): Record<string, unknown> {
  const current = readServiceAccountReviewPolicy(configuration)
  if (current.status === 'invalid') {
    throw new Error('Reset the invalid review policy before changing its cadences.')
  }

  if (
    keys.length > serviceAccountReviewCadenceOptions.length ||
    !keys.every(isServiceAccountReviewCadenceKey) ||
    new Set(keys).size !== keys.length
  ) {
    throw new Error('Allowed review cadences must contain unique supported keys.')
  }

  const allowed = serviceAccountReviewCadenceOptions
    .map(option => option.key)
    .filter(key => keys.includes(key))

  return {
    ...configuration,
    allowedReviewCadenceKeys: allowed,
    ...(allowed.length === 0 && 'governanceExpirationCadenceKey' in configuration
      ? { governanceExpirationCadenceKey: null }
      : {}),
    defaultReviewCadenceKey:
      current.defaultReviewCadenceKey !== null &&
      allowed.includes(current.defaultReviewCadenceKey)
        ? current.defaultReviewCadenceKey
        : null,
  }
}

export function withServiceAccountDefaultReviewCadence(
  configuration: Configuration,
  key: unknown,
): Record<string, unknown> {
  const current = readServiceAccountReviewPolicy(configuration)
  if (
    current.status === 'invalid' ||
    !isServiceAccountReviewCadenceKey(key) ||
    !current.allowedReviewCadenceKeys.includes(key)
  ) {
    throw new Error('The default review cadence must be an allowed cadence.')
  }

  return {
    ...configuration,
    allowedReviewCadenceKeys: [...current.allowedReviewCadenceKeys],
    defaultReviewCadenceKey: key,
  }
}

export function resetServiceAccountReviewPolicy(
  configuration: Configuration,
): Record<string, unknown> {
  return {
    ...configuration,
    allowedReviewCadenceKeys: [],
    defaultReviewCadenceKey: null,
    ...('governanceExpirationCadenceKey' in configuration
      ? { governanceExpirationCadenceKey: null }
      : {}),
  }
}

export function withServiceAccountGovernanceExpiration(
  configuration: Configuration,
  key: unknown,
): Record<string, unknown> {
  const policy = readServiceAccountReviewPolicy(configuration)
  if (policy.status !== 'ready' ||
      (key !== null && !isServiceAccountReviewCadenceKey(key))) {
    throw new Error('Configure a review policy and select a supported governance expiration period.')
  }
  return { ...configuration, governanceExpirationCadenceKey: key }
}

export function serviceAccountReviewPolicySaveError(
  configuration: unknown,
): string | null {
  const state = readServiceAccountReviewPolicy(configuration)
  return state.status === 'invalid' || state.status === 'incomplete'
    ? state.message
    : null
}

export function serviceAccountReviewPolicySummary(
  configuration: unknown,
): { label: string; value: string }[] {
  const state = readServiceAccountReviewPolicy(configuration)
  return [
    {
      label: 'Allowed review cadences',
      value: state.status === 'invalid'
        ? 'Invalid policy'
        : state.allowedReviewCadenceKeys.length === 0
          ? 'Not configured'
          : state.allowedReviewCadenceKeys.map(serviceAccountReviewCadenceLabel).join(', '),
    },
    {
      label: 'Default review cadence',
      value: state.status === 'invalid'
        ? 'Invalid policy'
        : state.status === 'incomplete'
          ? 'Selection required'
          : serviceAccountReviewCadenceLabel(state.defaultReviewCadenceKey),
    },
    ...(isConfiguration(configuration) && 'governanceExpirationCadenceKey' in configuration
      ? [{
          label: 'Governance expiration',
          value: state.status === 'invalid' ? 'Invalid policy'
            : configuration.governanceExpirationCadenceKey === null ? 'No separate expiration'
              : serviceAccountReviewCadenceLabel(configuration.governanceExpirationCadenceKey),
        }]
      : []),
  ]
}
