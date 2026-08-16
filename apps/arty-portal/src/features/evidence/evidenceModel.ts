export type EvidenceLifecycleAction =
  | 'review'
  | 'request-changes'
  | 'reject'
  | 'approve'
  | 'finalize'

export function assessmentEvidencePath(
  assessmentId: string,
) {
  return `/assessments/${assessmentId}/evidence`
}

export function lifecycleActions(
  state: string,
  requireQaApproval: boolean,
): readonly EvidenceLifecycleAction[] {
  switch (state) {
    case 'Pending':
      return requireQaApproval
        ? [
            'review',
          ]
        : [
            'review',
            'finalize',
          ]

    case 'InReview':
      return [
        'request-changes',
        'reject',
        'approve',
      ]

    case 'ChangesRequested':
    case 'Rejected':
      return [
        'review',
      ]

    case 'Approved':
      return [
        'finalize',
      ]

    case 'Finalized':
      return []

    default:
      return []
  }
}

export function formatEvidenceBytes(
  bytes: number,
) {
  if (
    !Number.isFinite(bytes) ||
    bytes < 0
  ) {
    return 'Unknown size'
  }

  if (bytes < 1024) {
    return `${bytes} B`
  }

  const kib =
    bytes / 1024

  if (kib < 1024) {
    return `${kib.toFixed(1)} KB`
  }

  const mib =
    kib / 1024

  if (mib < 1024) {
    return `${mib.toFixed(1)} MB`
  }

  return `${(mib / 1024).toFixed(
    2,
  )} GB`
}

export function shortSha256(
  hash: string,
) {
  const normalized =
    hash.trim()

  if (normalized.length <= 20) {
    return normalized
  }

  return `${normalized.slice(
    0,
    12,
  )}...${normalized.slice(-8)}`
}

export function canExecuteEvidencePurge(
  canManageRetention: boolean,
  purgeAllowed: boolean,
) {
  return (
    canManageRetention &&
    purgeAllowed
  )
}
