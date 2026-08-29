import {
  emptyAssessmentRequirementFilters,
} from './assessmentRequirementFiltersModel'

import type {
  AssessmentRequirementFilterState,
} from './assessmentRequirementFiltersModel'

import type {
  AssessmentRequirementSort,
} from './assessmentRequirementsExperienceModel'


export type AssessmentRequirementWorkspaceLevel =
  | 'domains'
  | 'controls'
  | 'objectives'


export type AssessmentRequirementWorkspaceState = {
  searches:
    Record<
      AssessmentRequirementWorkspaceLevel,
      string
    >

  filters:
    Record<
      AssessmentRequirementWorkspaceLevel,
      AssessmentRequirementFilterState
    >

  savedViews:
    Record<
      AssessmentRequirementWorkspaceLevel,
      string
    >

  sorts:
    Record<
      AssessmentRequirementWorkspaceLevel,
      AssessmentRequirementSort
    >

  pageSizes:
    Record<
      AssessmentRequirementWorkspaceLevel,
      number
    >
}


export const
assessmentRequirementWorkspaceStatePreferenceKey =
  'arty.assessmentRequirements.workspaceState.v1'


export const
assessmentRequirementPageSizeOptions =
  [
    12,
    24,
    36,
    48,
    96,
  ] as const


const savedViewValues =
  new Set([
    'all',
    'evidence-gaps',
    'trending-met',
    'trending-not-met',
    'active-work',
    'not-started',
    'custom',
  ])


const sortValues =
  new Set<
    AssessmentRequirementSort
  >([
    'framework',
    'name',
    'progress',
  ])


function recordValue(
  value:
    unknown,
):
  Record<string, unknown> {
  return (
    value !==
      null &&
    typeof value ===
      'object' &&
    !Array.isArray(
      value,
    )
  )
    ? value as
        Record<
          string,
          unknown
        >
    : {}
}


function stringArray<
  T extends string,
>(
  value:
    unknown,
):
  T[] {
  if (
    !Array.isArray(
      value,
    )
  ) {
    return []
  }

  return value.filter(
    (
      item,
    ): item is T =>
      typeof item ===
        'string' &&
      item.trim().length >
        0,
  )
}


function nullablePercentage(
  value:
    unknown,
) {
  if (
    typeof value !==
      'number' ||
    !Number.isFinite(
      value,
    )
  ) {
    return null
  }

  return Math.min(
    100,
    Math.max(
      0,
      value,
    ),
  )
}


function nullablePositiveInteger(
  value:
    unknown,
) {
  if (
    typeof value !==
      'number' ||
    !Number.isInteger(
      value,
    ) ||
    value <=
      0
  ) {
    return null
  }

  return Math.min(
    value,
    3650,
  )
}


function freshFilter():
AssessmentRequirementFilterState {
  return {
    ...emptyAssessmentRequirementFilters,

    statuses: [
      ...emptyAssessmentRequirementFilters
        .statuses,
    ],

    workflowStates: [
      ...emptyAssessmentRequirementFilters
        .workflowStates,
    ],

    objectiveCompletion: [
      ...emptyAssessmentRequirementFilters
        .objectiveCompletion,
    ],

    trendingDeterminations: [
      ...emptyAssessmentRequirementFilters
        .trendingDeterminations,
    ],

    finalDeterminations: [
      ...emptyAssessmentRequirementFilters
        .finalDeterminations,
    ],

    evidenceStates: [
      ...emptyAssessmentRequirementFilters
        .evidenceStates,
    ],

    assignedAssessorUserIds: [
      ...emptyAssessmentRequirementFilters
        .assignedAssessorUserIds,
    ],

    assessmentMethods: [
      ...emptyAssessmentRequirementFilters
        .assessmentMethods,
    ],
  }
}


function normalizeFilter(
  value:
    unknown,
):
AssessmentRequirementFilterState {
  const source =
    recordValue(
      value,
    )

  return {
    ...freshFilter(),

    statuses:
      stringArray<
        AssessmentRequirementFilterState[
          'statuses'
        ][number]
      >(
        source.statuses,
      ),

    workflowStates:
      stringArray<
        AssessmentRequirementFilterState[
          'workflowStates'
        ][number]
      >(
        source.workflowStates,
      ),

    progressMinimum:
      nullablePercentage(
        source.progressMinimum,
      ),

    progressMaximum:
      nullablePercentage(
        source.progressMaximum,
      ),

    objectiveCompletion:
      stringArray<
        AssessmentRequirementFilterState[
          'objectiveCompletion'
        ][number]
      >(
        source.objectiveCompletion,
      ),

    needsEvidence:
      typeof source.needsEvidence ===
        'boolean'
        ? source.needsEvidence
        : null,

    trendingDeterminations:
      stringArray<
        AssessmentRequirementFilterState[
          'trendingDeterminations'
        ][number]
      >(
        source.trendingDeterminations,
      ),

    finalDeterminations:
      stringArray<
        AssessmentRequirementFilterState[
          'finalDeterminations'
        ][number]
      >(
        source.finalDeterminations,
      ),

    evidenceStates:
      stringArray<
        AssessmentRequirementFilterState[
          'evidenceStates'
        ][number]
      >(
        source.evidenceStates,
      ),

    assignedAssessorUserIds:
      stringArray<
        AssessmentRequirementFilterState[
          'assignedAssessorUserIds'
        ][number]
      >(
        source.assignedAssessorUserIds,
      ),

    assessmentMethods:
      stringArray<
        AssessmentRequirementFilterState[
          'assessmentMethods'
        ][number]
      >(
        source.assessmentMethods,
      ),

    findings:
      source.findings ===
        'has' ||
      source.findings ===
        'none'
        ? source.findings
        : null,

    tasks:
      source.tasks ===
        'has' ||
      source.tasks ===
        'none'
        ? source.tasks
        : null,

    updatedWithinDays:
      nullablePositiveInteger(
        source.updatedWithinDays,
      ),
  }
}


