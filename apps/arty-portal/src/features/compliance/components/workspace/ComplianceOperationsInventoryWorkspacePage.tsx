import ArtyActionButton from '../../../../components/actions/ArtyActionButton'
import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type FormEvent,
  type ReactNode,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Checkbox,
  Chip,
  FormControlLabel,
  Paper,
  Skeleton,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  TableSortLabel,
  TextField,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useSearchParams,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  complianceScopeKey,
} from '../../security/complianceOperationsAccess'

import {
  complianceOperationsRequestScope,
} from '../../security/complianceOperationsSessionScope'

import {
  complianceInventoryAreaDefinition,
  complianceInventoryAreaDefinitions,
  complianceInventoryAreaVisible,
  defaultComplianceInventoryQueryState,
  parseComplianceInventoryQueryState,
  serializeComplianceInventoryQueryState,
  type ComplianceInventoryArea,
  type ComplianceInventoryQueryState,
} from '../../models/complianceOperationsInventoryWorkspaceModel'

import {
  buildComplianceInventoryDetailPath,
  complianceInventoryRecordId,
} from '../../models/complianceOperationsInventoryDetailModel'

import {
  getComplianceOperationsInventory,
  type ComplianceOperationsInventoryListResponse,
  type ComplianceOperationsInventoryOverviewResponse,
  type ComplianceOperationsInventoryResult,
} from '../../../../services/api/complianceOperationsInventory'

type JsonObject =
  Record<string, unknown>

type InventoryColumn = {
  label: string
  field: string
  sort?: string
  kind?:
    | 'text'
    | 'count'
    | 'boolean'
    | 'date'
    | 'status'
}

type SummaryMetric = {
  label: string
  field: string
}

