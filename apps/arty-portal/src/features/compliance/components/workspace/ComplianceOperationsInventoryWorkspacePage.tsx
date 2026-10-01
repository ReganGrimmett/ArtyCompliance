import AdminPanelSettingsRoundedIcon from '@mui/icons-material/AdminPanelSettingsRounded'
import AppsRoundedIcon from '@mui/icons-material/AppsRounded'
import DevicesRoundedIcon from '@mui/icons-material/DevicesRounded'
import GroupsRoundedIcon from '@mui/icons-material/GroupsRounded'
import KeyRoundedIcon from '@mui/icons-material/KeyRounded'
import PeopleRoundedIcon from '@mui/icons-material/PeopleRounded'
import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
import { complianceOperationsPermissions as P } from '../../security/complianceOperationsPermissions'
import ComplianceOperationsUsersInventorySurface from './ComplianceOperationsUsersInventorySurface'
import ComplianceOperationsDevicesInventorySurface from './ComplianceOperationsDevicesInventorySurface'

import ComplianceOperationsGroupsInventorySurface from './ComplianceOperationsGroupsInventorySurface'
import ComplianceOperationsPrivilegedAccessInventorySurface from './ComplianceOperationsPrivilegedAccessInventorySurface'
import ComplianceOperationsServiceAccountsInventorySurface from './ComplianceOperationsServiceAccountsInventorySurface'
import ComplianceOperationsSoftwareInventorySurface from './ComplianceOperationsSoftwareInventorySurface'
import ComplianceOperationsInventoryMetricCard from './ComplianceOperationsInventoryMetricCard'
import ComplianceOperationsInventoryAreaChrome from './ComplianceOperationsInventoryAreaChrome'
import ComplianceOperationsInventoryFilterBar from './ComplianceOperationsInventoryFilterBar'
import ComplianceOperationsRemainingInventorySurface from './ComplianceOperationsRemainingInventorySurface'
import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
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
  complianceInventoryAreaDescriptions,
  complianceInventorySearchPlaceholders,
  complianceInventorySourceLabels,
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
  isComplianceInventoryDetailArea,
} from '../../models/complianceOperationsInventoryDetailModel'

import {
  complianceInventoryClassificationLabel,
  complianceInventoryStatusPresentation,
} from '../../models/complianceOperationsInventoryPresentationModel'
import {
  getComplianceOperationsInventory,
  type ComplianceOperationsInventoryListResponse,
  type ComplianceOperationsInventoryMetricTrend,
  type ComplianceOperationsInventoryOverviewResponse,
  type ComplianceOperationsInventoryResult,
} from '../../../../services/api/complianceOperationsInventory'

type JsonObject =
  Record<string, unknown>

type RemainingInventoryArea =
  Exclude<
    ComplianceInventoryArea,
    'overview' | 'users'
  >

