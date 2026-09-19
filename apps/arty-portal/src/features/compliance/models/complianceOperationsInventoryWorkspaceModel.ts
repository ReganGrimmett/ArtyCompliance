import {
  complianceOperationsPermissions as P,
  type ComplianceOperationsPermission,
} from '../security/complianceOperationsPermissions'

export type ComplianceInventoryArea =
  | 'overview'
  | 'users'
  | 'devices'
  | 'groups'
  | 'privileged-access'
  | 'service-accounts'
  | 'software'

export type ComplianceInventorySortDirection =
  | 'asc'
  | 'desc'

export type ComplianceInventoryFocusFilter = {
  queryKey: string
  label: string
}

export type ComplianceInventoryAreaDefinition = {
  key: ComplianceInventoryArea
  label: string
  endpoint: string
  permission: ComplianceOperationsPermission
  sortFields: readonly string[]
  defaultSort: string
  filterKeys: readonly string[]
  focusFilter: ComplianceInventoryFocusFilter | null
}

export type ComplianceInventoryQueryState = {
  area: ComplianceInventoryArea
  search: string
  page: number
  pageSize: number
  sort: string
  direction: ComplianceInventorySortDirection
  pendingReviewOnly: boolean
  focusOnly: boolean
  filters: Readonly<Record<string, string>>
}

const pageSizes =
  new Set([
    10,
    25,
    50,
    100,
  ])

export const complianceInventoryAreaDefinitions:
  readonly ComplianceInventoryAreaDefinition[] = [
    {
      key:
        'overview',
      label:
        'Overview',
      endpoint:
        'overview',
      permission:
        P.inventoryViewOverview,
      sortFields:
        [],
      defaultSort:
        '',
      filterKeys:
        [],
      focusFilter:
        null,
    },
    {
      key:
        'users',
      label:
        'Users',
      endpoint:
        'users',
      permission:
        P.usersView,
      sortFields: [
        'name',
        'upn',
        'usertype',
        'status',
        'classification',
        'department',
        'lastsignin',
      ],
      defaultSort:
        'name',
      filterKeys: [
        'statuses',
        'userTypes',
        'classificationKeys',
        'departments',
      ],
      focusFilter: {
        queryKey:
          'inactiveOnly',
        label:
          'Inactive only',
      },
    },
    {
      key:
        'devices',
      label:
        'Devices',
      endpoint:
        'devices',
      permission:
        P.devicesView,
      sortFields: [
        'name',
        'classification',
        'os',
        'osversion',
      ],
      defaultSort:
        'name',
      filterKeys: [
        'classificationKeys',
        'operatingSystems',
        'missingSourceKeys',
      ],
      focusFilter: {
        queryKey:
          'inactiveOnly',
        label:
          'Inactive only',
      },
    },
    {
      key:
        'groups',
      label:
        'Groups',
      endpoint:
        'groups',
      permission:
        P.groupsView,
      sortFields: [
        'name',
        'type',
        'membership',
        'roleassignable',
        'security',
        'lastseen',
      ],
      defaultSort:
        'name',
      filterKeys: [
        'groupTypes',
        'membershipTypes',
        'roleAssignableOnly',
        'securityEnabledOnly',
      ],
      focusFilter: {
        queryKey:
          'privilegedOnly',
        label:
          'Privileged only',
      },
    },
    {
      key:
        'privileged-access',
      label:
        'Privileged Access',
      endpoint:
        'privileged-access',
      permission:
        P.privilegedAccessView,
      sortFields: [
        'role',
        'state',
        'path',
        'scope',
        'expiration',
        'lastseen',
      ],
      defaultSort:
        'role',
      filterKeys: [
        'assignmentStates',
        'assignmentPaths',
      ],
      focusFilter: {
        queryKey:
          'pimOnly',
        label:
          'PIM only',
      },
    },
    {
      key:
        'service-accounts',
      label:
        'Service Accounts',
      endpoint:
        'service-accounts',
      permission:
        P.serviceAccountsView,
      sortFields: [
        'name',
        'status',
        'subtype',
        'lastreviewed',
        'nextreview',
        'updated',
      ],
      defaultSort:
        'name',
      filterKeys: [
        'detectionStatuses',
        'subtypes',
        'privilegedOnly',
      ],
      focusFilter: {
        queryKey:
          'includeInactive',
        label:
          'Include inactive',
      },
    },
    {
      key:
        'software',
      label:
        'Software',
      endpoint:
        'software',
      permission:
        P.softwareView,
      sortFields: [
        'name',
        'publisher',
        'governance',
        'lastseen',
      ],
      defaultSort:
        'name',
      filterKeys: [
        'governanceStatuses',
        'publishers',
      ],
      focusFilter: {
        queryKey:
          'installedOnly',
        label:
          'Installed only',
      },
    },
  ]

const areaMap =
  new Map<
    ComplianceInventoryArea,
    ComplianceInventoryAreaDefinition
  >(
    complianceInventoryAreaDefinitions.map(
      value => [
        value.key,
        value,
      ],
    ),
  )

