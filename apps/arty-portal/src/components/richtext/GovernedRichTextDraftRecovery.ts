export type GovernedRichTextDraftRecoveryIdentity = {
  organizationId: string
  resourceType: string
  resourceId: string
  assessmentId?: string | null
}

export type GovernedRichTextDraftRecoveryResult<T> = {
  kind:
    | 'recoverable'
    | 'conflict'
  draft: T
  baseFingerprint: string
  draftFingerprint: string
  updatedAtUtc: string
}

export type GovernedRichTextDraftRecoveryWriteResult =
  | 'stored'
  | 'cleared'
  | 'unavailable'
  | 'invalid'
  | 'forbidden'
  | 'too-large'

type GovernedRichTextDraftRecoveryEnvelope<T> = {
  version: 1
  organizationId: string
  resourceType: string
  resourceId: string
  assessmentId: string | null
  baseFingerprint: string
  draftFingerprint: string
  draft: T
  updatedAtUtc: string
}

const recoveryPrefix =
  'arty.richText.recovery.v1'

const recoveryMaximumAgeMilliseconds =
  12 *
  60 *
  60 *
  1000

const recoveryMaximumCharacters =
  4_000_000

const forbiddenPersistedKeys =
  new Set([
    'leasetoken',
    'editleasetoken',
    'concurrencytoken',
    'expectedconcurrencytoken',
    'expectedoperationalconcurrencytoken',
    'accesstoken',
    'refreshtoken',
    'authorization',
    'cookie',
    'downloaduri',
    'uploaduri',
  ])

function normalizeIdentityPart(
  value: string,
) {
  return value
    .trim()
}

function validIdentity(
  identity:
    GovernedRichTextDraftRecoveryIdentity,
) {
  return Boolean(
    normalizeIdentityPart(
      identity.organizationId,
    ) &&
    normalizeIdentityPart(
      identity.resourceType,
    ) &&
    normalizeIdentityPart(
      identity.resourceId,
    ) &&
    (
      identity.assessmentId ==
        null ||
      normalizeIdentityPart(
        identity.assessmentId,
      )
    ),
  )
}

function resolveSessionStorage() {
  if (
    typeof window ===
      'undefined'
  ) {
    return null
  }

  try {
    return window.sessionStorage
  } catch {
    return null
  }
}

function containsForbiddenPersistenceMaterial(
  value: unknown,
  visited:
    WeakSet<object> =
      new WeakSet<object>(),
): boolean {
  if (
    value ===
      null ||
    typeof value !==
      'object'
  ) {
    return false
  }

  if (
    visited.has(
      value,
    )
  ) {
    return false
  }

  visited.add(
    value,
  )

  if (
    Array.isArray(
      value,
    )
  ) {
    return value.some(
      item =>
        containsForbiddenPersistenceMaterial(
          item,
          visited,
        ),
    )
  }

  for (
    const [
      key,
      child,
    ]
    of Object.entries(
      value,
    )
  ) {
    const normalizedKey =
      key
        .replace(
          /[^a-z0-9]/gi,
          '',
        )
        .toLowerCase()

    if (
      forbiddenPersistedKeys
        .has(
          normalizedKey,
        )
    ) {
      return true
    }

    if (
      containsForbiddenPersistenceMaterial(
        child,
        visited,
      )
    ) {
      return true
    }
  }

  return false
}

export function governedRichTextDraftRecoveryKey(
  identity:
    GovernedRichTextDraftRecoveryIdentity,
) {
  return [
    recoveryPrefix,
    encodeURIComponent(
      normalizeIdentityPart(
        identity.organizationId,
      ),
    ),
    encodeURIComponent(
      normalizeIdentityPart(
        identity.resourceType,
      ),
    ),
    encodeURIComponent(
      normalizeIdentityPart(
        identity.resourceId,
      ),
    ),
    encodeURIComponent(
      identity.assessmentId
        ?.trim() ??
        '-',
    ),
  ].join(
    ':',
  )
}

export function clearGovernedRichTextDraftRecovery(
  identity:
    GovernedRichTextDraftRecoveryIdentity,
  storage:
    Storage | null =
      resolveSessionStorage(),
) {
  if (
    !storage ||
    !validIdentity(
      identity,
    )
  ) {
    return
  }

  try {
    storage.removeItem(
      governedRichTextDraftRecoveryKey(
        identity,
      ),
    )
  } catch {
    // Recovery storage is best effort.
  }
}