const columns:
  Readonly<
    Record<
      Exclude<
        ComplianceInventoryArea,
        'overview'
      >,
      readonly InventoryColumn[]
    >
  > = {
    users: [
      {
        label:
          'User',
        field:
          'displayName',
        sort:
          'name',
      },
      {
        label:
          'UPN',
        field:
          'userPrincipalName',
        sort:
          'upn',
      },
      {
        label:
          'Type',
        field:
          'userType',
        sort:
          'usertype',
        kind:
          'status',
      },
      {
        label:
          'Status',
        field:
          'status',
        sort:
          'status',
        kind:
          'status',
      },
      {
        label:
          'Classification',
        field:
          'classificationKey',
        sort:
          'classification',
        kind:
          'status',
      },
      {
        label:
          'Department',
        field:
          'department',
        sort:
          'department',
      },
      {
        label:
          'Privileged Roles',
        field:
          'privilegedRoleCount',
        kind:
          'count',
      },
      {
        label:
          'Last Sign-in',
        field:
          'lastSignInAtUtc',
        sort:
          'lastsignin',
        kind:
          'date',
      },
      {
        label:
          'Review',
        field:
          'reviewStatus',
        kind:
          'status',
      },
    ],
    devices: [
      {
        label:
          'Device',
        field:
          'displayName',
        sort:
          'name',
      },
      {
        label:
          'Classification',
        field:
          'classificationKey',
        sort:
          'classification',
        kind:
          'status',
      },
      {
        label:
          'Operating System',
        field:
          'operatingSystem',
        sort:
          'os',
      },
      {
        label:
          'OS Version',
        field:
          'operatingSystemVersion',
        sort:
          'osversion',
      },
      {
        label:
          'Intune',
        field:
          'intuneCoverage',
        kind:
          'status',
      },
      {
        label:
          'Defender',
        field:
          'defenderCoverage',
        kind:
          'status',
      },
      {
        label:
          'Compliance',
        field:
          'complianceState',
        kind:
          'status',
      },
      {
        label:
          'Inactive Days',
        field:
          'inactiveDays',
        kind:
          'count',
      },
      {
        label:
          'Last Observed',
        field:
          'lastObservedAtUtc',
        kind:
          'date',
      },
    ],
    groups: [
      {
        label:
          'Group',
        field:
          'displayName',
        sort:
          'name',
      },
      {
        label:
          'Type',
        field:
          'groupType',
        sort:
          'type',
        kind:
          'status',
      },
      {
        label:
          'Membership',
        field:
          'membershipType',
        sort:
          'membership',
        kind:
          'status',
      },
      {
        label:
          'Role Assignable',
        field:
          'isRoleAssignable',
        sort:
          'roleassignable',
        kind:
          'boolean',
      },
      {
        label:
          'Security Enabled',
        field:
          'isSecurityEnabled',
        sort:
          'security',
        kind:
          'boolean',
      },
      {
        label:
          'Users',
        field:
          'userMemberCount',
        kind:
          'count',
      },
      {
        label:
          'Privileged Assignments',
        field:
          'privilegedAssignmentCount',
        kind:
          'count',
      },
      {
        label:
          'Last Observed',
        field:
          'lastObservedAtUtc',
        sort:
          'lastseen',
        kind:
          'date',
      },
    ],
    'privileged-access': [
      {
        label:
          'User',
        field:
          'userDisplayName',
      },
      {
        label:
          'Role',
        field:
          'roleDisplayName',
        sort:
          'role',
      },
      {
        label:
          'State',
        field:
          'assignmentState',
        sort:
          'state',
        kind:
          'status',
      },
      {
        label:
          'Path',
        field:
          'assignmentPath',
        sort:
          'path',
        kind:
          'status',
      },
      {
        label:
          'PIM',
        field:
          'isPimAssignment',
        kind:
          'boolean',
      },
      {
        label:
          'Scope',
        field:
          'scopeDisplayName',
        sort:
          'scope',
      },
      {
        label:
          'Expiration',
        field:
          'expirationUtc',
        sort:
          'expiration',
        kind:
          'date',
      },
      {
        label:
          'Last Observed',
        field:
          'lastObservedAtUtc',
        sort:
          'lastseen',
        kind:
          'date',
      },
    ],
    'service-accounts': [
      {
        label:
          'Account',
        field:
          'displayName',
        sort:
          'name',
      },
      {
        label:
          'UPN',
        field:
          'userPrincipalName',
      },
      {
        label:
          'Detection',
        field:
          'detectionStatus',
        sort:
          'status',
        kind:
          'status',
      },
      {
        label:
          'Subtype',
        field:
          'subtype',
        sort:
          'subtype',
      },
      {
        label:
          'Privileged',
        field:
          'isPrivileged',
        kind:
          'boolean',
      },
      {
        label:
          'Signals',
        field:
          'candidateSignalCount',
        kind:
          'count',
      },
      {
        label:
          'Last Reviewed',
        field:
          'lastReviewedAtUtc',
        sort:
          'lastreviewed',
        kind:
          'date',
      },
      {
        label:
          'Next Review',
        field:
          'nextReviewAtUtc',
        sort:
          'nextreview',
        kind:
          'date',
      },
    ],
    software: [
      {
        label:
          'Software',
        field:
          'displayName',
        sort:
          'name',
      },
      {
        label:
          'Publisher',
        field:
          'publisher',
        sort:
          'publisher',
      },
      {
        label:
          'Governance',
        field:
          'governanceStatus',
        sort:
          'governance',
        kind:
          'status',
      },
      {
        label:
          'Versions',
        field:
          'versionCount',
        kind:
          'count',
      },
      {
        label:
          'Installations',
        field:
          'installationCount',
        kind:
          'count',
      },
      {
        label:
          'Devices',
        field:
          'deviceCount',
        kind:
          'count',
      },
      {
        label:
          'Pending Review',
        field:
          'pendingReviewCount',
        kind:
          'count',
      },
      {
        label:
          'Last Observed',
        field:
          'lastObservedAtUtc',
        sort:
          'lastseen',
        kind:
          'date',
      },
    ],
  }