export function
createDefaultAssessmentRequirementWorkspaceState():
AssessmentRequirementWorkspaceState {
  return {
    searches: {
      domains:
        '',
      controls:
        '',
      objectives:
        '',
    },

    filters: {
      domains:
        freshFilter(),
      controls:
        freshFilter(),
      objectives:
        freshFilter(),
    },

    savedViews: {
      domains:
        'all',
      controls:
        'all',
      objectives:
        'all',
    },

    sorts: {
      domains:
        'framework',
      controls:
        'framework',
      objectives:
        'framework',
    },

    pageSizes: {
      domains:
        24,
      controls:
        24,
      objectives:
        36,
    },
  }
}


function searchValue(
  value:
    unknown,
) {
  return typeof value ===
    'string'
    ? value.slice(
        0,
        300,
      )
    : ''
}


function savedViewValue(
  value:
    unknown,
) {
  return (
    typeof value ===
      'string' &&
    savedViewValues.has(
      value,
    )
  )
    ? value
    : 'all'
}


function sortValue(
  value:
    unknown,
):
AssessmentRequirementSort {
  return (
    typeof value ===
      'string' &&
    sortValues.has(
      value as
        AssessmentRequirementSort,
    )
  )
    ? value as
        AssessmentRequirementSort
    : 'framework'
}


function pageSizeValue(
  value:
    unknown,
  fallback:
    number,
) {
  if (
    typeof value !==
      'number'
  ) {
    return fallback
  }

  return assessmentRequirementPageSizeOptions.some(
    option =>
      option ===
      value,
  )
    ? value
    : fallback
}


export function
loadAssessmentRequirementWorkspaceState(
  raw:
    string |
    null,
):
AssessmentRequirementWorkspaceState {
  const defaults =
    createDefaultAssessmentRequirementWorkspaceState()

  if (!raw) {
    return defaults
  }

  try {
    const parsed =
      recordValue(
        JSON.parse(
          raw,
        ),
      )

    const searches =
      recordValue(
        parsed.searches,
      )

    const filters =
      recordValue(
        parsed.filters,
      )

    const savedViews =
      recordValue(
        parsed.savedViews,
      )

    const sorts =
      recordValue(
        parsed.sorts,
      )

    const pageSizes =
      recordValue(
        parsed.pageSizes,
      )

    return {
      searches: {
        domains:
          searchValue(
            searches.domains,
          ),

        controls:
          searchValue(
            searches.controls,
          ),

        objectives:
          searchValue(
            searches.objectives,
          ),
      },

      filters: {
        domains:
          normalizeFilter(
            filters.domains,
          ),

        controls:
          normalizeFilter(
            filters.controls,
          ),

        objectives:
          normalizeFilter(
            filters.objectives,
          ),
      },

      savedViews: {
        domains:
          savedViewValue(
            savedViews.domains,
          ),

        controls:
          savedViewValue(
            savedViews.controls,
          ),

        objectives:
          savedViewValue(
            savedViews.objectives,
          ),
      },

      sorts: {
        domains:
          sortValue(
            sorts.domains,
          ),

        controls:
          sortValue(
            sorts.controls,
          ),

        objectives:
          sortValue(
            sorts.objectives,
          ),
      },

      pageSizes: {
        domains:
          pageSizeValue(
            pageSizes.domains,
            defaults.pageSizes.domains,
          ),

        controls:
          pageSizeValue(
            pageSizes.controls,
            defaults.pageSizes.controls,
          ),

        objectives:
          pageSizeValue(
            pageSizes.objectives,
            defaults.pageSizes.objectives,
          ),
      },
    }
  } catch {
    return defaults
  }
}


export function
serializeAssessmentRequirementWorkspaceState(
  state:
    AssessmentRequirementWorkspaceState,
) {
  return JSON.stringify(
    state,
  )
}


export function
assessmentRequirementPageCount(
  itemCount:
    number,
  pageSize:
    number,
) {
  if (
    itemCount <=
      0 ||
    pageSize <=
      0
  ) {
    return 1
  }

  return Math.max(
    1,
    Math.ceil(
      itemCount /
      pageSize,
    ),
  )
}


export function
clampAssessmentRequirementPage(
  page:
    number,
  itemCount:
    number,
  pageSize:
    number,
) {
  const pageCount =
    assessmentRequirementPageCount(
      itemCount,
      pageSize,
    )

  if (
    !Number.isFinite(
      page,
    )
  ) {
    return 1
  }

  return Math.min(
    pageCount,
    Math.max(
      1,
      Math.floor(
        page,
      ),
    ),
  )
}


export function
paginateAssessmentRequirementItems<
  T,
>(
  items:
    T[],
  page:
    number,
  pageSize:
    number,
) {
  const safePage =
    clampAssessmentRequirementPage(
      page,
      items.length,
      pageSize,
    )

  const start =
    (
      safePage -
      1
    ) *
    pageSize

  return items.slice(
    start,
    start +
      pageSize,
  )
}


export function
assessmentRequirementPageRange(
  itemCount:
    number,
  page:
    number,
  pageSize:
    number,
) {
  if (
    itemCount <=
    0
  ) {
    return {
      start:
        0,
      end:
        0,
    }
  }

  const safePage =
    clampAssessmentRequirementPage(
      page,
      itemCount,
      pageSize,
    )

  const start =
    (
      safePage -
      1
    ) *
      pageSize +
    1

  return {
    start,

    end:
      Math.min(
        itemCount,
        start +
          pageSize -
          1,
      ),
  }
}