export function writeGovernedRichTextDraftRecovery<T>(
  identity:
    GovernedRichTextDraftRecoveryIdentity,
  baseFingerprint: string,
  draftFingerprint: string,
  draft: T,
  storage:
    Storage | null =
      resolveSessionStorage(),
): GovernedRichTextDraftRecoveryWriteResult {
  if (!storage) {
    return 'unavailable'
  }

  if (
    !validIdentity(
      identity,
    )
  ) {
    return 'invalid'
  }

  if (
    baseFingerprint ===
      draftFingerprint
  ) {
    clearGovernedRichTextDraftRecovery(
      identity,
      storage,
    )

    return 'cleared'
  }

  if (
    containsForbiddenPersistenceMaterial(
      draft,
    )
  ) {
    return 'forbidden'
  }

  const envelope:
    GovernedRichTextDraftRecoveryEnvelope<T> = {
      version:
        1,

      organizationId:
        normalizeIdentityPart(
          identity.organizationId,
        ),

      resourceType:
        normalizeIdentityPart(
          identity.resourceType,
        ),

      resourceId:
        normalizeIdentityPart(
          identity.resourceId,
        ),

      assessmentId:
        identity.assessmentId
          ?.trim() ??
        null,

      baseFingerprint,

      draftFingerprint,

      draft,

      updatedAtUtc:
        new Date()
          .toISOString(),
    }

  let serialized:
    string

  try {
    serialized =
      JSON.stringify(
        envelope,
      )
  } catch {
    return 'invalid'
  }

  if (
    serialized.length >
      recoveryMaximumCharacters
  ) {
    return 'too-large'
  }

  try {
    storage.setItem(
      governedRichTextDraftRecoveryKey(
        identity,
      ),
      serialized,
    )

    return 'stored'
  } catch {
    return 'unavailable'
  }
}

export function readGovernedRichTextDraftRecovery<T>(
  identity:
    GovernedRichTextDraftRecoveryIdentity,
  currentPersistedFingerprint: string,
  storage:
    Storage | null =
      resolveSessionStorage(),
):
  GovernedRichTextDraftRecoveryResult<T> |
  null {
  if (
    !storage ||
    !validIdentity(
      identity,
    )
  ) {
    return null
  }

  const key =
    governedRichTextDraftRecoveryKey(
      identity,
    )

  let raw:
    string | null

  try {
    raw =
      storage.getItem(
        key,
      )
  } catch {
    return null
  }

  if (!raw) {
    return null
  }

  let envelope:
    GovernedRichTextDraftRecoveryEnvelope<T>

  try {
    envelope =
      JSON.parse(
        raw,
      ) as
        GovernedRichTextDraftRecoveryEnvelope<T>
  } catch {
    storage.removeItem(
      key,
    )

    return null
  }

  const identityMatches =
    envelope.version ===
      1 &&
    envelope.organizationId ===
      normalizeIdentityPart(
        identity.organizationId,
      ) &&
    envelope.resourceType ===
      normalizeIdentityPart(
        identity.resourceType,
      ) &&
    envelope.resourceId ===
      normalizeIdentityPart(
        identity.resourceId,
      ) &&
    envelope.assessmentId ===
      (
        identity.assessmentId
          ?.trim() ??
        null
      )

  if (
    !identityMatches ||
    typeof envelope.baseFingerprint !==
      'string' ||
    typeof envelope.draftFingerprint !==
      'string' ||
    typeof envelope.updatedAtUtc !==
      'string' ||
    containsForbiddenPersistenceMaterial(
      envelope.draft,
    )
  ) {
    storage.removeItem(
      key,
    )

    return null
  }

  const updatedAt =
    Date.parse(
      envelope.updatedAtUtc,
    )

  if (
    Number.isNaN(
      updatedAt,
    ) ||
    Date.now() -
      updatedAt >
      recoveryMaximumAgeMilliseconds
  ) {
    storage.removeItem(
      key,
    )

    return null
  }

  if (
    envelope.draftFingerprint ===
      currentPersistedFingerprint
  ) {
    storage.removeItem(
      key,
    )

    return null
  }

  return {
    kind:
      envelope.baseFingerprint ===
        currentPersistedFingerprint
        ? 'recoverable'
        : 'conflict',

    draft:
      envelope.draft,

    baseFingerprint:
      envelope.baseFingerprint,

    draftFingerprint:
      envelope.draftFingerprint,

    updatedAtUtc:
      envelope.updatedAtUtc,
  }
}