function isComplianceRemainingInventoryArea(
  value: ComplianceInventoryArea,
): value is RemainingInventoryArea {
  return (
    value ===
      'devices' ||
    value ===
      'groups' ||
    value ===
      'privileged-access' ||
    value ===
      'service-accounts' ||
    value ===
      'software'
  )
}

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
          'Group',
        field:
          'groupDisplayName',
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
  onOpenPrivilegedRoles?:
    () => void,
): ReactNode {
  const value =
    row[
      column.field
    ]

  if (
    column.field ===
    'privilegedRoleCount'
  ) {
    if (
      typeof value !==
        'number' ||
      !Number.isFinite(
        value,
      ) ||
      value <
        0
    ) {
      return (
        <Typography
          component="span"
          variant="body2"
          color="text.secondary"
        >
          Not available
        </Typography>
      )
    }

    if (
      value ===
      0
    ) {
      return (
        <Typography
          component="span"
          variant="body2"
          color="text.secondary"
        >
          N/A
        </Typography>
      )
    }

    if (!onOpenPrivilegedRoles) {
      return value.toLocaleString()
    }

    return (
      <Button
        size="small"
        variant="text"
        onClick={
          event => {
            event.stopPropagation()
            onOpenPrivilegedRoles()
          }
        }
        onKeyDown={
          event =>
            event.stopPropagation()
        }
        aria-label={`${value.toLocaleString()} privileged roles; open Privileged Access`}
        sx={{
          minWidth:
            0,
          px:
            0,
          fontWeight:
            700,
          textTransform:
            'none',
        }}
      >
        {
          value.toLocaleString()
        }
      </Button>
    )
  }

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
      column.field ===
      'classificationKey'
    ) {
      const label =
        complianceInventoryClassificationLabel(
          value,
        )

      return (
        <Chip
          size="small"
          variant="outlined"
          label={
            label
          }
          aria-label={`Classification: ${label}`}
        />
      )
    }

    if (
      column.kind ===
      'status'
    ) {
      const presentation =
        complianceInventoryStatusPresentation(
          value,
        )

      return (
        <Chip
          size="small"
          variant="outlined"
          color={
            presentation.tone
          }
          label={
            presentation.label
          }
          aria-label={`${column.label}: ${presentation.label}`}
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

const dashboardPalette = [
  '#2e7d32',
  '#1976d2',
  '#7b1fa2',
  '#d32f2f',
  '#00897b',
  '#3f51b5',
] as const

function trendLabel(
  trend:
    ComplianceOperationsInventoryMetricTrend
    | null,
) {
  if (
    !trend ||
    trend.absoluteDelta ===
      null
  ) {
    return 'Baseline pending'
  }

  const delta =
    trend.absoluteDelta

  const deltaPrefix =
    delta >
      0
      ? '+'
      : ''

  const percentage =
    trend.percentageDelta

  const percentageText =
    percentage ===
      null
      ? ''
      : ` (${
          percentage >
          0
            ? '+'
            : ''
        }${percentage.toLocaleString()}%)`

  return `${deltaPrefix}${delta.toLocaleString()}${percentageText}`
}

function TrendChip(
  props: {
    trend:
      ComplianceOperationsInventoryMetricTrend
      | null
  },
) {
  const delta =
    props.trend
      ?.absoluteDelta

  const color:
    | 'default'
    | 'success'
    | 'error' =
    delta ===
      null ||
    delta ===
      undefined ||
    delta ===
      0
      ? 'default'
      : delta >
          0
        ? 'success'
        : 'error'

  return (
    <Stack
      direction="row"
      spacing={0.75}
      useFlexGap
      sx={{
        flexWrap:
          'wrap',
        alignItems:
          'center',
      }}
    >
      <Chip
        size="small"
        variant="outlined"
        color={color}
        label={
          trendLabel(
            props.trend,
          )
        }
        sx={{
          height:
            24,
          fontWeight:
            700,
        }}
      />

      <Typography
        variant="caption"
        color="text.secondary"
      >
        vs. last 30 days
      </Typography>
    </Stack>
  )
}

function OverviewMetricCard(
  props: {
    area:
      Exclude<
        ComplianceInventoryArea,
        'overview'
      >
    label: string
    value:
      number
      | null
    detail?: string
    trend:
      ComplianceOperationsInventoryMetricTrend
      | null
    icon: ReactNode
    accent: string
    onOpenArea:
      (
        area:
          Exclude<
            ComplianceInventoryArea,
            'overview'
          >,
      ) => void
  },
) {
  return (
    <ComplianceOperationsInventoryMetricCard
      ariaLabel={
        `Open ${props.label} inventory`
      }
      label={
        props.label
      }
      value={
        props.value
      }
      detail={
        props.detail ??
        (
          props.value ===
            null
            ? 'Additional details require inventory permission.'
            : 'No additional inventory detail.'
        )
      }
      indicator={
        <TrendChip
          trend={
            props.trend
          }
        />
      }
      icon={
        props.icon
      }
      accent={
        props.accent
      }
      onClick={() =>
        props.onOpenArea(
          props.area,
        )
      }
    />
  )
}
function distributionGradient(
  items:
    ComplianceOperationsInventoryOverviewResponse[
      'dashboard'
    ][
      'distribution'
    ],
) {
  const total =
    items.reduce(
      (
        sum,
        item,
      ) =>
        sum +
        item.count,
      0,
    )

  if (
    total <=
    0
  ) {
    return null
  }

  let consumed =
    0

  const stops =
    items.map(
      (
        item,
        index,
      ) => {
        const start =
          (
            consumed /
            total
          ) *
          100

        consumed +=
          item.count

        const end =
          (
            consumed /
            total
          ) *
          100

        const color =
          dashboardPalette[
            index %
            dashboardPalette.length
          ]

        return `${color} ${start}% ${end}%`
      },
    )

  return `conic-gradient(${stops.join(', ')})`
}

function changeSeriesPoints(
  values:
    ComplianceOperationsInventoryOverviewResponse[
      'dashboard'
    ][
      'changesLast30Days'
    ],
) {
  if (
    values.length ===
    0
  ) {
    return ''
  }

  const width =
    600

  const height =
    170

  const horizontalPadding =
    14

  const verticalPadding =
    16

  const maximum =
    Math.max(
      1,
      ...values.map(
        value =>
          value.changeCount,
      ),
    )

  return values
    .map(
      (
        value,
        index,
      ) => {
        const x =
          values.length ===
          1
            ? width /
              2
            : horizontalPadding +
              (
                index /
                (
                  values.length -
                  1
                )
              ) *
                (
                  width -
                  (
                    horizontalPadding *
                    2
                  )
                )

        const y =
          height -
          verticalPadding -
          (
            value.changeCount /
            maximum
          ) *
            (
              height -
              (
                verticalPadding *
                2
              )
            )

        return `${x.toFixed(1)},${y.toFixed(1)}`
      },
    )
    .join(
      ' ',
    )
}

function shortDate(
  value: string,
) {
  return new Intl.DateTimeFormat(
    undefined,
    {
      month:
        'short',
      day:
        'numeric',
    },
  ).format(
    new Date(
      value,
    ),
  )
}

function DashboardPanel(
  props: {
    title: string
    subtitle?: string
    action?: ReactNode
    children: ReactNode
  },
) {
  return (
    <Paper
      variant="outlined"
      sx={{
        minWidth:
          0,
        height:
          '100%',
        borderRadius:
          2.5,
        overflow:
          'hidden',
      }}
    >
      <Stack
        direction={{
          xs:
            'column',
          sm:
            'row',
        }}
        spacing={1}
        sx={{
          px:
            2,
          py:
            1.75,
          borderBottom:
            '1px solid',
          borderColor:
            'divider',
          alignItems: {
            sm:
              'center',
          },
          justifyContent:
            'space-between',
        }}
      >
        <Box>
          <Typography
            variant="subtitle1"
            sx={{
              fontWeight:
                800,
            }}
          >
            {props.title}
          </Typography>

          {props.subtitle && (
            <Typography
              variant="caption"
              color="text.secondary"
            >
              {props.subtitle}
            </Typography>
          )}
        </Box>

        {props.action}
      </Stack>

      <Box
        sx={{
          p:
            2,
          minWidth:
            0,
        }}
      >
        {props.children}
      </Box>
    </Paper>
  )
}

function AssetDistributionPanel(
  props: {
    value:
      ComplianceOperationsInventoryOverviewResponse
  },
) {
  const items =
    props.value
      .dashboard
      .distribution

  const total =
    items.reduce(
      (
        sum,
        item,
      ) =>
        sum +
        item.count,
      0,
    )

  const gradient =
    distributionGradient(
      items,
    )

  return (
    <DashboardPanel
      title="Asset Distribution"
      subtitle="Current authorized inventory by category"
    >
      {
        items.length ===
          0
          ? (
            <Typography
              variant="body2"
              color="text.secondary"
            >
              No authorized inventory categories are available.
            </Typography>
          )
          : (
            <Stack
              direction={{
                xs:
                  'column',
                sm:
                  'row',
              }}
              spacing={2.5}
              sx={{
                alignItems:
                  'center',
              }}
            >
              <Box
                role="img"
                aria-label="Asset distribution donut chart"
                sx={{
                  width:
                    168,
                  height:
                    168,
                  borderRadius:
                    '50%',
                  flexShrink:
                    0,
                  display:
                    'grid',
                  placeItems:
                    'center',
                  background:
                    gradient ??
                    'action.hover',
                }}
              >
                <Box
                  sx={{
                    width:
                      104,
                    height:
                      104,
                    borderRadius:
                      '50%',
                    bgcolor:
                      'background.paper',
                    display:
                      'grid',
                    placeItems:
                      'center',
                    textAlign:
                      'center',
                    boxShadow:
                      'inset 0 0 0 1px rgba(0,0,0,0.06)',
                  }}
                >
                  <Box>
                    <Typography
                      variant="h5"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      {total.toLocaleString()}
                    </Typography>

                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      assets
                    </Typography>
                  </Box>
                </Box>
              </Box>

              <Box
                sx={{
                  width:
                    '100%',
                  display:
                    'grid',
                  gridTemplateColumns: {
                    xs:
                      '1fr',
                    sm:
                      'repeat(2,minmax(0,1fr))',
                  },
                  gap:
                    1,
                }}
              >
                {items.map(
                  (
                    item,
                    index,
                  ) => (
                    <Stack
                      key={
                        item.categoryKey
                      }
                      direction="row"
                      spacing={1}
                      sx={{
                        minWidth:
                          0,
                        alignItems:
                          'center',
                      }}
                    >
                      <Box
                        sx={{
                          width:
                            10,
                          height:
                            10,
                          borderRadius:
                            '50%',
                          bgcolor:
                            dashboardPalette[
                              index %
                              dashboardPalette.length
                            ],
                          flexShrink:
                            0,
                        }}
                      />

                      <Typography
                        variant="body2"
                        sx={{
                          flex:
                            1,
                          minWidth:
                            0,
                        }}
                      >
                        {item.displayName}
                      </Typography>

                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            800,
                          fontVariantNumeric:
                            'tabular-nums',
                        }}
                      >
                        {item.count.toLocaleString()}
                      </Typography>
                    </Stack>
                  ),
                )}
              </Box>
            </Stack>
          )
      }
    </DashboardPanel>
  )
}

