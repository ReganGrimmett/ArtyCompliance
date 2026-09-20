import {
  buildComplianceInventoryDetailPath,
  type ComplianceInventoryDetailArea,
} from './complianceOperationsInventoryDetailModel'

export const complianceChangeReviewStatuses = [
  'Pending',
  'Approved',
  'Declined',
  'Resolved',
] as const

export type ComplianceChangeReviewStatus =
  (typeof complianceChangeReviewStatuses)[number]

export const complianceChangeReviewCategories = [
  'Users',
  'Devices',
  'Groups',
  'PrivilegedAccess',
  'ServiceAccounts',
  'Software',
] as const

export type ComplianceChangeReviewCategory =
  (typeof complianceChangeReviewCategories)[number]

export const complianceChangeReviewSortFields = [
  'friendlynumber',
  'status',
  'category',
  'due',
  'detected',
  'updated',
] as const

export type ComplianceChangeReviewSortField =
  (typeof complianceChangeReviewSortFields)[number]

export type ComplianceChangeReviewSortDirection =
  'asc' | 'desc'

export type ComplianceChangeReviewQueryState = Readonly<{
  search: string
  statuses: readonly ComplianceChangeReviewStatus[]
  categories: readonly ComplianceChangeReviewCategory[]
  assignedToMeOnly: boolean
  overdueOnly: boolean
  page: number
  pageSize: 25 | 50 | 100 | 200
  sort: ComplianceChangeReviewSortField
  direction: ComplianceChangeReviewSortDirection
}>

const allowedPageSizes =
  new Set<number>([
    25,
    50,
    100,
    200,
  ])

export const defaultComplianceChangeReviewQueryState:
  ComplianceChangeReviewQueryState = {
    search: '',
    statuses: [],
    categories: [],
    assignedToMeOnly: false,
    overdueOnly: false,
    page: 1,
    pageSize: 25,
    sort: 'detected',
    direction: 'desc',
  }

export function isComplianceChangeReviewStatus(
  value: unknown,
): value is ComplianceChangeReviewStatus {
  return (
    typeof value === 'string' &&
    (
      complianceChangeReviewStatuses as readonly string[]
    ).includes(
      value,
    )
  )
}

export function isComplianceChangeReviewCategory(
  value: unknown,
): value is ComplianceChangeReviewCategory {
  return (
    typeof value === 'string' &&
    (
      complianceChangeReviewCategories as readonly string[]
    ).includes(
      value,
    )
  )
}

function isSortField(
  value: unknown,
): value is ComplianceChangeReviewSortField {
  return (
    typeof value === 'string' &&
    (
      complianceChangeReviewSortFields as readonly string[]
    ).includes(
      value,
    )
  )
}

function canonicalList<T extends string>(
  values: readonly string[],
  catalog: readonly T[],
): readonly T[] {
  const requested =
    new Set(
      values,
    )

  return catalog.filter(
    value =>
      requested.has(
        value,
      ),
  )
}

function parseList(
  value: string | null,
) {
  if (!value) {
    return []
  }

  return value
    .split(',')
    .map(
      item =>
        item.trim(),
    )
    .filter(
      Boolean,
    )
}

function parsePositiveInteger(
  value: string | null,
  fallback: number,
) {
  if (!value) {
    return fallback
  }

  const parsed =
    Number.parseInt(
      value,
      10,
    )

  return (
    Number.isInteger(
      parsed,
    ) &&
    parsed > 0
  )
    ? parsed
    : fallback
}

export function parseComplianceChangeReviewQueryState(
  params: URLSearchParams,
): ComplianceChangeReviewQueryState {
  const search =
    (
      params.get(
        'search',
      ) ??
      ''
    )
      .trim()
      .slice(
        0,
        200,
      )

  const statuses =
    canonicalList(
      parseList(
        params.get(
          'statuses',
        ),
      ),
      complianceChangeReviewStatuses,
    )

  const categories =
    canonicalList(
      parseList(
        params.get(
          'categories',
        ),
      ),
      complianceChangeReviewCategories,
    )

  const page =
    parsePositiveInteger(
      params.get(
        'page',
      ),
      1,
    )

  const requestedPageSize =
    parsePositiveInteger(
      params.get(
        'pageSize',
      ),
      25,
    )

  const pageSize =
    allowedPageSizes.has(
      requestedPageSize,
    )
      ? requestedPageSize as
          | 25
          | 50
          | 100
          | 200
      : 25

  const requestedSort =
    params.get(
      'sort',
    )

  const sort =
    isSortField(
      requestedSort,
    )
      ? requestedSort
      : 'detected'

  const requestedDirection =
    params.get(
      'direction',
    )

  const direction:
    ComplianceChangeReviewSortDirection =
    requestedDirection ===
    'asc'
      ? 'asc'
      : 'desc'

  return {
    search,
    statuses,
    categories,
    assignedToMeOnly:
      params.get(
        'assignedToMeOnly',
      ) ===
      '1',
    overdueOnly:
      params.get(
        'overdueOnly',
      ) ===
      '1',
    page,
    pageSize,
    sort,
    direction,
  }
}