export function complianceInventoryAreaDefinition(
  area: ComplianceInventoryArea,
) {
  const definition =
    areaMap.get(
      area,
    )

  if (!definition) {
    throw new Error(
      `Unknown Compliance Operations inventory area: ${area}`,
    )
  }

  return definition
}

export function isComplianceInventoryArea(
  value: string | null,
): value is ComplianceInventoryArea {
  return Boolean(
    value &&
    areaMap.has(
      value as ComplianceInventoryArea,
    ),
  )
}

function positiveInteger(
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

  return Number.isSafeInteger(
    parsed,
  ) &&
    parsed >
      0
    ? parsed
    : fallback
}

function booleanValue(
  value: string | null,
) {
  return value ===
    'true'
}

export function defaultComplianceInventoryQueryState(
  area:
    ComplianceInventoryArea =
      'overview',
): ComplianceInventoryQueryState {
  const definition =
    complianceInventoryAreaDefinition(
      area,
    )

  return {
    area,
    search:
      '',
    page:
      1,
    pageSize:
      25,
    sort:
      definition.defaultSort,
    direction:
      'asc',
    pendingReviewOnly:
      false,
    focusOnly:
      false,
    filters:
      {},
  }
}

export function parseComplianceInventoryQueryState(
  params: URLSearchParams,
): ComplianceInventoryQueryState {
  const requestedArea =
    params.get(
      'area',
    )

  const area =
    isComplianceInventoryArea(
      requestedArea,
    )
      ? requestedArea
      : 'overview'

  const definition =
    complianceInventoryAreaDefinition(
      area,
    )

  const requestedPageSize =
    positiveInteger(
      params.get(
        'pageSize',
      ),
      25,
    )

  const requestedSort =
    params.get(
      'sort',
    ) ??
    definition.defaultSort

  const direction =
    params.get(
      'direction',
    ) ===
      'desc'
      ? 'desc'
      : 'asc'

  const filters:
    Record<string, string> = {}

  for (
    const key
    of definition.filterKeys
  ) {
    const value =
      params.get(
        key,
      )

    if (
      value !==
        null &&
      value.trim().length >
        0
    ) {
      filters[key] =
        value.trim()
    }
  }

  return {
    area,
    search:
      (
        params.get(
          'search',
        ) ??
        ''
      ).trim(),
    page:
      positiveInteger(
        params.get(
          'page',
        ),
        1,
      ),
    pageSize:
      pageSizes.has(
        requestedPageSize,
      )
        ? requestedPageSize
        : 25,
    sort:
      definition.sortFields.includes(
        requestedSort,
      )
        ? requestedSort
        : definition.defaultSort,
    direction,
    pendingReviewOnly:
      booleanValue(
        params.get(
          'pendingReviewOnly',
        ),
      ),
    focusOnly:
      definition.focusFilter
        ? booleanValue(
            params.get(
              definition
                .focusFilter
                .queryKey,
            ),
          )
        : false,
    filters,
  }
}

export function serializeComplianceInventoryQueryState(
  state: ComplianceInventoryQueryState,
) {
  const definition =
    complianceInventoryAreaDefinition(
      state.area,
    )

  const params =
    new URLSearchParams()

  params.set(
    'area',
    state.area,
  )

  if (
    state.area ===
    'overview'
  ) {
    return params
  }

  if (
    state.search.trim().length >
    0
  ) {
    params.set(
      'search',
      state.search.trim(),
    )
  }

  params.set(
    'page',
    Math.max(
      1,
      state.page,
    ).toString(),
  )

  params.set(
    'pageSize',
    (
      pageSizes.has(
        state.pageSize,
      )
        ? state.pageSize
        : 25
    ).toString(),
  )

  params.set(
    'sort',
    definition.sortFields.includes(
      state.sort,
    )
      ? state.sort
      : definition.defaultSort,
  )

  params.set(
    'direction',
    state.direction ===
      'desc'
      ? 'desc'
      : 'asc',
  )

  if (
    state.pendingReviewOnly
  ) {
    params.set(
      'pendingReviewOnly',
      'true',
    )
  }

  if (
    state.focusOnly &&
    definition.focusFilter
  ) {
    params.set(
      definition
        .focusFilter
        .queryKey,
      'true',
    )
  }

  for (
    const key
    of definition.filterKeys
  ) {
    const value =
      state.filters[
        key
      ]

    if (
      value &&
      value.trim().length >
        0
    ) {
      params.set(
        key,
        value.trim(),
      )
    }
  }

  return params
}

export function buildComplianceInventoryApiQuery(
  state: ComplianceInventoryQueryState,
) {
  if (
    state.area ===
    'overview'
  ) {
    return new URLSearchParams()
  }

  const serialized =
    serializeComplianceInventoryQueryState(
      state,
    )

  serialized.delete(
    'area',
  )

  return serialized
}

export function complianceInventoryAreaVisible(
  permissions:
    readonly string[],
  area:
    ComplianceInventoryArea,
) {
  return permissions.includes(
    complianceInventoryAreaDefinition(
      area,
    ).permission,
  )
}