function AssetChangesPanel(
  props: {
    value:
      ComplianceOperationsInventoryOverviewResponse
  },
) {
  if (
    props.value
      .changeReviews ===
    null
  ) {
    return (
      <DashboardPanel
        title="Asset Changes (Last 30 Days)"
        subtitle="Canonical detected inventory changes"
      >
        <Typography
          variant="body2"
          color="text.secondary"
        >
          Change Review permission is required to view inventory change analytics.
        </Typography>
      </DashboardPanel>
    )
  }

  const values =
    props.value
      .dashboard
      .changesLast30Days

  const total =
    values.reduce(
      (
        sum,
        value,
      ) =>
        sum +
        value.changeCount,
      0,
    )

  const points =
    changeSeriesPoints(
      values,
    )

  return (
    <DashboardPanel
      title="Asset Changes (Last 30 Days)"
      subtitle={`${total.toLocaleString()} detected changes`}
    >
      {
        values.length ===
          0
          ? (
            <Typography
              variant="body2"
              color="text.secondary"
            >
              No change history is available for this period.
            </Typography>
          )
          : (
            <Stack
              spacing={1}
            >
              <svg
                viewBox="0 0 600 170"
                role="img"
                aria-label="Asset changes over the last 30 days line chart"
                style={{
                  width:
                    '100%',
                  height:
                    190,
                  display:
                    'block',
                }}
              >
                <line
                  x1="14"
                  y1="154"
                  x2="586"
                  y2="154"
                  stroke="rgba(0,0,0,0.14)"
                  strokeWidth="1"
                />

                <line
                  x1="14"
                  y1="16"
                  x2="14"
                  y2="154"
                  stroke="rgba(0,0,0,0.10)"
                  strokeWidth="1"
                />

                <polyline
                  points={points}
                  fill="none"
                  stroke="#1976d2"
                  strokeWidth="3"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              </svg>

              <Stack
                direction="row"
                sx={{
                  justifyContent:
                    'space-between',
                }}
              >
                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  {shortDate(
                    values[0]!.dateUtc,
                  )}
                </Typography>

                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  {shortDate(
                    values[
                      values.length -
                      1
                    ]!.dateUtc,
                  )}
                </Typography>
              </Stack>
            </Stack>
          )
      }
    </DashboardPanel>
  )
}

