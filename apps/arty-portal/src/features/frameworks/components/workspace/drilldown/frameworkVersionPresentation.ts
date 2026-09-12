import type {
  FrameworkDetail,
  FrameworkVersionSummary,
} from '../../../../../services/api/frameworks'

export type FrameworkVersionPresentationState =
  | 'Current'
  | 'Superseded'
  | 'Historical'
  | 'Draft'
  | 'Archived'
  | 'Unknown'

export type FrameworkVersionPresentation = {
  state: FrameworkVersionPresentationState
  label: string
  description: string
  persistenceStatus: string
}

function versionTimestamp(
  version: FrameworkVersionSummary,
) {
  const raw =
    version.publishedAtUtc ??
    version.createdAtUtc

  const timestamp =
    Date.parse(raw)

  return Number.isNaN(timestamp)
    ? 0
    : timestamp
}

function publishedPredecessors(
  framework: FrameworkDetail,
) {
  return framework.versions
    .filter(
      version =>
        version.id !==
          framework.currentPublishedVersionId &&
        version.status ===
          'Published',
    )
    .slice()
    .sort(
      (left, right) =>
        versionTimestamp(right) -
        versionTimestamp(left),
    )
}

export function frameworkVersionPresentation(
  framework: FrameworkDetail,
  version: FrameworkVersionSummary,
): FrameworkVersionPresentation {
  if (
    version.id ===
    framework.currentPublishedVersionId
  ) {
    return {
      state: 'Current',
      label: 'Current',
      description:
        'Current Framework Version used for new framework activity and new eligible Assessments.',
      persistenceStatus:
        version.status,
    }
  }

  if (
    version.status ===
    'Draft'
  ) {
    return {
      state: 'Draft',
      label: 'Draft',
      description:
        'Unpublished Framework Version. It is not available for normal Assessment use.',
      persistenceStatus:
        version.status,
    }
  }

  if (
    version.status ===
    'Archived'
  ) {
    return {
      state: 'Archived',
      label: 'Archived',
      description:
        'Archived Framework Version retained according to governed lifecycle and historical-reference rules.',
      persistenceStatus:
        version.status,
    }
  }

  if (
    version.status ===
    'Published'
  ) {
    const predecessors =
      publishedPredecessors(
        framework,
      )

    if (
      predecessors[0]?.id ===
      version.id
    ) {
      return {
        state: 'Superseded',
        label: 'Superseded',
        description:
          'Previously current published version. Retained for exact-version Assessments, auditability, and historical integrity.',
        persistenceStatus:
          version.status,
      }
    }

    return {
      state: 'Historical',
      label: 'Historical',
      description:
        'Older published Framework Version retained for immutable historical references and reproducibility.',
      persistenceStatus:
        version.status,
    }
  }

  return {
    state: 'Unknown',
    label:
      version.status ||
      'Unknown',
    description:
      'Framework Version lifecycle could not be classified into a canonical presentation state.',
    persistenceStatus:
      version.status,
  }
}

export function orderedFrameworkVersionPresentations(
  framework: FrameworkDetail,
) {
  return framework.versions
    .map(
      version => ({
        version,
        presentation:
          frameworkVersionPresentation(
            framework,
            version,
          ),
      }),
    )
    .sort(
      (left, right) => {
        if (
          left.presentation.state ===
            'Current' &&
          right.presentation.state !==
            'Current'
        ) {
          return -1
        }

        if (
          right.presentation.state ===
            'Current' &&
          left.presentation.state !==
            'Current'
        ) {
          return 1
        }

        return (
          versionTimestamp(
            right.version,
          ) -
          versionTimestamp(
            left.version,
          )
        )
      },
    )
}

export function frameworkVersionSelectorLabel(
  framework: FrameworkDetail,
  version: FrameworkVersionSummary,
) {
  const presentation =
    frameworkVersionPresentation(
      framework,
      version,
    )

  return `${version.versionLabel} (${presentation.label})`
}