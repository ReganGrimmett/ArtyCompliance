export type ComplianceInventorySemanticTone =
  | 'default'
  | 'success'
  | 'warning'
  | 'error'
  | 'info'

export type ComplianceInventoryStatusPresentation =
  Readonly<{
    label: string
    tone:
      ComplianceInventorySemanticTone
  }>

const exactLabels:
  Readonly<
    Record<
      string,
      string
    >
  > = {
    groupbased:
      'Group Based',

    pendingreview:
      'Pending Review',

    reviewrequired:
      'Review Required',

    noncompliant:
      'Non Compliant',

    inprogress:
      'In Progress',

    roleassignable:
      'Role Assignable',

    notconfigured:
      'Not Configured',

    notavailable:
      'Not Available',

    pim:
      'PIM',

    cui:
      'CUI',

    spa:
      'SPA',

    crma:
      'CRMA',

    sa:
      'SA',

    ot:
      'OT',

    gfe:
      'GFE',

    oos:
      'OOS',
  }

const successStatuses =
  new Set([
    'active',
    'approved',
    'authorized',
    'compliant',
    'enabled',
    'completed',
    'confirmed',
    'healthy',
    'current',
    'bound',
  ])

const warningStatuses =
  new Set([
    'pending',
    'pendingreview',
    'reviewrequired',
    'eligible',
    'inactive',
    'stale',
    'expiring',
    'exception',
    'unbound',
    'candidate',
  ])

const errorStatuses =
  new Set([
    'disabled',
    'declined',
    'rejected',
    'unapproved',
    'unauthorized',
    'noncompliant',
    'failed',
    'error',
    'blocked',
    'deleted',
    'denied',
  ])

const infoStatuses =
  new Set([
    'direct',
    'groupbased',
    'detected',
    'matched',
    'inprogress',
    'syncing',
  ])

const classificationLabels:
  Readonly<
    Record<
      string,
      string
    >
  > = {
    cui:
      'CUI',

    spa:
      'SPA',

    crma:
      'CRMA',

    sa:
      'SA',

    ot:
      'OT',

    gfe:
      'GFE',

    oos:
      'OOS',

    unclassified:
      'Unclassified',
  }

function normalizedToken(
  value: unknown,
) {
  return typeof value ===
    'string'
    ? value
        .trim()
        .replace(
          /[^a-z0-9]+/gi,
          '',
        )
        .toLowerCase()
    : ''
}

export function complianceInventoryHumanLabel(
  value: unknown,
) {
  if (
    value ===
      null ||
    value ===
      undefined ||
    value ===
      ''
  ) {
    return 'Not available'
  }

  if (
    typeof value ===
    'boolean'
  ) {
    return value
      ? 'Yes'
      : 'No'
  }

  if (
    typeof value ===
    'number'
  ) {
    return value.toLocaleString()
  }

  if (
    typeof value !==
    'string'
  ) {
    return 'Not available'
  }

  const trimmed =
    value.trim()

  if (!trimmed) {
    return 'Not available'
  }

  const token =
    normalizedToken(
      trimmed,
    )

  const exact =
    exactLabels[
      token
    ]

  if (exact) {
    return exact
  }

  if (
    /^[A-Z0-9]+$/.test(
      trimmed,
    )
  ) {
    return trimmed
  }

  return trimmed
    .replace(
      /([a-z0-9])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[-_]+/g,
      ' ',
    )
    .replace(
      /\s+/g,
      ' ',
    )
    .replace(
      /\b\w/g,
      character =>
        character.toUpperCase(),
    )
}

export function complianceInventoryStatusPresentation(
  value: unknown,
):
  ComplianceInventoryStatusPresentation {
  const token =
    normalizedToken(
      value,
    )

  const label =
    complianceInventoryHumanLabel(
      value,
    )

  if (
    successStatuses.has(
      token,
    )
  ) {
    return {
      label,
      tone:
        'success',
    }
  }

  if (
    warningStatuses.has(
      token,
    )
  ) {
    return {
      label,
      tone:
        'warning',
    }
  }

  if (
    errorStatuses.has(
      token,
    )
  ) {
    return {
      label,
      tone:
        'error',
    }
  }

  if (
    infoStatuses.has(
      token,
    )
  ) {
    return {
      label,
      tone:
        'info',
    }
  }

  return {
    label,
    tone:
      'default',
  }
}

export function complianceInventoryClassificationLabel(
  value: unknown,
) {
  const token =
    normalizedToken(
      value,
    )

  return (
    classificationLabels[
      token
    ] ??
    complianceInventoryHumanLabel(
      value,
    )
  )
}