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
        'filled',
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
      'approved' ||
    normalized ===
      'active' ||
    normalized ===
      'published' ||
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
        normalized ===
          'approved'
          ? 'The current governed Artifact publication is approved.'
          : 'The Artifact is in an active or published lifecycle state.',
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
        normalized ===
          'draft'
          ? 'The Artifact contains a governed working draft that has not been published for approval.'
          : 'The Artifact lifecycle requires additional progression.',
    }
  }

  if (
    normalized ===
      'pending approval' ||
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
        normalized ===
          'pending approval'
          ? 'The published Artifact version is locked and awaiting governance approval.'
          : 'The Artifact is currently under governance review.',
    }
  }

  if (
    normalized ===
      'changes requested'
  ) {
    return {
      key:
        normalized,
      label,
      color:
        'warning',
      variant:
        'filled',
      isArchived:
        false,
      isDeleted:
        false,
      description:
        'Changes were requested for the published Artifact version. Editing returns the working Artifact to Draft.',
    }
  }

  if (
    normalized ===
      'declined' ||
    normalized ===
      'rejected'
  ) {
    return {
      key:
        normalized,
      label,
      color:
        'error',
      variant:
        'outlined',
      isArchived:
        false,
      isDeleted:
        false,
      description:
        'The published Artifact version was declined and requires a new governed publication before approval.',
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
      'Governed Artifact lifecycle status.',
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