export function serializeComplianceChangeReviewQueryState(
  state: ComplianceChangeReviewQueryState,
) {
  const params =
    new URLSearchParams()

  const search =
    state.search
      .trim()
      .slice(
        0,
        200,
      )

  if (search) {
    params.set(
      'search',
      search,
    )
  }

  if (
    state.statuses.length >
    0
  ) {
    params.set(
      'statuses',
      canonicalList(
        state.statuses,
        complianceChangeReviewStatuses,
      ).join(','),
    )
  }

  if (
    state.categories.length >
    0
  ) {
    params.set(
      'categories',
      canonicalList(
        state.categories,
        complianceChangeReviewCategories,
      ).join(','),
    )
  }

  if (
    state.assignedToMeOnly
  ) {
    params.set(
      'assignedToMeOnly',
      '1',
    )
  }

  if (state.overdueOnly) {
    params.set(
      'overdueOnly',
      '1',
    )
  }

  if (state.page !== 1) {
    params.set(
      'page',
      String(
        state.page,
      ),
    )
  }

  if (
    state.pageSize !==
    25
  ) {
    params.set(
      'pageSize',
      String(
        state.pageSize,
      ),
    )
  }

  if (
    state.sort !==
    'detected'
  ) {
    params.set(
      'sort',
      state.sort,
    )
  }

  if (
    state.direction !==
    'desc'
  ) {
    params.set(
      'direction',
      state.direction,
    )
  }

  return params
}

export function buildComplianceChangeReviewApiQuery(
  state: ComplianceChangeReviewQueryState,
) {
  const params =
    serializeComplianceChangeReviewQueryState(
      state,
    )

  /*
   * Send normalized paging/sort explicitly so the server response can be
   * compared with the request rather than relying on implicit defaults.
   */
  params.set(
    'page',
    String(
      state.page,
    ),
  )
  params.set(
    'pageSize',
    String(
      state.pageSize,
    ),
  )
  params.set(
    'sort',
    state.sort,
  )
  params.set(
    'direction',
    state.direction,
  )

  return params
}

export function buildComplianceChangeReviewDetailPath(
  changeReviewId: string,
  returnQuery?: string | null,
) {
  const base =
    `/compliance/change-reviews/${encodeURIComponent(
      changeReviewId,
    )}`

  if (!returnQuery) {
    return base
  }

  const normalized =
    serializeComplianceChangeReviewQueryState(
      parseComplianceChangeReviewQueryState(
        new URLSearchParams(
          returnQuery,
        ),
      ),
    ).toString()

  if (!normalized) {
    return base
  }

  const params =
    new URLSearchParams()

  params.set(
    'from',
    normalized,
  )

  return `${base}?${params.toString()}`
}

export function complianceChangeReviewReturnPath(
  from: string | null | undefined,
) {
  const normalized =
    from
      ? serializeComplianceChangeReviewQueryState(
          parseComplianceChangeReviewQueryState(
            new URLSearchParams(
              from,
            ),
          ),
        ).toString()
      : ''

  return normalized
    ? `/compliance/change-reviews?${normalized}`
    : '/compliance/change-reviews'
}

const subjectInventoryAreas:
  Readonly<Record<string, ComplianceInventoryDetailArea>> = {
    User:
      'users',
    Device:
      'devices',
    Group:
      'groups',
    PrivilegedAssignment:
      'privileged-access',
    SoftwareProduct:
      'software',
  }

export function complianceChangeReviewSubjectInventoryArea(
  subjectObjectKind: string,
): ComplianceInventoryDetailArea | null {
  return (
    subjectInventoryAreas[
      subjectObjectKind
    ] ??
    null
  )
}

export function buildComplianceChangeReviewSubjectPath(
  subjectObjectKind: string,
  subjectObjectId: string,
) {
  const area =
    complianceChangeReviewSubjectInventoryArea(
      subjectObjectKind,
    )

  return area
    ? buildComplianceInventoryDetailPath(
        area,
        subjectObjectId,
      )
    : null
}