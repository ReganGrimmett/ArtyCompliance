export const complianceScheduledReviewStatuses =
  [
    'Pending',
    'InProgress',
    'Completed',
    'Cancelled',
  ] as const

export type ComplianceScheduledReviewStatus =
  typeof complianceScheduledReviewStatuses[number]

export const complianceScheduledReviewScopeKeys =
  [
    'Users',
    'Devices',
    'Groups',
    'PrivilegedAccess',
    'ServiceAccounts',
    'Software',
  ] as const

export type ComplianceScheduledReviewSort =
  | 'friendlynumber'
  | 'status'
  | 'scope'
  | 'scheduled'
  | 'due'
  | 'updated'

export type ComplianceScheduledReviewQueryState =
  Readonly<{
    search: string
    statuses: readonly ComplianceScheduledReviewStatus[]
    scopeKeys: readonly string[]
    assignedToMeOnly: boolean
    overdueOnly: boolean
    page: number
    pageSize: number
    sort: ComplianceScheduledReviewSort
    direction: 'asc' | 'desc'
  }>

export const defaultComplianceScheduledReviewQuery:
  ComplianceScheduledReviewQueryState = {
    search: '',
    statuses: [],
    scopeKeys: [],
    assignedToMeOnly: false,
    overdueOnly: false,
    page: 1,
    pageSize: 25,
    sort: 'due',
    direction: 'asc',
  }

const statusSet =
  new Set<string>(
    complianceScheduledReviewStatuses,
  )

const sortSet =
  new Set<string>([
    'friendlynumber',
    'status',
    'scope',
    'scheduled',
    'due',
    'updated',
  ])

function boundedInteger(
  raw: string | null,
  fallback: number,
  minimum: number,
  maximum: number,
) {
  if (!raw) {
    return fallback
  }

  const parsed =
    Number.parseInt(
      raw,
      10,
    )

  return Number.isInteger(parsed) &&
    parsed >= minimum &&
    parsed <= maximum
    ? parsed
    : fallback
}

function splitValues(
  raw: string | null,
  maximum: number,
) {
  if (!raw) {
    return []
  }

  return Array.from(
    new Set(
      raw
        .split(',')
        .map(
          value =>
            value.trim(),
        )
        .filter(
          value =>
            value.length >
              0 &&
            value.length <=
              maximum,
        ),
    ),
  )
}

export function readComplianceScheduledReviewQuery(
  searchParams: URLSearchParams,
): ComplianceScheduledReviewQueryState {
  const statuses =
    splitValues(
      searchParams.get(
        'statuses',
      ),
      50,
    )
      .filter(
        value =>
          statusSet.has(
            value,
          ),
      ) as ComplianceScheduledReviewStatus[]

  const scopeKeys =
    splitValues(
      searchParams.get(
        'scopeKeys',
      ),
      100,
    )

  const sortRaw =
    searchParams
      .get(
        'sort',
      )
      ?.toLowerCase()

  const directionRaw =
    searchParams
      .get(
        'direction',
      )
      ?.toLowerCase()

  return {
    search:
      (
        searchParams.get(
          'search',
        ) ??
        ''
      )
        .trim()
        .slice(
          0,
          200,
        ),

    statuses,

    scopeKeys,

    assignedToMeOnly:
      searchParams.get(
        'assignedToMeOnly',
      ) ===
      'true',

    overdueOnly:
      searchParams.get(
        'overdueOnly',
      ) ===
      'true',

    page:
      boundedInteger(
        searchParams.get(
          'page',
        ),
        1,
        1,
        1000000,
      ),

    pageSize:
      boundedInteger(
        searchParams.get(
          'pageSize',
        ),
        25,
        1,
        200,
      ),

    sort:
      sortRaw &&
      sortSet.has(
        sortRaw,
      )
        ? sortRaw as
            ComplianceScheduledReviewSort
        : 'due',

    direction:
      directionRaw ===
        'desc'
        ? 'desc'
        : 'asc',
  }
}

export function buildComplianceScheduledReviewApiQuery(
  state:
    ComplianceScheduledReviewQueryState,
) {
  const query =
    new URLSearchParams()

  if (state.search) {
    query.set(
      'search',
      state.search.slice(
        0,
        200,
      ),
    )
  }

  if (
    state.statuses.length >
    0
  ) {
    query.set(
      'statuses',
      state.statuses.join(
        ',',
      ),
    )
  }

  if (
    state.scopeKeys.length >
    0
  ) {
    query.set(
      'scopeKeys',
      state.scopeKeys.join(
        ',',
      ),
    )
  }

  if (
    state.assignedToMeOnly
  ) {
    query.set(
      'assignedToMeOnly',
      'true',
    )
  }

  if (
    state.overdueOnly
  ) {
    query.set(
      'overdueOnly',
      'true',
    )
  }

  query.set(
    'page',
    String(
      state.page,
    ),
  )

  query.set(
    'pageSize',
    String(
      state.pageSize,
    ),
  )

  query.set(
    'sort',
    state.sort,
  )

  query.set(
    'direction',
    state.direction,
  )

  return query
}

export function buildComplianceScheduledReviewSearchParams(
  state:
    ComplianceScheduledReviewQueryState,
) {
  return buildComplianceScheduledReviewApiQuery(
    state,
  )
}

const inventoryAreaBySubjectKind:
  Readonly<
    Record<
      string,
      string
    >
  > = {
    User:
      'users',

    Users:
      'users',

    Device:
      'devices',

    Devices:
      'devices',

    Group:
      'groups',

    Groups:
      'groups',

    PrivilegedAccess:
      'privileged-access',

    ServiceAccount:
      'service-accounts',

    ServiceAccounts:
      'service-accounts',

    Software:
      'software',
  }

export function buildComplianceScheduledReviewSubjectPath(
  subjectKind: string,
  subjectObjectId: string,
) {
  const area =
    inventoryAreaBySubjectKind[
      subjectKind
    ]

  return area
    ? `/compliance/inventory/${encodeURIComponent(
        area,
      )}/${encodeURIComponent(
        subjectObjectId,
      )}`
    : null
}

export function complianceScheduledReviewReturnPath(
  value: string | null,
) {
  if (
    value &&
    (
      value ===
        '/compliance/scheduled-reviews' ||
      value.startsWith(
        '/compliance/scheduled-reviews?',
      )
    )
  ) {
    return value
  }

  return '/compliance/scheduled-reviews'
}