function TopSoftwarePanel(
  props: {
    value:
      ComplianceOperationsInventoryOverviewResponse
    onOpenArea:
      (
        area:
          Exclude<
            ComplianceInventoryArea,
            'overview'
          >,
      ) => void
  },
) {
  const rows =
    props.value
      .dashboard
      .topSoftware

  return (
    <DashboardPanel
      title="Top Software by Installations"
      subtitle="Current canonical software installation inventory"
      action={
        props.value.software
          ? (
            <Button
              size="small"
              onClick={() =>
                props.onOpenArea(
                  'software',
                )
              }
            >
              View all
            </Button>
          )
          : undefined
      }
    >
      {
        props.value.software ===
          null
          ? (
            <Typography
              variant="body2"
              color="text.secondary"
            >
              Software inventory permission is required.
            </Typography>
          )
          : rows.length ===
              0
            ? (
              <Typography
                variant="body2"
                color="text.secondary"
              >
                No software installations are currently available.
              </Typography>
            )
            : (
              <TableContainer
                sx={{
                  overflowX:
                    'auto',
                }}
              >
                <Table
                  size="small"
                  aria-label="Top software by installations"
                >
                  <TableHead>
                    <TableRow>
                      <TableCell>
                        Software
                      </TableCell>
                      <TableCell>
                        Governance
                      </TableCell>
                      <TableCell
                        align="right"
                      >
                        Installations
                      </TableCell>
                      <TableCell
                        align="right"
                      >
                        Devices
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {rows.map(
                      row => (
                        <TableRow
                          key={
                            row.productId
                          }
                          hover
                        >
                          <TableCell>
                            <Stack
                              spacing={0.25}
                            >
                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                {row.displayName}
                              </Typography>

                              {row.publisher && (
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {row.publisher}
                                </Typography>
                              )}
                            </Stack>
                          </TableCell>

                          <TableCell>
                            <Chip
                              size="small"
                              variant="outlined"
                              label={
                                row.governanceStatus
                              }
                            />
                          </TableCell>

                          <TableCell
                            align="right"
                          >
                            {row.installationCount.toLocaleString()}
                          </TableCell>

                          <TableCell
                            align="right"
                          >
                            {
                              row.deviceCount ===
                                null
                                ? 'Restricted'
                                : row.deviceCount.toLocaleString()
                            }
                          </TableCell>
                        </TableRow>
                      ),
                    )}
                  </TableBody>
                </Table>
              </TableContainer>
            )
      }
    </DashboardPanel>
  )
}

function RecentInventoryActivityPanel(
  props: {
    value:
      ComplianceOperationsInventoryOverviewResponse
  },
) {
  const rows =
    props.value
      .dashboard
      .recentActivity

  return (
    <DashboardPanel
      title="Recent Inventory Activity"
      subtitle="Latest authorized Change Review activity"
    >
      {
        props.value
          .changeReviews ===
          null
          ? (
            <Typography
              variant="body2"
              color="text.secondary"
            >
              Change Review permission is required to view recent inventory activity.
            </Typography>
          )
          : rows.length ===
              0
            ? (
              <Typography
                variant="body2"
                color="text.secondary"
              >
                No recent inventory activity is available.
              </Typography>
            )
            : (
              <TableContainer
                sx={{
                  overflowX:
                    'auto',
                }}
              >
                <Table
                  size="small"
                  aria-label="Recent inventory activity"
                >
                  <TableHead>
                    <TableRow>
                      <TableCell>
                        Change
                      </TableCell>
                      <TableCell>
                        Category
                      </TableCell>
                      <TableCell>
                        Type
                      </TableCell>
                      <TableCell>
                        Status
                      </TableCell>
                      <TableCell
                        align="right"
                      >
                        Detected
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {rows.map(
                      row => (
                        <TableRow
                          key={
                            row.changeReviewId
                          }
                          hover
                        >
                          <TableCell>
                            <Stack
                              spacing={0.25}
                            >
                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                {row.friendlyNumber}
                              </Typography>

                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {row.title}
                              </Typography>
                            </Stack>
                          </TableCell>

                          <TableCell>
                            {row.categoryKey}
                          </TableCell>

                          <TableCell>
                            {row.changeType}
                          </TableCell>

                          <TableCell>
                            <Chip
                              size="small"
                              variant="outlined"
                              label={
                                row.status
                              }
                            />
                          </TableCell>

                          <TableCell
                            align="right"
                            sx={{
                              whiteSpace:
                                'nowrap',
                            }}
                          >
                            {displayDate(
                              row.detectedAtUtc,
                            )}
                          </TableCell>
                        </TableRow>
                      ),
                    )}
                  </TableBody>
                </Table>
              </TableContainer>
            )
      }
    </DashboardPanel>
  )
}

