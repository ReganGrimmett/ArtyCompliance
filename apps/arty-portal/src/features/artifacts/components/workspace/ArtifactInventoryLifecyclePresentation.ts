import type {
  ArtifactInventoryItem,
} from './ArtifactInventoryItemModel'

export type ArtifactInventoryLifecycleColor =
  | 'default'
  | 'success'
  | 'warning'
  | 'error'
  | 'info'

export type ArtifactInventoryLifecycleVariant =
  | 'filled'
  | 'outlined'

export type ArtifactInventoryLifecyclePresentation = {
  key: string
  label: string
  color: ArtifactInventoryLifecycleColor
  variant: ArtifactInventoryLifecycleVariant
  isArchived: boolean
  isDeleted: boolean
  description: string
}

function normalizedStatus(
  status: string,
) {
  return status
    .trim()
    .toLocaleLowerCase()
}

export function resolveArtifactLifecyclePresentation(
  status: string,
  isArchived = false,
  isDeleted = false,
): ArtifactInventoryLifecyclePresentation {
  if (isDeleted) {
    return {
      key:
        'deleted',
      label:
        'Deleted',
      color:
        'error',
      variant:
        'filled',
      isArchived,
      isDeleted:
        true,
      description:
        'This Artifact is deleted and must be restored before normal workspace access.',
    }
  }

  if (isArchived) {
    return {
      key:
        'archived',
      label:
        'Archived',
      color:
        'default',
      variant:
        'outlined',
      isArchived:
        true,
      isDeleted:
        false,
      description:
        'This Artifact is preserved outside the active Artifact scope.',
    }
  }

  const label =
    status.trim() ||
    'Not specified'

  const normalized =
    normalizedStatus(
      label,
    )

  if (
    normalized ===
      'active' ||
    normalized ===
      'approved' ||
    normalized ===
      'final' ||
    normalized ===
      'finalized'
  ) {
    return {
      key:
        normalized,
      label,
      color:
        'success',
      variant:
        'filled',
      isArchived:
        false,
      isDeleted:
        false,
      description:
        'Canonical active or finalized Artifact lifecycle status.',
    }
  }

  if (
    normalized ===
      'draft' ||
    normalized ===
      'pending'
  ) {
    return {
      key:
        normalized,
      label,
      color:
        'warning',
      variant:
        'outlined',
      isArchived:
        false,
      isDeleted:
        false,
      description:
        'Canonical Artifact lifecycle status requiring additional progression.',
    }
  }

  if (
    normalized ===
      'in review' ||
    normalized ===
      'review'
  ) {
    return {
      key:
        normalized,
      label,
      color:
        'info',
      variant:
        'outlined',
      isArchived:
        false,
      isDeleted:
        false,
      description:
        'Canonical Artifact lifecycle review status.',
    }
  }

  return {
    key:
      normalized ||
      'not-specified',
    label,
    color:
      'default',
    variant:
      'outlined',
    isArchived:
      false,
    isDeleted:
      false,
    description:
      'Canonical Artifact lifecycle status.',
  }
}

export function resolveArtifactInventoryLifecycle(
  item: ArtifactInventoryItem,
): ArtifactInventoryLifecyclePresentation {
  if (
    item.kind ===
    'organizationArtifact'
  ) {
    return resolveArtifactLifecyclePresentation(
      item.artifact.status,
      item.artifact.isArchived,
      item.artifact.isDeleted,
    )
  }

  return resolveArtifactLifecyclePresentation(
    item.definition.status,
  )
}