const summaryMetrics:
  Readonly<
    Record<
      Exclude<
        ComplianceInventoryArea,
        'overview'
      >,
      readonly SummaryMetric[]
    >
  > = {
    users: [
      {
        label:
          'Total Users',
        field:
          'totalUsers',
      },
      {
        label:
          'Active',
        field:
          'activeUsers',
      },
      {
        label:
          'Guests',
        field:
          'guestUsers',
      },
      {
        label:
          'Inactive',
        field:
          'inactiveUsers',
      },
      {
        label:
          'Pending Review',
        field:
          'pendingReviewUsers',
      },
    ],
    devices: [
      {
        label:
          'Total Devices',
        field:
          'totalDevices',
      },
      {
        label:
          'CUI Devices',
        field:
          'cuiDevices',
      },
      {
        label:
          'Missing Defender',
        field:
          'missingDefenderDevices',
      },
      {
        label:
          'Missing Intune',
        field:
          'missingIntuneDevices',
      },
      {
        label:
          'Pending Review',
        field:
          'pendingReviewDevices',
      },
    ],
    groups: [
      {
        label:
          'Total Groups',
        field:
          'totalGroups',
      },
      {
        label:
          'Security Enabled',
        field:
          'securityEnabledGroups',
      },
      {
        label:
          'Dynamic',
        field:
          'dynamicGroups',
      },
      {
        label:
          'Role Assignable',
        field:
          'roleAssignableGroups',
      },
      {
        label:
          'Privileged',
        field:
          'privilegedGroups',
      },
    ],
    'privileged-access': [
      {
        label:
          'Privileged Users',
        field:
          'distinctPrivilegedUsers',
      },
      {
        label:
          'Assignments',
        field:
          'totalAssignments',
      },
      {
        label:
          'Active',
        field:
          'activeAssignments',
      },
      {
        label:
          'Eligible',
        field:
          'eligibleAssignments',
      },
      {
        label:
          'PIM',
        field:
          'pimAssignments',
      },
    ],
    'service-accounts': [
      {
        label:
          'Profiles',
        field:
          'totalProfiles',
      },
      {
        label:
          'Confirmed',
        field:
          'confirmedServiceAccounts',
      },
      {
        label:
          'Candidates',
        field:
          'candidateServiceAccounts',
      },
      {
        label:
          'Inactive',
        field:
          'inactiveProfiles',
      },
      {
        label:
          'Privileged',
        field:
          'privilegedServiceAccounts',
      },
    ],
    software: [
      {
        label:
          'Products',
        field:
          'totalProducts',
      },
      {
        label:
          'Review Required',
        field:
          'reviewRequiredProducts',
      },
      {
        label:
          'Authorized',
        field:
          'authorizedProducts',
      },
      {
        label:
          'Unauthorized',
        field:
          'unauthorizedProducts',
      },
      {
        label:
          'Installations',
        field:
          'totalInstallations',
      },
    ],
  }

function displayDate(
  value: unknown,
) {
  if (
    typeof value !==
      'string' ||
    !Number.isFinite(
      Date.parse(
        value,
      ),
    )
  ) {
    return '—'
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      dateStyle:
        'medium',
      timeStyle:
        'short',
    },
  ).format(
    new Date(
      value,
    ),
  )
}

function displayCount(
  value: unknown,
) {
  return typeof value ===
    'number'
    ? value.toLocaleString()
    : 'Restricted'
}

function cellValue(
  row: JsonObject,
  column: InventoryColumn,
): ReactNode {
  const value =
    row[
      column.field
    ]

  if (
    value ===
      null ||
    value ===
      undefined ||
    value ===
      ''
  ) {
    return '—'
  }

  if (
    column.kind ===
    'date'
  ) {
    return displayDate(
      value,
    )
  }

  if (
    column.kind ===
    'boolean'
  ) {
    return value ===
      true
      ? 'Yes'
      : value ===
          false
        ? 'No'
        : '—'
  }

  if (
    typeof value ===
    'number'
  ) {
    return value.toLocaleString()
  }

  if (
    typeof value ===
    'string'
  ) {
    if (
      column.kind ===
      'status'
    ) {
      return (
        <Chip
          size="small"
          variant="outlined"
          label={value}
        />
      )
    }

    return value
  }

  return '—'
}

function rowKey(
  row: JsonObject,
  index: number,
) {
  for (
    const key
    of [
      'id',
      'assignmentId',
      'profileId',
      'productId',
    ]
  ) {
    const value =
      row[
        key
      ]

    if (
      typeof value ===
      'string' &&
      value.length >
        0
    ) {
      return value
    }
  }

  return `inventory-row-${index}`
}