function OverviewSurface(
  props: {
    value:
      ComplianceOperationsInventoryOverviewResponse
    onOpenArea:
      (
        area:
          Exclude<
            ComplianceInventoryArea,
            'overview'
          >,
      ) => void
  },
) {
  const {
    value,
  } =
    props

  const userDetail =
    value.users
      ? [
          `${value.users.guestUsers.toLocaleString()} guest`,
          value.users.pendingChangeReviews ===
            null
            ? null
            : `${value.users.pendingChangeReviews.toLocaleString()} pending review`,
        ]
          .filter(
            (
              item,
            ): item is string =>
              Boolean(
                item,
              ),
          )
          .join(
            ' · ',
          )
      : undefined

  const deviceDetail =
    value.devices
      ? `${
          value.devices.operatingSystems.length
        } discovered OS ${
          value.devices.operatingSystems.length ===
          1
            ? 'type'
            : 'types'
        }`
      : undefined

  const groupDetail =
    value.groups
      ? [
          value.groups.privilegedGroups ===
            null
            ? null
            : `${value.groups.privilegedGroups.toLocaleString()} privileged`,
          `${value.groups.dynamicGroups.toLocaleString()} dynamic`,
          `${value.groups.securityEnabledGroups.toLocaleString()} security enabled`,
        ]
          .filter(
            (
              item,
            ): item is string =>
              Boolean(
                item,
              ),
          )
          .join(
            ' · ',
          )
      : undefined

  const privilegedDetail =
    value.privilegedUsers
      ? `${value.privilegedUsers.activeAssignments.toLocaleString()} active assignments`
      : undefined

  const serviceAccountDetail =
    value.serviceAccounts
      ? `${value.serviceAccounts.candidateServiceAccounts.toLocaleString()} candidates`
      : undefined

  const softwareDetail =
    value.software
      ? `${value.software.reviewRequiredProducts.toLocaleString()} review required · ${value.software.unauthorizedProducts.toLocaleString()} unauthorized`
      : undefined

  return (
    <Stack
      spacing={2}
    >
      <Box
        aria-label="Asset Inventory key metrics"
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
              'repeat(6,minmax(0,1fr))',
          },
          gap:
            1.5,
        }}
      >
        <OverviewMetricCard
          area="users"
          label="Total Users"
          value={
            value.users
              ?.totalUsers ??
            null
          }
          detail={
            userDetail
          }
          trend={
            value.dashboard
              .trends
              .users
          }
          icon={
            <PeopleRoundedIcon />
          }
          accent="#2e7d32"
          onOpenArea={
            props.onOpenArea
          }
        />

        <OverviewMetricCard
          area="devices"
          label="Devices"
          value={
            value.devices
              ?.totalDevices ??
            null
          }
          detail={
            deviceDetail
          }
          trend={
            value.dashboard
              .trends
              .devices
          }
          icon={
            <DevicesRoundedIcon />
          }
          accent="#1976d2"
          onOpenArea={
            props.onOpenArea
          }
        />

        <OverviewMetricCard
          area="groups"
          label="Groups"
          value={
            value.groups
              ?.totalGroups ??
            null
          }
          detail={
            groupDetail
          }
          trend={
            value.dashboard
              .trends
              .groups
          }
          icon={
            <GroupsRoundedIcon />
          }
          accent="#7b1fa2"
          onOpenArea={
            props.onOpenArea
          }
        />

        <OverviewMetricCard
          area="privileged-access"
          label="Privileged Access"
          value={
            value
              .privilegedUsers
              ?.distinctPrivilegedUsers ??
            null
          }
          detail={
            privilegedDetail
          }
          trend={
            value.dashboard
              .trends
              .privilegedAccess
          }
          icon={
            <AdminPanelSettingsRoundedIcon />
          }
          accent="#d32f2f"
          onOpenArea={
            props.onOpenArea
          }
        />

        <OverviewMetricCard
          area="service-accounts"
          label="Service Accounts"
          value={
            value
              .serviceAccounts
              ?.confirmedServiceAccounts ??
            null
          }
          detail={
            serviceAccountDetail
          }
          trend={
            value.dashboard
              .trends
              .serviceAccounts
          }
          icon={
            <KeyRoundedIcon />
          }
          accent="#00897b"
          onOpenArea={
            props.onOpenArea
          }
        />

        <OverviewMetricCard
          area="software"
          label="Software"
          value={
            value.software
              ?.totalProducts ??
            null
          }
          detail={
            softwareDetail
          }
          trend={
            value.dashboard
              .trends
              .software
          }
          icon={
            <AppsRoundedIcon />
          }
          accent="#3f51b5"
          onOpenArea={
            props.onOpenArea
          }
        />
      </Box>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            lg:
              'minmax(0,0.85fr) minmax(0,1.35fr)',
          },
          gap:
            1.5,
        }}
      >
        <AssetDistributionPanel
          value={value}
        />

        <AssetChangesPanel
          value={value}
        />
      </Box>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            lg:
              'minmax(0,0.9fr) minmax(0,1.4fr)',
          },
          gap:
            1.5,
        }}
      >
        <TopSoftwarePanel
          value={value}
          onOpenArea={
            props.onOpenArea
          }
        />

        <RecentInventoryActivityPanel
          value={value}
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

function readableInventoryFilterKey(
  key: string,
) {
  return key
    .replace(
      /([a-z0-9])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[-_]+/g,
      ' ',
    )
    .replace(
      /\b\w/g,
      value =>
        value.toUpperCase(),
    )
}

function ActiveInventoryViewState(
  props: {
    state:
      ComplianceInventoryQueryState
    definition:
      ReturnType<
        typeof complianceInventoryAreaDefinition
      >
  },
) {
  const entries:
    Array<{
      key: string
      label: string
    }> = []

  const search =
    props.state.search.trim()

  if (search) {
    entries.push({
      key:
        'search',
      label:
        `Search: ${search}`,
    })
  }

  if (
    props.state.pendingReviewOnly
  ) {
    entries.push({
      key:
        'pending-review',
      label:
        'Pending review',
    })
  }

  if (
    props.state.focusOnly &&
    props.definition.focusFilter
  ) {
    entries.push({
      key:
        'focus',
      label:
        props.definition
          .focusFilter
          .label,
    })
  }

  for (
    const [
      key,
      value,
    ]
    of Object.entries(
      props.state.filters,
    )
  ) {
    const normalized =
      value.trim()

    if (!normalized) {
      continue
    }

    entries.push({
      key:
        `filter-${key}`,
      label:
        `${readableInventoryFilterKey(
          key,
        )}: ${normalized}`,
    })
  }

  const groupDefinition =
    props.definition
      .groupFields
      .find(
        value =>
          value.key ===
          props.state.groupBy,
      )

  if (groupDefinition) {
    entries.push({
      key:
        'group-by',
      label:
        `Grouped by ${groupDefinition.label}`,
    })
  }

  if (
    entries.length ===
    0
  ) {
    return null
  }

  return (
    <Stack
      direction="row"
      spacing={0.75}
      useFlexGap
      aria-label="Active Asset Inventory view state"
      sx={{
        flexWrap:
          'wrap',
        alignItems:
          'center',
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          fontWeight:
            700,
        }}
      >
        Active:
      </Typography>

      {entries.map(
        entry => (
          <Chip
            key={
              entry.key
            }
            size="small"
            variant="outlined"
            label={
              entry.label
            }
          />
        ),
      )}
    </Stack>
  )
}

