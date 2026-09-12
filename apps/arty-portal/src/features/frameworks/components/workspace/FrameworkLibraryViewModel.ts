export type FrameworkLibraryViewMode =
  | 'table'
  | 'card'

export type FrameworkLibraryCardDensity =
  | 'small'
  | 'medium'
  | 'large'

export type FrameworkLibraryLifecycleFilter =
  | 'active'
  | 'archived'
  | 'all'

export type FrameworkLibrarySourceFilter =
  | 'all'
  | 'managed'
  | 'organization'

export type FrameworkLibrarySort =
  | 'name-asc'
  | 'name-desc'
  | 'updated-desc'
  | 'updated-asc'

export type FrameworkLibraryColumnId =
  | 'framework'
  | 'code'
  | 'source'
  | 'lifecycle'
  | 'updated'

export type FrameworkLibraryColumn = {
  id: FrameworkLibraryColumnId
  label: string
}

export type FrameworkLibraryPresentationPreference = {
  viewMode: FrameworkLibraryViewMode
  density: FrameworkLibraryCardDensity
  visibleColumns:
    FrameworkLibraryColumnId[]
}

export type FrameworkLibrarySavedView = {
  id: string
  name: string
  lifecycle:
    FrameworkLibraryLifecycleFilter
  source:
    FrameworkLibrarySourceFilter
  sort: FrameworkLibrarySort
  viewMode: FrameworkLibraryViewMode
  density:
    FrameworkLibraryCardDensity
  visibleColumns:
    FrameworkLibraryColumnId[]
}

export const frameworkLibraryColumns:
  FrameworkLibraryColumn[] = [
    {
      id: 'framework',
      label: 'Framework',
    },
    {
      id: 'code',
      label: 'Code',
    },
    {
      id: 'source',
      label: 'Source',
    },
    {
      id: 'lifecycle',
      label: 'Lifecycle',
    },
    {
      id: 'updated',
      label: 'Updated',
    },
  ]

export const defaultFrameworkLibraryColumnIds =
  frameworkLibraryColumns.map(
    column =>
      column.id,
  )

export const defaultFrameworkLibraryPresentationPreference:
  FrameworkLibraryPresentationPreference = {
    viewMode: 'table',
    density: 'medium',
    visibleColumns: [
      ...defaultFrameworkLibraryColumnIds,
    ],
  }

export const frameworkLibrarySavedViews:
  FrameworkLibrarySavedView[] = [
    {
      id: 'active',
      name: 'Active Frameworks',
      lifecycle: 'active',
      source: 'all',
      sort: 'name-asc',
      viewMode: 'table',
      density: 'medium',
      visibleColumns: [
        ...defaultFrameworkLibraryColumnIds,
      ],
    },
    {
      id: 'organization-active',
      name: 'Organization / Provider',
      lifecycle: 'active',
      source: 'organization',
      sort: 'updated-desc',
      viewMode: 'table',
      density: 'medium',
      visibleColumns: [
        'framework',
        'code',
        'lifecycle',
        'updated',
      ],
    },
    {
      id: 'arty-managed',
      name: 'Arty-managed',
      lifecycle: 'active',
      source: 'managed',
      sort: 'name-asc',
      viewMode: 'card',
      density: 'medium',
      visibleColumns: [
        'framework',
        'code',
        'source',
        'updated',
      ],
    },
    {
      id: 'archived',
      name: 'Archived Frameworks',
      lifecycle: 'archived',
      source: 'all',
      sort: 'updated-desc',
      viewMode: 'table',
      density: 'medium',
      visibleColumns: [
        ...defaultFrameworkLibraryColumnIds,
      ],
    },
    {
      id: 'all',
      name: 'All Frameworks',
      lifecycle: 'all',
      source: 'all',
      sort: 'name-asc',
      viewMode: 'table',
      density: 'medium',
      visibleColumns: [
        ...defaultFrameworkLibraryColumnIds,
      ],
    },
  ]

const validColumnIds =
  new Set<
    FrameworkLibraryColumnId
  >(
    defaultFrameworkLibraryColumnIds,
  )

function isColumnId(
  value: unknown,
): value is FrameworkLibraryColumnId {
  return (
    typeof value ===
      'string' &&
    validColumnIds.has(
      value as FrameworkLibraryColumnId,
    )
  )
}

export function normalizeFrameworkLibraryPresentationPreference(
  value: unknown,
): FrameworkLibraryPresentationPreference {
  if (
    !value ||
    typeof value !==
      'object' ||
    Array.isArray(
      value,
    )
  ) {
    return {
      ...defaultFrameworkLibraryPresentationPreference,
      visibleColumns: [
        ...defaultFrameworkLibraryColumnIds,
      ],
    }
  }

  const candidate =
    value as {
      viewMode?: unknown
      density?: unknown
      visibleColumns?: unknown
    }

  const viewMode:
    FrameworkLibraryViewMode =
    candidate.viewMode ===
      'card'
      ? 'card'
      : 'table'

  const density:
    FrameworkLibraryCardDensity =
    candidate.density ===
      'small' ||
    candidate.density ===
      'large'
      ? candidate.density
      : 'medium'

  const candidateColumns =
    Array.isArray(
      candidate.visibleColumns,
    )
      ? candidate.visibleColumns
          .filter(
            isColumnId,
          )
      : []

  const visibleColumns =
    Array.from(
      new Set(
        candidateColumns,
      ),
    )

  return {
    viewMode,
    density,
    visibleColumns:
      visibleColumns.length >
      0
        ? visibleColumns
        : [
            ...defaultFrameworkLibraryColumnIds,
          ],
  }
}

function storageKey(
  scope: string,
) {
  const normalized =
    scope.trim() ||
    'default'

  return `arty.frameworkLibrary.presentation.v1:${normalized}`
}

export function readFrameworkLibraryPresentationPreference(
  scope: string,
): FrameworkLibraryPresentationPreference {
  if (
    typeof window ===
    'undefined'
  ) {
    return {
      ...defaultFrameworkLibraryPresentationPreference,
      visibleColumns: [
        ...defaultFrameworkLibraryColumnIds,
      ],
    }
  }

  try {
    const raw =
      window.localStorage.getItem(
        storageKey(
          scope,
        ),
      )

    if (!raw) {
      return {
        ...defaultFrameworkLibraryPresentationPreference,
        visibleColumns: [
          ...defaultFrameworkLibraryColumnIds,
        ],
      }
    }

    return normalizeFrameworkLibraryPresentationPreference(
      JSON.parse(
        raw,
      ),
    )
  }
  catch {
    return {
      ...defaultFrameworkLibraryPresentationPreference,
      visibleColumns: [
        ...defaultFrameworkLibraryColumnIds,
      ],
    }
  }
}

export function writeFrameworkLibraryPresentationPreference(
  scope: string,
  preference:
    FrameworkLibraryPresentationPreference,
) {
  if (
    typeof window ===
    'undefined'
  ) {
    return
  }

  try {
    window.localStorage.setItem(
      storageKey(
        scope,
      ),
      JSON.stringify(
        normalizeFrameworkLibraryPresentationPreference(
          preference,
        ),
      ),
    )
  }
  catch {
    /*
     * Presentation preference persistence is best-effort.
     * Browser privacy/storage restrictions must never block
     * Framework Library access.
     */
  }
}