function MetricCard(
  props: {
    label: string
    value: ReactNode
    detail?: string
  },
) {
  return (
    <Card
      variant="outlined"
      sx={{
        minWidth:
          0,
        height:
          '100%',
      }}
    >
      <CardContent>
        <Typography
          variant="overline"
          color="text.secondary"
          sx={{
            fontWeight:
              700,
          }}
        >
          {props.label}
        </Typography>

        <Typography
          variant="h5"
          sx={{
            mt:
              0.5,
            fontWeight:
              800,
          }}
        >
          {props.value}
        </Typography>

        {props.detail && (
          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt:
                0.75,
            }}
          >
            {props.detail}
          </Typography>
        )}
      </CardContent>
    </Card>
  )
}

function LoadingInventory() {
  return (
    <Stack
      spacing={1.5}
      aria-label="Loading Asset Inventory"
    >
      <Skeleton
        variant="rounded"
        height={92}
      />

      <Skeleton
        variant="rounded"
        height={380}
      />
    </Stack>
  )
}

function OverviewSurface(
  props: {
    value:
      ComplianceOperationsInventoryOverviewResponse
  },
) {
  const {
    value,
  } =
    props

  const osDetail =
    value.devices
      ?.operatingSystems
      .map(
        item =>
          `${item.operatingSystem} (${item.deviceCount})`,
      )
      .join(
        ' · ',
      ) ||
    'No discovered operating systems'

  return (
    <Stack
      spacing={2}
    >
      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            sm:
              'repeat(2,minmax(0,1fr))',
            lg:
              'repeat(3,minmax(0,1fr))',
            xl:
              'repeat(5,minmax(0,1fr))',
          },
          gap:
            1.5,
        }}
      >
        <MetricCard
          label="Total Users"
          value={
            value.users
              ? value
                  .users
                  .totalUsers
                  .toLocaleString()
              : 'Restricted'
          }
          detail={
            value.users
              ? `${value.users.guestUsers.toLocaleString()} guest users`
              : undefined
          }
        />

        <MetricCard
          label="Privileged Users"
          value={
            value.privilegedUsers
              ? value
                  .privilegedUsers
                  .distinctPrivilegedUsers
                  .toLocaleString()
              : 'Restricted'
          }
          detail={
            value.privilegedUsers
              ? `${value.privilegedUsers.activeAssignments.toLocaleString()} active assignments`
              : undefined
          }
        />

        <MetricCard
          label="Devices"
          value={
            value.devices
              ? value
                  .devices
                  .totalDevices
                  .toLocaleString()
              : 'Restricted'
          }
          detail={
            value.devices
              ? osDetail
              : undefined
          }
        />

        <MetricCard
          label="Software"
          value={
            value.software
              ? value
                  .software
                  .totalProducts
                  .toLocaleString()
              : 'Restricted'
          }
          detail={
            value.software
              ? `${value.software.reviewRequiredProducts.toLocaleString()} awaiting governance review`
              : undefined
          }
        />

        <MetricCard
          label="Service Accounts"
          value={
            value.serviceAccounts
              ? value
                  .serviceAccounts
                  .confirmedServiceAccounts
                  .toLocaleString()
              : 'Restricted'
          }
          detail={
            value.serviceAccounts
              ? `${value.serviceAccounts.candidateServiceAccounts.toLocaleString()} candidates`
              : undefined
          }
        />
      </Box>

      <Typography
        variant="caption"
        color="text.secondary"
      >
        Current as of: {
          value.currentAsOfUtc
            ? displayDate(
                value.currentAsOfUtc,
              )
            : 'Not available'
        }
      </Typography>
    </Stack>
  )
}

function SummarySurface(
  props: {
    area:
      Exclude<
        ComplianceInventoryArea,
        'overview'
      >
    response:
      ComplianceOperationsInventoryListResponse
  },
) {
  return (
    <Box
      sx={{
        display:
          'grid',
        gridTemplateColumns: {
          xs:
            'repeat(2,minmax(0,1fr))',
          md:
            'repeat(3,minmax(0,1fr))',
          xl:
            'repeat(5,minmax(0,1fr))',
        },
        gap:
          1.25,
      }}
    >
      {summaryMetrics[
        props.area
      ].map(
        metric => (
          <MetricCard
            key={
              metric.field
            }
            label={
              metric.label
            }
            value={
              displayCount(
                props
                  .response
                  .summary[
                    metric.field
                  ],
              )
            }
          />
        ),
      )}
    </Box>
  )
}

