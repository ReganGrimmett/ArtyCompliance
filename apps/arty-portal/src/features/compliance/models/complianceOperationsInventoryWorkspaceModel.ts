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

export type ComplianceInventoryGroupField = Readonly<{
  key: string
  label: string
  field: string
  sort: string
}>
export type ComplianceInventoryAreaDefinition = {
  key: ComplianceInventoryArea
  label: string
  endpoint: string
  permission: ComplianceOperationsPermission
  sortFields: readonly string[]
  groupFields: readonly ComplianceInventoryGroupField[]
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
  groupBy?: string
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
      groupFields:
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
      groupFields: [
        {
          key: 'status',
          label: 'Status',
          field: 'status',
          sort: 'status',
        },
        {
          key: 'classification',
          label: 'Classification',
          field: 'classificationKey',
          sort: 'classification',
        },
        {
          key: 'usertype',
          label: 'User Type',
          field: 'userType',
          sort: 'usertype',
        },
        {
          key: 'department',
          label: 'Department',
          field: 'department',
          sort: 'department',
        },
      ],
      defaultSort:
        'name',
      filterKeys: [
        'statuses',
        'userTypes',
        'classificationKeys',
        'departments',
        'privilegedOnly',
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
      groupFields: [
        {
          key: 'classification',
          label: 'Classification',
          field: 'classificationKey',
          sort: 'classification',
        },
        {
          key: 'os',
          label: 'Operating System',
          field: 'operatingSystem',
          sort: 'os',
        },
        {
          key: 'osversion',
          label: 'OS Version',
          field: 'operatingSystemVersion',
          sort: 'osversion',
        },
      ],
      defaultSort:
        'name',
      filterKeys: [
        'classificationKeys',
        'operatingSystems',
        'missingSourceKeys',
        'managedOnly',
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
      groupFields: [
        {
          key: 'type',
          label: 'Type',
          field: 'groupType',
          sort: 'type',
        },
        {
          key: 'membership',
          label: 'Membership',
          field: 'membershipType',
          sort: 'membership',
        },
        {
          key: 'roleassignable',
          label: 'Role Assignable',
          field: 'isRoleAssignable',
          sort: 'roleassignable',
        },
        {
          key: 'security',
          label: 'Security Enabled',
          field: 'isSecurityEnabled',
          sort: 'security',
        },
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
      groupFields: [
        {
          key: 'role',
          label: 'Role',
          field: 'roleDisplayName',
          sort: 'role',
        },
        {
          key: 'state',
          label: 'Assignment State',
          field: 'assignmentState',
          sort: 'state',
        },
        {
          key: 'path',
          label: 'Assignment Path',
          field: 'assignmentPath',
          sort: 'path',
        },
        {
          key: 'scope',
          label: 'Scope',
          field: 'scopeDisplayName',
          sort: 'scope',
        },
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
      groupFields: [
        {
          key: 'status',
          label: 'Detection Status',
          field: 'detectionStatus',
          sort: 'status',
        },
        {
          key: 'subtype',
          label: 'Subtype',
          field: 'subtype',
          sort: 'subtype',
        },
      ],
      defaultSort:
        'name',
      filterKeys: [
        'detectionStatuses',
        'subtypes',
        'privilegedOnly',
        'inactiveOnly',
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
      groupFields: [
        {
          key: 'publisher',
          label: 'Publisher',
          field: 'publisher',
          sort: 'publisher',
        },
        {
          key: 'governance',
          label: 'Authorization Status',
          field: 'governanceStatus',
          sort: 'governance',
        },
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
    groupBy:
      '',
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

  const requestedGroupBy =
    (
      params.get(
        'groupBy',
      ) ??
      ''
    ).trim()

  const groupDefinition =
    definition.groupFields.find(
      value =>
        value.key ===
        requestedGroupBy,
    )

  const groupBy =
    groupDefinition
      ?.key ??
    ''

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
      groupDefinition
        ?.sort ??
      (
        definition.sortFields.includes(
          requestedSort,
        )
          ? requestedSort
          : definition.defaultSort
      ),
    direction,
    groupBy,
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

  const serializedGroupBy =
    (
      state.groupBy ??
      ''
    ).trim()

  const groupDefinition =
    definition.groupFields.find(
      value =>
        value.key ===
        serializedGroupBy,
    )
  params.set(
    'sort',
    groupDefinition
      ?.sort ??
    (
      definition.sortFields.includes(
        state.sort,
      )
        ? state.sort
        : definition.defaultSort
    ),
  )

  params.set(
    'direction',
    state.direction ===
      'desc'
      ? 'desc'
      : 'asc',
  )

  if (groupDefinition) {
    params.set(
      'groupBy',
      groupDefinition.key,
    )
  }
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

  // Group By is presentation state. Its selected field already
  // determines the canonical server-side sort.
  serialized.delete(
    'groupBy',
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
export const complianceInventoryAreaDescriptions:
  Readonly<
    Record<
      ComplianceInventoryArea,
      string
    >
  > = {
    overview:
      'Review canonical users, devices, groups, privileged access, service accounts, software, inventory distribution, and recent change activity.',
    users:
      'Govern canonical user identities, account status, privileged access, group membership, and review posture for the active Compliance Operations target.',
    devices:
      'Review canonical devices, management coverage, classification, operating systems, and review posture for the active Compliance Operations target.',
    groups:
      'Govern canonical groups, membership models, security characteristics, privileged exposure, and review posture for the active Compliance Operations target.',
    'privileged-access':
      'Review privileged assignments, assignment paths, eligibility, PIM posture, scope, and authorized governance review for the active target.',
    'service-accounts':
      'Track governed service identities, detection status, subtype, privileged exposure, lifecycle state, and review posture for the active target.',
    software:
      'Review canonical software products, publishers, installation footprint, governance status, and review posture for the active target.',
  }

export const complianceInventorySearchPlaceholders:
  Readonly<
    Record<
      ComplianceInventoryArea,
      string
    >
  > = {
    overview:
      'Search Asset Inventory',
    users:
      'Search users by name, email, UPN, or role',
    devices:
      'Search devices by name, operating system, classification, or source',
    groups:
      'Search groups by name, type, membership, or source',
    'privileged-access':
      'Search privileged access by user, role, scope, or assignment path',
    'service-accounts':
      'Search service accounts by name, UPN, subtype, or detection status',
    software:
      'Search software by name, publisher, governance, or installation data',
  }

export const complianceInventorySourceLabels:
  Readonly<
    Record<
      ComplianceInventoryArea,
      string
    >
  > = {
    overview:
      'Canonical inventory sources',
    users:
      'Microsoft Entra ID',
    devices:
      'Canonical device sources',
    groups:
      'Microsoft Entra ID',
    'privileged-access':
      'Microsoft Entra ID',
    'service-accounts':
      'Canonical identity sources',
    software:
      'Canonical software sources',
  }

// STEP240R9A_INVENTORY_COPY_HELPERS