type InventoryGroupSpan = {
  label: string
  rowSpan: number
}

function inventoryGroupLabel(
  value: unknown,
) {
  if (
    value ===
      null ||
    value ===
      undefined ||
    value ===
      ''
  ) {
    return 'Not specified'
  }

  if (
    typeof value ===
    'boolean'
  ) {
    return value
      ? 'Yes'
      : 'No'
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
    return (
      value.trim() ||
      'Not specified'
    )
  }

  return 'Other'
}

function inventoryGroupSpans(
  rows:
    readonly JsonObject[],
  field: string,
) {
  const spans =
    new Map<
      number,
      InventoryGroupSpan
    >()

  let start =
    0

  while (
    start <
    rows.length
  ) {
    const label =
      inventoryGroupLabel(
        rows[start][
          field
        ],
      )

    let end =
      start +
      1

    while (
      end <
        rows.length &&
      inventoryGroupLabel(
        rows[end][
          field
        ],
      ) ===
        label
    ) {
      end +=
        1
    }

    spans.set(
      start,
      {
        label,
        rowSpan:
          end -
          start,
      },
    )

    start =
      end
  }

  return spans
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
        tab?:
          'privileged-access',
      ) => void
  },
) {
  const areaColumns =
    columns[
      props.area
    ]

  const groupDefinition =
    complianceInventoryAreaDefinition(
      props.area,
    )
      .groupFields
      .find(
        value =>
          value.key ===
          props.state.groupBy,
      )

  const visibleColumns =
    groupDefinition
      ? areaColumns.filter(
          column =>
            column.field !==
            groupDefinition.field,
        )
      : areaColumns

  const groupSpans =
    groupDefinition
      ? inventoryGroupSpans(
          props.response.items,
          groupDefinition.field,
        )
      : new Map<
          number,
          InventoryGroupSpan
        >()

  return (
    <Paper
      variant="outlined"
      sx={{
        overflow:
          'hidden',
      }}
    >
      {groupDefinition && (
        <Box
          sx={{
            px:
              2,
            py:
              1.25,
            borderBottom:
              1,
            borderColor:
              'divider',
            bgcolor:
              'action.hover',
          }}
        >
          <Typography
            variant="body2"
            sx={{
              fontWeight:
                800,
            }}
          >
            Grouped by {groupDefinition.label}
          </Typography>

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Grouping follows canonical server-side sort and pagination.
          </Typography>
        </Box>
      )}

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
              {groupDefinition && (
                <TableCell
                  sx={{
                    fontWeight:
                      700,
                    whiteSpace:
                      'nowrap',
                    minWidth:
                      170,
                  }}
                >
                  {groupDefinition.label}
                </TableCell>
              )}

              {visibleColumns.map(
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
                ) => {
                  const recordId =
                    isComplianceInventoryDetailArea(
                      props.area,
                    )
                      ? complianceInventoryRecordId(
                          props.area,
                          row,
                        )
                      : null

                  const groupSpan =
                    groupSpans.get(
                      index,
                    )

                  return (
                    <TableRow
                      hover={
                        Boolean(
                          recordId,
                        )
                      }
                      key={
                        rowKey(
                          row,
                          index,
                        )
                      }
                      role={
                        recordId
                          ? 'link'
                          : undefined
                      }
                      tabIndex={
                        recordId
                          ? 0
                          : undefined
                      }
                      onClick={
                        recordId
                          ? () =>
                              props.onOpenRecord(
                                row,
                              )
                          : undefined
                      }
                      onKeyDown={
                        recordId
                          ? event => {
                              if (
                                event.key ===
                                  'Enter' ||
                                event.key ===
                                  ' '
                              ) {
                                event.preventDefault()

                                props.onOpenRecord(
                                  row,
                                )
                              }
                            }
                          : undefined
                      }
                      sx={{
                        cursor:
                          recordId
                            ? 'pointer'
                            : 'default',
                      }}
                    >
                      {groupDefinition &&
                        groupSpan && (
                        <TableCell
                          rowSpan={
                            groupSpan.rowSpan
                          }
                          onClick={
                            event =>
                              event.stopPropagation()
                          }
                          sx={{
                            verticalAlign:
                              'top',
                            minWidth:
                              170,
                            bgcolor:
                              'action.hover',
                            borderRight:
                              1,
                            borderColor:
                              'divider',
                          }}
                        >
                          <Stack
                            spacing={0.25}
                          >
                            <Typography
                              variant="body2"
                              sx={{
                                fontWeight:
                                  800,
                              }}
                            >
                              {groupSpan.label}
                            </Typography>

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              {
                                groupSpan
                                  .rowSpan
                                  .toLocaleString()
                              } {
                                groupSpan.rowSpan ===
                                  1
                                  ? 'record'
                                  : 'records'
                              }
                            </Typography>
                          </Stack>
                        </TableCell>
                      )}

                      {visibleColumns.map(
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
                                props.area ===
                                    'users' &&
                                  column.field ===
                                    'privilegedRoleCount'
                                  ? () =>
                                      props.onOpenRecord(
                                        row,
                                        'privileged-access',
                                      )
                                  : undefined,
                              )
                            }
                          </TableCell>
                        ),
                      )}
                    </TableRow>
                  )
                },
              )}

            {props
              .response
              .items
              .length ===
              0 && (
              <TableRow>
                <TableCell
                  colSpan={
                    visibleColumns.length +
                    (
                      groupDefinition
                        ? 1
                        : 0
                    )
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
function latestInventoryObservation(
  rows:
    readonly JsonObject[],
) {
  // STEP240R9A_LATEST_OBSERVATION_HELPER

  const candidateFields = [
    'lastObservedAtUtc',
    'updatedAtUtc',
    'lastReviewedAtUtc',
    'lastSignInAtUtc',
    'intuneLastCheckInAtUtc',
  ] as const

  let latestValue:
    string |
    null =
      null

  let latestTime =
    Number.NEGATIVE_INFINITY

  for (
    const row
    of rows
  ) {
    for (
      const field
      of candidateFields
    ) {
      const value =
        row[
          field
        ]

      if (
        typeof value !==
        'string'
      ) {
        continue
      }

      const parsed =
        Date.parse(
          value,
        )

      if (
        !Number.isFinite(
          parsed,
        ) ||
        parsed <=
          latestTime
      ) {
        continue
      }

      latestTime =
        parsed

      latestValue =
        value
    }
  }

  return latestValue
}
export default function
  ComplianceOperationsInventoryWorkspacePage() {
  const { refreshVersion: workspaceRefreshVersion } = useComplianceWorkspace()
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

  const changeUsersMetricFilter =
    (
      metric:
        | 'total'
        | 'active'
        | 'guests'
        | 'privileged'
        | 'pending'
        | 'inactive',
    ) => {
      const filters:
        Record<string, string> = {
          ...queryState.filters,
        }

      delete filters.statuses
      delete filters.userTypes
      delete filters.privilegedOnly

      const patch:
        Partial<
          ComplianceInventoryQueryState
        > = {
          pendingReviewOnly:
            false,
          focusOnly:
            false,
          filters,
          page:
            1,
        }

      switch (metric) {
        case 'active':
          filters.statuses =
            'enabled,active,true,1'
          break

        case 'guests':
          filters.userTypes =
            'guest'
          break

        case 'privileged':
          filters.privilegedOnly =
            'true'
          break

        case 'pending':
          patch.pendingReviewOnly =
            true
          break

        case 'inactive':
          patch.focusOnly =
            true
          break

        case 'total':
          break
      }

      patchState(
        patch,
      )
    }
  const changeDevicesMetricFilter =
    (
      metric:
        | 'total'
        | 'managed'
        | 'cui'
        | 'defender'
        | 'intune'
        | 'pending',
    ) => {
      const filters:
        Record<string, string> = {
          ...queryState.filters,
        }

      delete filters.managedOnly
      delete filters.classificationKeys
      delete filters.missingSourceKeys

      const patch:
        Partial<
          ComplianceInventoryQueryState
        > = {
          pendingReviewOnly:
            false,
          focusOnly:
            false,
          filters,
          page:
            1,
        }

      switch (metric) {
        case 'managed':
          filters.managedOnly =
            'true'
          break

        case 'cui':
          filters.classificationKeys =
            'CUI'
          break

        case 'defender':
          filters.missingSourceKeys =
            'Defender'
          break

        case 'intune':
          filters.missingSourceKeys =
            'Intune'
          break

        case 'pending':
          patch.pendingReviewOnly =
            true
          break

        case 'total':
          break
      }

      patchState(
        patch,
      )
    }
  const changeGroupsMetricFilter =
    (
      metric:
        | 'total'
        | 'security'
        | 'dynamic'
        | 'role'
        | 'privileged'
        | 'pending',
    ) => {
      const filters:
        Record<string, string> = {
          ...queryState.filters,
        }

      delete filters.membershipTypes
      delete filters.roleAssignableOnly
      delete filters.securityEnabledOnly

      const patch:
        Partial<
          ComplianceInventoryQueryState
        > = {
          pendingReviewOnly:
            false,
          focusOnly:
            false,
          filters,
          page:
            1,
        }

      switch (metric) {
        case 'security':
          filters.securityEnabledOnly =
            'true'
          break

        case 'dynamic':
          filters.membershipTypes =
            'Dynamic'
          break

        case 'role':
          filters.roleAssignableOnly =
            'true'
          break

        case 'privileged':
          patch.focusOnly =
            true
          break

        case 'pending':
          patch.pendingReviewOnly =
            true
          break

        case 'total':
          break
      }

      patchState(
        patch,
      )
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
        groupBy:
          '',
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

  const inventoryAreaDescription =
    complianceInventoryAreaDescriptions[
      queryState.area
    ]

  const inventorySearchPlaceholder =
    complianceInventorySearchPlaceholders[
      queryState.area
    ]

  const inventorySourceLabel =
    complianceInventorySourceLabels[
      queryState.area
    ]

  const inventoryTargetLabel =
    context
      ?.targetOrganizationName ??
    'Active target'

  const inventoryScopeLabel =
    activeScope
      ?.target
      .kind ===
      'ProviderSelf'
      ? 'Provider self'
      : (
          context
            ?.accessPath ===
            'ProviderDelegated'
            ? 'Provider delegated'
            : 'Organization'
        )

  const inventoryLatestObservationUtc =
    overviewResult
      ?.currentAsOfUtc ??
    latestInventoryObservation(
      listResult
        ?.items ??
      [],
    )

  const inventoryLatestObservationLabel =
    inventoryLatestObservationUtc
      ? displayDate(
          inventoryLatestObservationUtc,
        )
      : 'Not available'

  // STEP240R9A_AREA_CHROME_STATE
  const exportPermission =
    listArea ===
      'users'
      ? P.usersExport
      : listArea ===
          'devices'
        ? P.devicesExport
        : listArea ===
            'groups'
          ? P.groupsExport
          : listArea ===
              'privileged-access'
            ? P.privilegedAccessExport
            : listArea ===
                'service-accounts'
              ? P.serviceAccountsExport
              : listArea ===
                  'software'
                ? P.softwareExport
                : null

  const canExportCurrentArea =
    Boolean(
      exportPermission &&
      activeScope
        ?.permissions
        .includes(
          exportPermission,
        ),
    )

  const openInventoryRecord =
    (
      row:
        ComplianceOperationsInventoryListResponse['items'][number],
      tab?: string,
    ) => {
      if (
        !listArea
      ) {
        return
      }

      const recordId =
        complianceInventoryRecordId(
          listArea,
          row,
        )

      if (
        !recordId
      ) {
        return
      }

      const detailPath =
        buildComplianceInventoryDetailPath(
          listArea,
          recordId,
          serializeComplianceInventoryQueryState(
            queryState,
          ).toString(),
        )

      if (
        tab
      ) {
        const separator =
          detailPath.includes(
            '?',
          )
            ? '&'
            : '?'

        navigate(
          `${detailPath}${separator}tab=${encodeURIComponent(
            tab,
          )}`,
        )

        return
      }

      navigate(
        detailPath,
      )
    }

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
        <ComplianceOperationsInventoryAreaChrome
          areaKey={
            queryState.area
          }
          areaLabel={
            definition.label
          }
          areaDescription={
            inventoryAreaDescription
          }
          targetLabel={
            inventoryTargetLabel
          }
          scopeLabel={
            inventoryScopeLabel
          }
          sourceLabel={
            inventorySourceLabel
          }
          latestObservationLabel={
            inventoryLatestObservationLabel
          }
          visibleAreaKeys={
            visibleAreas.map(
              area =>
                area.key,
            )
          }
          onAreaChange={
            changeArea
          }
        />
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

        {listArea &&
          areaAuthorized && (
          <ComplianceOperationsInventoryFilterBar
            key={
              `${listArea}:${queryState.search}`
            }
            areaKey={
              listArea
            }
            items={
              listResult
                ?.items ??
              []
            }
            state={
              queryState
            }
            placeholder={
              inventorySearchPlaceholder
            }
            onPatch={
              patch =>
                patchState({
                  ...patch,
                  page:
                    1,
                })
            }
          />
        )}
        {loading && (
          <LoadingInventory />
        )}

        {overviewResult && (
          <OverviewSurface
            value={
              overviewResult
            }
            onOpenArea={
              changeArea
            }
          />
        )}

        {listArea &&
          listResult && (
          listArea ===
            'users'
            ? (
              <ComplianceOperationsUsersInventorySurface
                response={
                  listResult
                }
                state={
                  queryState
                }
                canExport={
                  canExportCurrentArea
                }
                onMetricFilter={
                  changeUsersMetricFilter
                }
                onOpenRecord={
                  openInventoryRecord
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
            )
            : listArea ===
                'devices'
              ? (
                <ComplianceOperationsDevicesInventorySurface
                  response={
                    listResult
                  }
                  state={
                    queryState
                  }
                  canExport={
                    canExportCurrentArea
                  }
                  onMetricFilter={
                    changeDevicesMetricFilter
                  }
                  onOpenRecord={
                    openInventoryRecord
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
              )
              : listArea ===
                'groups'
              ? (
                <ComplianceOperationsGroupsInventorySurface
                  response={
                    listResult
                  }
                  state={
                    queryState
                  }
                  canExport={
                    canExportCurrentArea
                  }
                  onMetricFilter={
                    changeGroupsMetricFilter
                  }
                  onOpenRecord={
                    openInventoryRecord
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
              )
              : listArea ===
                'privileged-access'
              ? (
                <ComplianceOperationsPrivilegedAccessInventorySurface
                  response={
                    listResult
                  }
                  state={
                    queryState
                  }
                  canExport={
                    canExportCurrentArea
                  }
                  onOpenRecord={
                    openInventoryRecord
                  }
                  onFilter={
                    patch =>
                      patchState(
                        patch,
                      )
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
              )
              : listArea ===
                'service-accounts'
              ? (
                <ComplianceOperationsServiceAccountsInventorySurface
                  response={
                    listResult
                  }
                  state={
                    queryState
                  }
                  canExport={
                    canExportCurrentArea
                  }
                  onOpenRecord={
                    openInventoryRecord
                  }
                  onFilter={
                    patch =>
                      patchState(
                        patch,
                      )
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
              )
              : listArea ===
                'software'
              ? (
                <ComplianceOperationsSoftwareInventorySurface
                  response={
                    listResult
                  }
                  state={
                    queryState
                  }
                  canExport={
                    canExportCurrentArea
                  }
                  onOpenRecord={
                    openInventoryRecord
                  }
                  onFilter={
                    patch =>
                      patchState(
                        patch,
                      )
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
              )
              : isComplianceRemainingInventoryArea(
                listArea,
              )
              ? (
                <ComplianceOperationsRemainingInventorySurface
                  key={
                    listArea
                  }
                  area={
                    listArea
                  }
                  response={
                    listResult
                  }
                  state={
                    queryState
                  }
                  canExport={
                    canExportCurrentArea
                  }
                  onOpenRecord={
                    openInventoryRecord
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
              )
              : (
                <Stack
                  spacing={1.5}
                >
                  <ActiveInventoryViewState
                    state={
                      queryState
                    }
                    definition={
                      definition
                    }
                  />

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
                      openInventoryRecord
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
              )
        )}
      </Stack>
    </Box>
  )
}