function SortableHeader(
  props: {
    column:
      InventoryColumn
    state:
      ComplianceInventoryQueryState
    onSort:
      (
        field: string,
      ) => void
  },
) {
  const {
    column,
    state,
  } =
    props

  if (
    !column.sort
  ) {
    return (
      <TableCell
        sx={{
          fontWeight:
            700,
          whiteSpace:
            'nowrap',
        }}
      >
        {column.label}
      </TableCell>
    )
  }

  const active =
    state.sort ===
    column.sort

  return (
    <TableCell
      sortDirection={
        active
          ? state.direction
          : false
      }
      sx={{
        fontWeight:
          700,
        whiteSpace:
          'nowrap',
      }}
    >
      <TableSortLabel
        active={active}
        direction={
          active
            ? state.direction
            : 'asc'
        }
        onClick={() =>
          props.onSort(
            column.sort!,
          )
        }
      >
        {column.label}
      </TableSortLabel>
    </TableCell>
  )
}

function ListSurface(
  props: {
    area:
      Exclude<
        ComplianceInventoryArea,
        'overview'
      >
    state:
      ComplianceInventoryQueryState
    response:
      ComplianceOperationsInventoryListResponse
    onSort:
      (
        field: string,
      ) => void
    onPage:
      (
        page: number,
      ) => void
    onPageSize:
      (
        pageSize: number,
      ) => void
    onOpenRecord:
      (
        row: JsonObject,
      ) => void
  },
) {
  const areaColumns =
    columns[
      props.area
    ]

  return (
    <Paper
      variant="outlined"
      sx={{
        overflow:
          'hidden',
      }}
    >
      <TableContainer
        sx={{
          overflowX:
            'auto',
        }}
      >
        <Table
          stickyHeader
          size="small"
          aria-label={`${complianceInventoryAreaDefinition(
            props.area,
          ).label} inventory`}
          sx={{
            minWidth:
              980,
          }}
        >
          <TableHead>
            <TableRow>
              {areaColumns.map(
                column => (
                  <SortableHeader
                    key={
                      column.field
                    }
                    column={
                      column
                    }
                    state={
                      props.state
                    }
                    onSort={
                      props.onSort
                    }
                  />
                ),
              )}
            </TableRow>
          </TableHead>

          <TableBody>
            {props
              .response
              .items
              .map(
                (
                  row,
                  index,
                ) => (
                  <TableRow
                    hover={Boolean(
                      complianceInventoryRecordId(
                        props.area,
                        row,
                      ),
                    )}
                    key={
                      rowKey(
                        row,
                        index,
                      )
                    }
                    role={
                      complianceInventoryRecordId(
                        props.area,
                        row,
                      )
                        ? 'link'
                        : undefined
                    }
                    tabIndex={
                      complianceInventoryRecordId(
                        props.area,
                        row,
                      )
                        ? 0
                        : undefined
                    }
                    onClick={
                      complianceInventoryRecordId(
                        props.area,
                        row,
                      )
                        ? () =>
                            props.onOpenRecord(
                              row,
                            )
                        : undefined
                    }
                    onKeyDown={
                      event => {
                        if (
                          (
                            event.key ===
                              'Enter' ||
                            event.key ===
                              ' '
                          ) &&
                          complianceInventoryRecordId(
                            props.area,
                            row,
                          )
                        ) {
                          event.preventDefault()
                          props.onOpenRecord(
                            row,
                          )
                        }
                      }
                    }
                    sx={{
                      cursor:
                        complianceInventoryRecordId(
                          props.area,
                          row,
                        )
                          ? 'pointer'
                          : 'default',
                    }}
                  >
                    {areaColumns.map(
                      column => (
                        <TableCell
                          key={
                            column.field
                          }
                          sx={{
                            whiteSpace:
                              column.kind ===
                                'text'
                                ? 'normal'
                                : 'nowrap',
                          }}
                        >
                          {
                            cellValue(
                              row,
                              column,
                            )
                          }
                        </TableCell>
                      ),
                    )}
                  </TableRow>
                ),
              )}

            {props
              .response
              .items
              .length ===
              0 && (
              <TableRow>
                <TableCell
                  colSpan={
                    areaColumns.length
                  }
                  align="center"
                  sx={{
                    py:
                      6,
                  }}
                >
                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    No inventory records match the current filters.
                  </Typography>
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>

      <TablePagination
        component="div"
        count={
          props
            .response
            .totalCount
        }
        page={
          Math.max(
            0,
            props.state.page -
              1,
          )
        }
        rowsPerPage={
          props.state.pageSize
        }
        rowsPerPageOptions={[
          10,
          25,
          50,
          100,
        ]}
        onPageChange={
          (
            _,
            page,
          ) =>
            props.onPage(
              page +
                1,
            )
        }
        onRowsPerPageChange={
          event =>
            props.onPageSize(
              Number.parseInt(
                event
                  .target
                  .value,
                10,
              ),
            )
        }
      />
    </Paper>
  )
}

export default function
  ComplianceOperationsInventoryWorkspacePage() {
  const { refreshVersion: workspaceRefreshVersion, refresh: refreshWorkspaceStatus } = useComplianceWorkspace()
  const navigate =
    useNavigate()

  const [
    searchParams,
    setSearchParams,
  ] =
    useSearchParams()

  const {
    context,
    workspaceSessionKey,
  } =
    useArtySession()

  const contextRef =
    useRef(
      context,
    )

  const workspaceSessionKeyRef =
    useRef(
      workspaceSessionKey,
    )

  useEffect(
    () => {
      contextRef.current =
        context

      workspaceSessionKeyRef.current =
        workspaceSessionKey
    },
    [
      context,
      workspaceSessionKey,
    ],
  )

  const readScope =
    useCallback(
      () =>
        complianceOperationsRequestScope(
          contextRef.current,
          workspaceSessionKeyRef.current,
        ),
      [],
    )

  const activeScope =
    useMemo(
      () =>
        complianceOperationsRequestScope(
          context,
          workspaceSessionKey,
        ),
      [
        context,
        workspaceSessionKey,
      ],
    )

  const activeScopeKey =
    activeScope
      ? complianceScopeKey(
          activeScope,
        )
      : null

  const queryState =
    useMemo(
      () =>
        parseComplianceInventoryQueryState(
          searchParams,
        ),
      [
        searchParams,
      ],
    )

  const definition =
    complianceInventoryAreaDefinition(
      queryState.area,
    )

  const visibleAreas =
    useMemo(
      () =>
        activeScope
          ? complianceInventoryAreaDefinitions.filter(
              area =>
                complianceInventoryAreaVisible(
                  activeScope.permissions,
                  area.key,
                ),
            )
          : [],
      [
        activeScope,
      ],
    )

  const areaAuthorized =
    Boolean(
      activeScope &&
      complianceInventoryAreaVisible(
        activeScope.permissions,
        queryState.area,
      ),
    )

  const [
    refreshVersion,
    setRefreshVersion,
  ] =
    useState(
      0,
    )

  const queryKey =
    serializeComplianceInventoryQueryState(
      queryState,
    ).toString()

  const requestKey =
    activeScopeKey &&
    areaAuthorized
      ? [
          activeScopeKey,
          queryKey,
          refreshVersion,
          workspaceRefreshVersion,
        ].join(
          '|',
        )
      : null

  const [
    resultState,
    setResultState,
  ] =
    useState<{
      key: string
      value: ComplianceOperationsInventoryResult
    } | null>(
      null,
    )

  const [
    errorState,
    setErrorState,
  ] =
    useState<{
      key: string
      message: string
    } | null>(
      null,
    )

  const [
    completedKey,
    setCompletedKey,
  ] =
    useState<string | null>(
      null,
    )

  const result =
    resultState?.key ===
      requestKey
      ? resultState.value
      : null

  const error =
    errorState?.key ===
      requestKey
      ? errorState.message
      : null

  const loading =
    Boolean(
      requestKey &&
      completedKey !==
        requestKey,
    )

  useEffect(
    () => {
      if (
        !requestKey
      ) {
        return
      }

      const controller =
        new AbortController()

      let active =
        true

      void getComplianceOperationsInventory(
        readScope,
        queryState,
        controller.signal,
      )
        .then(
          value => {
            if (
              active &&
              !controller.signal.aborted
            ) {
              setResultState({
                key:
                  requestKey,
                value,
              })

              setErrorState(
                null,
              )

              setCompletedKey(
                requestKey,
              )
            }
          },
        )
        .catch(
          caught => {
            if (
              active &&
              !controller.signal.aborted
            ) {
              setErrorState({
                key:
                  requestKey,
                message:
                  caught instanceof
                    Error
                    ? caught.message
                    : 'Asset Inventory could not be loaded.',
              })

              setCompletedKey(
                requestKey,
              )
            }
          },
        )

      return () => {
        active =
          false

        controller.abort()
      }
    },
    [
      queryKey,
      queryState,
      readScope,
      requestKey,
      refreshVersion,
    ],
  )

  const commitState =
    (
      state:
        ComplianceInventoryQueryState,
    ) => {
      setSearchParams(
        serializeComplianceInventoryQueryState(
          state,
        ),
      )
    }

  const changeArea =
    (
      area:
        ComplianceInventoryArea,
    ) => {
      commitState(
        defaultComplianceInventoryQueryState(
          area,
        ),
      )
    }

  const patchState =
    (
      patch:
        Partial<
          ComplianceInventoryQueryState
        >,
    ) => {
      commitState({
        ...queryState,
        ...patch,
      })
    }

  const submitSearch =
    (
      event:
        FormEvent<HTMLFormElement>,
    ) => {
      event.preventDefault()

      const form =
        new FormData(
          event.currentTarget,
        )

      patchState({
        search:
          String(
            form.get(
              'inventory-search',
            ) ??
            '',
          ).trim(),
        page:
          1,
      })
    }

  const changeSort =
    (
      field: string,
    ) => {
      patchState({
        sort:
          field,
        direction:
          queryState.sort ===
            field &&
          queryState.direction ===
            'asc'
            ? 'desc'
            : 'asc',
        page:
          1,
      })
    }

  const listArea =
    queryState.area ===
      'overview'
      ? null
      : queryState.area

  const listResult =
    result?.kind ===
      'list'
      ? result.data
      : null

  const overviewResult =
    result?.kind ===
      'overview'
      ? result.data
      : null

  return (
    <Box
      sx={{
        width:
          '100%',
        maxWidth:
          1900,
        mx:
          'auto',
        px: {
          xs:
            1.5,
          sm:
            2,
          lg:
            3,
          xl:
            4,
        },
        py: {
          xs:
            2,
          md:
            3,
        },
      }}
    >
      <Stack
        spacing={2}
      >
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={1.5}
          sx={{
            alignItems: {
              xs:
                'flex-start',
              md:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <Box>
            <Typography
              variant="h4"
              component="h1"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Asset Inventory
            </Typography>

            <Typography
              variant="body1"
              color="text.secondary"
              sx={{
                mt:
                  0.5,
              }}
            >
              Canonical users, devices, groups, privileged access, service accounts, and software for the active Compliance Operations target.
            </Typography>
          </Box>

          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
            }}
          >
            <Button
              variant="outlined"
              onClick={() =>
                navigate(
                  '/compliance',
                )
              }
            >
              Compliance Overview
            </Button>

            <ArtyActionButton
              intent="refresh"
              tooltip="Reload persisted Arty inventory without contacting external sources."
              onClick={() => {
                setRefreshVersion(value => value + 1)
                refreshWorkspaceStatus()
              }}
              disabled={!requestKey}
              loading={loading}
            >
              Refresh
            </ArtyActionButton>
          </Stack>
        </Stack>

        {context
          ?.targetOrganizationName && (
          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
            }}
          >
            <Chip
              label={
                context
                  .targetOrganizationName
              }
              variant="outlined"
            />

            {activeScope && (
              <Chip
                label={
                  activeScope
                    .target
                    .kind ===
                    'ProviderSelf'
                    ? 'Provider self'
                    : (
                        context
                          .accessPath ===
                          'ProviderDelegated'
                          ? 'Provider delegated'
                          : 'Organization'
                      )
                }
                color="primary"
                variant="outlined"
              />
            )}
          </Stack>
        )}

        <Paper
          component="nav"
          variant="outlined"
          aria-label="Asset Inventory views"
          sx={{
            position:
              'sticky',
            top:
              72,
            zIndex:
              5,
            px:
              1,
            py:
              1,
            bgcolor:
              'background.paper',
            overflowX:
              'auto',
          }}
        >
          <Stack
            direction="row"
            spacing={0.5}
            sx={{
              minWidth:
                'max-content',
            }}
          >
            {visibleAreas.map(
              area => (
                <Button
                  key={
                    area.key
                  }
                  variant={
                    queryState.area ===
                      area.key
                      ? 'contained'
                      : 'text'
                  }
                  onClick={() =>
                    changeArea(
                      area.key,
                    )
                  }
                  sx={{
                    minHeight:
                      40,
                  }}
                >
                  {area.label}
                </Button>
              ),
            )}
          </Stack>
        </Paper>

        {!activeScopeKey && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Asset Inventory is unavailable for the current workspace access path.
          </Alert>
        )}

        {activeScopeKey &&
          !areaAuthorized && (
          <Alert
            severity="info"
            variant="outlined"
          >
            The current security context does not include {definition.label} inventory access.
          </Alert>
        )}

        {error && (
          <Alert
            severity="error"
            variant="outlined"
          >
            {error}
          </Alert>
        )}

        {queryState.area !==
          'overview' &&
          areaAuthorized && (
          <Paper
            component="form"
            variant="outlined"
            onSubmit={
              submitSearch
            }
            sx={{
              p:
                1.5,
            }}
          >
            <Stack
              direction={{
                xs:
                  'column',
                md:
                  'row',
              }}
              spacing={1.25}
              sx={{
                alignItems: {
                  xs:
                    'stretch',
                  md:
                    'center',
                },
              }}
            >
              <TextField
                key={
                  `${queryState.area}-${queryState.search}`
                }
                name="inventory-search"
                label={`Search ${definition.label}`}
                defaultValue={
                  queryState.search
                }
                size="small"
                slotProps={{
                  htmlInput: {
                    maxLength:
                      200,
                  },
                }}
                sx={{
                  flex:
                    1,
                  minWidth: {
                    md:
                      280,
                  },
                }}
              />

              <Button
                type="submit"
                variant="outlined"
              >
                Search
              </Button>

              <FormControlLabel
                control={
                  <Checkbox
                    checked={
                      queryState.pendingReviewOnly
                    }
                    onChange={
                      event =>
                        patchState({
                          pendingReviewOnly:
                            event
                              .target
                              .checked,
                          page:
                            1,
                        })
                    }
                  />
                }
                label="Pending review only"
              />

              {definition.focusFilter && (
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={
                        queryState.focusOnly
                      }
                      onChange={
                        event =>
                          patchState({
                            focusOnly:
                              event
                                .target
                                .checked,
                            page:
                              1,
                          })
                      }
                    />
                  }
                  label={
                    definition
                      .focusFilter
                      .label
                  }
                />
              )}
            </Stack>
          </Paper>
        )}

        {loading && (
          <LoadingInventory />
        )}

        {overviewResult && (
          <OverviewSurface
            value={
              overviewResult
            }
          />
        )}

        {listArea &&
          listResult && (
          <Stack
            spacing={1.5}
          >
            <SummarySurface
              area={
                listArea
              }
              response={
                listResult
              }
            />

            <Typography
              variant="body2"
              color="text.secondary"
            >
              Showing {
                listResult.items.length.toLocaleString()
              } of {
                listResult.totalCount.toLocaleString()
              } matching records.
            </Typography>

            <ListSurface
              area={
                listArea
              }
              state={
                queryState
              }
              response={
                listResult
              }
              onOpenRecord={
                row => {
                  const recordId =
                    complianceInventoryRecordId(
                      listArea,
                      row,
                    )

                  if (!recordId) {
                    return
                  }

                  navigate(
                    buildComplianceInventoryDetailPath(
                      listArea,
                      recordId,
                      serializeComplianceInventoryQueryState(
                        queryState,
                      ).toString(),
                    ),
                  )
                }
              }
              onSort={
                changeSort
              }
              onPage={
                page =>
                  patchState({
                    page,
                  })
              }
              onPageSize={
                pageSize =>
                  patchState({
                    page:
                      1,
                    pageSize,
                  })
              }
            />
          </Stack>
        )}
      </Stack>
    </Box>
  )
}
