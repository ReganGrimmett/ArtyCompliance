import AdminPanelSettingsRoundedIcon
  from '@mui/icons-material/AdminPanelSettingsRounded'
import CheckCircleRoundedIcon
  from '@mui/icons-material/CheckCircleRounded'
import DownloadRoundedIcon
  from '@mui/icons-material/DownloadRounded'
import GridViewRoundedIcon
  from '@mui/icons-material/GridViewRounded'
import MoreVertRoundedIcon
  from '@mui/icons-material/MoreVertRounded'
import PeopleRoundedIcon
  from '@mui/icons-material/PeopleRounded'
import PersonAddAlt1RoundedIcon
  from '@mui/icons-material/PersonAddAlt1Rounded'
import PersonOffRoundedIcon
  from '@mui/icons-material/PersonOffRounded'
import ScheduleRoundedIcon
  from '@mui/icons-material/ScheduleRounded'
import ViewColumnRoundedIcon
  from '@mui/icons-material/ViewColumnRounded'
import ViewListRoundedIcon
  from '@mui/icons-material/ViewListRounded'
import WarningAmberRoundedIcon
  from '@mui/icons-material/WarningAmberRounded'

import {
  Avatar,
  Box,
  Button,
  Card,
  CardContent,
  Checkbox,
  Chip,
  IconButton,
  Menu,
  MenuItem,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  TableSortLabel,
  Tooltip,
  Typography,
} from '@mui/material'

import {
  useMemo,
  useState,
  type MouseEvent,
  type ReactNode,
} from 'react'

import type {
  ComplianceOperationsInventoryListResponse,
} from '../../../../services/api/complianceOperationsInventory'

import type {
  ComplianceInventoryQueryState,
} from '../../models/complianceOperationsInventoryWorkspaceModel'

type UserRow =
  ComplianceOperationsInventoryListResponse['items'][number]

type UserColumn =
  | 'status'
  | 'access'
  | 'groups'
  | 'lastSignIn'
  | 'risk'

type UserViewMode =
  'list'
  | 'grid'

type UserMetricFilterKey =
  | 'total'
  | 'active'
  | 'guests'
  | 'privileged'
  | 'pending'
  | 'inactive'

type MetricDefinition = {
  key: UserMetricFilterKey
  label: string
  value: number | null
  detail: string
  icon: ReactNode
  accent:
    | 'success.main'
    | 'info.main'
    | 'secondary.main'
    | 'error.main'
    | 'warning.main'
    | 'text.secondary'
}

type Props = {
  response:
    ComplianceOperationsInventoryListResponse
  state:
    ComplianceInventoryQueryState
  canExport:
    boolean
  onMetricFilter:
    (
      metric:
        UserMetricFilterKey,
    ) => void
  onOpenRecord:
    (
      row: UserRow,
      tab?: string,
    ) => void
  onSort:
    (field: string) => void
  onPage:
    (page: number) => void
  onPageSize:
    (pageSize: number) => void
}

const allColumns:
  ReadonlyArray<{
    key: UserColumn
    label: string
  }> =
[
  {
    key:
      'status',
    label:
      'Status',
  },
  {
    key:
      'access',
    label:
      'Access / Role',
  },
  {
    key:
      'groups',
    label:
      'Groups',
  },
  {
    key:
      'lastSignIn',
    label:
      'Last Sign-in',
  },
  {
    key:
      'risk',
    label:
      'Risk / Review',
  },
]

function text(
  value: unknown,
  fallback = '—',
) {
  if (
    typeof value !==
      'string'
  ) {
    return fallback
  }

  const normalized =
    value.trim()

  return normalized ||
    fallback
}

function count(
  value: unknown,
): number | null {
  return (
    typeof value ===
      'number' &&
    Number.isSafeInteger(
      value,
    ) &&
    value >=
      0
  )
    ? value
    : null
}


function titleCase(
  value: string,
) {
  return value
    .replace(
      /([a-z])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[_-]+/g,
      ' ',
    )
    .replace(
      /\b\w/g,
      character =>
        character
          .toUpperCase(),
    )
}

function initials(
  value: string,
) {
  const values =
    value
      .trim()
      .split(
        /\s+/,
      )
      .filter(
        Boolean,
      )

  if (
    values.length ===
      0
  ) {
    return '?'
  }

  if (
    values.length ===
      1
  ) {
    return values[0]
      .slice(
        0,
        2,
      )
      .toUpperCase()
  }

  return (
    values[0][0] +
    values[
      values.length -
      1
    ][0]
  ).toUpperCase()
}

function avatarTone(
  row: UserRow,
) {
  const value =
    text(
      row.id,
      text(
        row.displayName,
        'user',
      ),
    )

  let total =
    0

  for (
    let index =
      0;
    index <
      value.length;
    index +=
      1
  ) {
    total +=
      value.charCodeAt(
        index,
      )
  }

  const tones =
    [
      'primary.main',
      'secondary.main',
      'success.main',
      'warning.main',
      'info.main',
    ] as const

  return tones[
    total %
      tones.length
  ]
}

function relativeDateLabel(
  value: unknown,
) {
  if (
    typeof value !==
      'string' ||
    !value.trim()
  ) {
    return 'No sign-in'
  }

  const date =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return value
  }

  const now =
    new Date()

  const dateDay =
    new Date(
      date.getFullYear(),
      date.getMonth(),
      date.getDate(),
    )

  const nowDay =
    new Date(
      now.getFullYear(),
      now.getMonth(),
      now.getDate(),
    )

  const days =
    Math.round(
      (
        nowDay.getTime() -
        dateDay.getTime()
      ) /
      86_400_000,
    )

  const time =
    new Intl.DateTimeFormat(
      undefined,
      {
        hour:
          'numeric',
        minute:
          '2-digit',
      },
    ).format(
      date,
    )

  if (
    days ===
      0
  ) {
    return `Today, ${time}`
  }

  if (
    days ===
      1
  ) {
    return `Yesterday, ${time}`
  }

  if (
    days >
      1 &&
    days <
      30
  ) {
    return `${days} days ago`
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      month:
        'short',
      day:
        'numeric',
      year:
        date.getFullYear() !==
        now.getFullYear()
          ? 'numeric'
          : undefined,
    },
  ).format(
    date,
  )
}

function MetricCard(
  props: {
    metric:
      MetricDefinition
    active:
      boolean
    disabled:
      boolean
    onClick:
      () => void
  },
) {
  return (
    <Card
      component="button"
      type="button"
      variant="outlined"
      disabled={
        props.disabled
      }
      aria-label={`Filter Users by ${props.metric.label}`}
      aria-pressed={
        props.active
      }
      onClick={
        props.onClick
      }
      sx={{
        appearance:
          'none',
        width:
          '100%',
        minWidth:
          0,
        height:
          '100%',
        p:
          0,
        textAlign:
          'left',
        font:
          'inherit',
        color:
          'inherit',
        bgcolor:
          props.active
            ? 'action.selected'
            : 'background.paper',
        border:
          '1px solid',
        borderColor:
          props.active
            ? props.metric.accent
            : 'divider',
        borderRadius:
          2.5,
        cursor:
          props.disabled
            ? 'not-allowed'
            : 'pointer',
        opacity:
          props.disabled
            ? 0.6
            : 1,
        transition:
          'transform 150ms ease, box-shadow 150ms ease, border-color 150ms ease',
        '&:hover': props.disabled
          ? {}
          : {
              transform:
                'translateY(-2px)',
              boxShadow:
                4,
              borderColor:
                props.metric.accent,
            },
        '&:focus-visible': {
          outline:
            '3px solid',
          outlineColor:
            'primary.main',
          outlineOffset:
            2,
        },
      }}
    >
      <CardContent
        sx={{
          p:
            2,
          '&:last-child': {
            pb:
              2,
          },
        }}
      >
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems:
              'center',
          }}
        >
          <Box
            sx={{
              width:
                38,
              height:
                38,
              borderRadius:
                2,
              display:
                'grid',
              placeItems:
                'center',
              bgcolor:
                'action.hover',
              color:
                props
                  .metric
                  .accent,
              flex:
                '0 0 auto',
            }}
          >
            {
              props
                .metric
                .icon
            }
          </Box>

          <Typography
            variant="subtitle2"
            sx={{
              fontWeight:
                800,
              minWidth:
                0,
            }}
          >
            {
              props
                .metric
                .label
            }
          </Typography>
        </Stack>

        <Typography
          variant="h4"
          sx={{
            mt:
              1,
            fontWeight:
              800,
            lineHeight:
              1.05,
          }}
        >
          {
            props
              .metric
              .value ===
            null
              ? '—'
              : props
                  .metric
                  .value
                  .toLocaleString()
          }
        </Typography>

        <Chip
          size="small"
          label="Baseline pending"
          variant="outlined"
          sx={{
            mt:
              1,
            height:
              24,
            fontWeight:
              650,
            '& .MuiChip-label': {
              px:
                0.9,
            },
          }}
        />

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              1,
            minHeight:
              40,
          }}
        >
          {
            props
              .metric
              .detail
          }
        </Typography>
      </CardContent>
    </Card>
  )
}

function StatusChip(
  props: {
    row:
      UserRow
  },
) {
  const status =
    text(
      props
        .row
        .status,
      'Unknown',
    )

  const normalized =
    status
      .toLowerCase()

  if (
    normalized ===
      'active' ||
    normalized ===
      'enabled' ||
    normalized ===
      'true'
  ) {
    return (
      <Chip
        size="small"
        color="success"
        label="Active"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  if (
    normalized ===
      'inactive' ||
    normalized ===
      'disabled' ||
    normalized ===
      'blocked' ||
    normalized ===
      'false'
  ) {
    return (
      <Chip
        size="small"
        label="Inactive"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  return (
    <Chip
      size="small"
      color="warning"
      label={
        titleCase(
          status,
        )
      }
      sx={{
        fontWeight:
          700,
      }}
    />
  )
}

function AccessChip(
  props: {
    row:
      UserRow
    onOpenPrivileged?:
      () => void
  },
) {
  const privileged =
    count(
      props
        .row
        .privilegedRoleCount,
    )

  if (
    privileged !==
      null &&
    privileged >
      0
  ) {
    return (
      <Chip
        size="small"
        label={
          privileged ===
            1
            ? 'Privileged'
            : `Privileged (${privileged})`
        }
        color="secondary"
        onClick={
          props
            .onOpenPrivileged
        }
        aria-label="Open this user's privileged access"
        sx={{
          fontWeight:
            700,
          cursor:
            props.onOpenPrivileged
              ? 'pointer'
              : 'default',
        }}
      />
    )
  }

  const userType =
    text(
      props
        .row
        .userType,
      'Member',
    )

  const guest =
    userType
      .toLowerCase() ===
    'guest'

  return (
    <Chip
      size="small"
      label={
        guest
          ? 'Guest'
          : titleCase(
              userType,
            )
      }
      color={
        guest
          ? 'default'
          : 'info'
      }
      sx={{
        fontWeight:
          700,
      }}
    />
  )
}
function GroupsChip(
  props: {
    row:
      UserRow
    onOpenGroups?:
      () => void
  },
) {
  const value =
    count(
      props
        .row
        .groupCount,
    )

  if (
    value ===
      null
  ) {
    return (
      <Typography
        variant="body2"
        color="text.secondary"
      >
        Restricted
      </Typography>
    )
  }

  const canOpen =
    value >
      0 &&
    Boolean(
      props
        .onOpenGroups,
    )

  return (
    <Chip
      size="small"
      label={
        value ===
          0
          ? 'No groups'
          : value ===
              1
            ? '1 group'
            : `${value} groups`
      }
      onClick={
        canOpen
          ? props.onOpenGroups
          : undefined
      }
      aria-label={
        canOpen
          ? "Open this user's group memberships"
          : undefined
      }
      sx={{
        fontWeight:
          650,
        cursor:
          canOpen
            ? 'pointer'
            : 'default',
      }}
    />
  )
}
function ReviewChip(
  props: {
    row:
      UserRow
  },
) {
  const status =
    text(
      props
        .row
        .status,
      '',
    )
      .toLowerCase()

  if (
    status ===
      'inactive' ||
    status ===
      'disabled' ||
    status ===
      'blocked'
  ) {
    return (
      <Chip
        size="small"
        color="error"
        icon={
          <PersonOffRoundedIcon />
        }
        label="Inactive"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  const review =
    text(
      props
        .row
        .reviewStatus,
      '',
    )

  if (
    review
  ) {
    const normalized =
      review
        .toLowerCase()

    const terminal =
      normalized ===
        'completed' ||
      normalized ===
        'approved' ||
      normalized ===
        'certified' ||
      normalized ===
        'resolved'

    if (
      !terminal
    ) {
      return (
        <Chip
          size="small"
          color="warning"
          icon={
            <WarningAmberRoundedIcon />
          }
          label="Needs review"
          sx={{
            fontWeight:
              700,
          }}
        />
      )
    }
  }

  const privileged =
    count(
      props
        .row
        .privilegedRoleCount,
    )

  if (
    privileged !==
      null &&
    privileged >
      0
  ) {
    return (
      <Chip
        size="small"
        color="error"
        icon={
          <AdminPanelSettingsRoundedIcon />
        }
        label="Privileged"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  return (
    <Chip
      size="small"
      color="success"
      icon={
        <CheckCircleRoundedIcon />
      }
      label="Current"
      sx={{
        fontWeight:
          700,
      }}
    />
  )
}

function UserIdentity(
  props: {
    row:
      UserRow
  },
) {
  const name =
    text(
      props
        .row
        .displayName,
      'Unnamed user',
    )

  const upn =
    text(
      props
        .row
        .userPrincipalName,
      text(
        props
          .row
          .email,
        'No UPN',
      ),
    )

  return (
    <Stack
      direction="row"
      spacing={1.25}
      sx={{
        minWidth:
          0,
        alignItems:
          'center',
      }}
    >
      <Avatar
        sx={{
          width:
            34,
          height:
            34,
          bgcolor:
            avatarTone(
              props.row,
            ),
          fontSize:
            '0.75rem',
          fontWeight:
            800,
        }}
      >
        {
          initials(
            name,
          )
        }
      </Avatar>

      <Box
        sx={{
          minWidth:
            0,
        }}
      >
        <Typography
          variant="body2"
          sx={{
            fontWeight:
              750,
            lineHeight:
              1.25,
          }}
          noWrap
        >
          {name}
        </Typography>

        <Typography
          variant="caption"
          color="text.secondary"
          noWrap
          sx={{
            display:
              'block',
            mt:
              0.15,
          }}
        >
          {upn}
        </Typography>
      </Box>
    </Stack>
  )
}

function csvCell(
  value: unknown,
) {
  const rendered =
    value ===
      null ||
    value ===
      undefined
      ? ''
      : String(
          value,
        )

  return (
    '"' +
    rendered.replace(
      /"/g,
      '""',
    ) +
    '"'
  )
}

function exportCurrentPage(
  response:
    ComplianceOperationsInventoryListResponse,
) {
  const header =
    [
      'User',
      'UPN',
      'Email',
      'Status',
      'User Type',
      'Department',
      'Groups',
      'Privileged Roles',
      'Last Sign-in',
      'Review Status',
    ]

  const rows =
    response
      .items
      .map(
        row =>
          [
            row.displayName,
            row.userPrincipalName,
            row.email,
            row.status,
            row.userType,
            row.department,
            row.groupCount,
            row.privilegedRoleCount,
            row.lastSignInAtUtc,
            row.reviewStatus,
          ],
      )

  const csv =
    [
      header,
      ...rows,
    ]
      .map(
        row =>
          row
            .map(
              csvCell,
            )
            .join(
              ',',
            ),
      )
      .join(
        '\r\n',
      )

  const blob =
    new Blob(
      [
        '\uFEFF',
        csv,
      ],
      {
        type:
          'text/csv;charset=utf-8',
      },
    )

  const url =
    URL.createObjectURL(
      blob,
    )

  const anchor =
    document.createElement(
      'a',
    )

  anchor.href =
    url

  anchor.download =
    `arty-users-page-${response.page}-${new Date()
      .toISOString()
      .slice(
        0,
        10,
      )}.csv`

  document.body.appendChild(
    anchor,
  )

  anchor.click()
  anchor.remove()

  URL.revokeObjectURL(
    url,
  )
}

export default function
  ComplianceOperationsUsersInventorySurface(
    props:
      Props,
  ) {
  // STEP240_USERS_MOCKUP_ALIGNMENT

  const [
    visibleColumns,
    setVisibleColumns,
  ] =
    useState<
      ReadonlySet<UserColumn>
    >(
      () =>
        new Set(
          allColumns.map(
            column =>
              column.key,
          ),
        ),
    )

  const [
    selected,
    setSelected,
  ] =
    useState<
      ReadonlySet<string>
    >(
      () =>
        new Set(),
    )

  const [
    viewMode,
    setViewMode,
  ] =
    useState<UserViewMode>(
      'list',
    )

  const [
    columnsAnchor,
    setColumnsAnchor,
  ] =
    useState<HTMLElement | null>(
      null,
    )

  const [
    rowMenu,
    setRowMenu,
  ] =
    useState<{
      anchor:
        HTMLElement
      row:
        UserRow
    } | null>(
      null,
    )

  const summary =
    props
      .response
      .summary

  const total =
    count(
      summary.totalUsers,
    )

  const active =
    count(
      summary.activeUsers,
    )

  const guests =
    count(
      summary.guestUsers,
    )

  const privileged =
    count(
      summary.privilegedUsers,
    )

  const pending =
    count(
      summary.pendingReviewUsers,
    )

  const inactive =
    count(
      summary.inactiveUsers,
    )

  const disabled =
    count(
      summary.disabledUsers,
    )

  const metrics =
    useMemo<
      readonly MetricDefinition[]
    >(
      () =>
        [
          {
            key:
              'total',
            label:
              'Total Users',
            value:
              total,
            detail:
              `${active ?? 0} active \u00b7 ${guests ?? 0} guests`,
            icon:
              <PeopleRoundedIcon fontSize="small" />,
            accent:
              'success.main',
          },
          {
            key:
              'active',
            label:
              'Active Users',
            value:
              active,
            detail:
              disabled ===
                null
                ? 'Canonical directory status'
                : `${disabled} disabled accounts`,
            icon:
              <PeopleRoundedIcon fontSize="small" />,
            accent:
              'info.main',
          },
          {
            key:
              'guests',
            label:
              'Guests',
            value:
              guests,
            detail:
              'External directory identities',
            icon:
              <PersonAddAlt1RoundedIcon fontSize="small" />,
            accent:
              'secondary.main',
          },
          {
            key:
              'privileged',
            label:
              'Privileged Users',
            value:
              privileged,
            detail:
              privileged ===
                null
                ? 'Restricted by Privileged Access permission'
                : 'Distinct users with current privileged access',
            icon:
              <AdminPanelSettingsRoundedIcon fontSize="small" />,
            accent:
              'error.main',
          },
          {
            key:
              'pending',
            label:
              'Pending Review',
            value:
              pending,
            detail:
              pending ===
                null
                ? 'Restricted by Change Review permission'
                : 'Users with pending Change Reviews',
            icon:
              <ScheduleRoundedIcon fontSize="small" />,
            accent:
              'warning.main',
          },
          {
            key:
              'inactive',
            label:
              'Inactive Users',
            value:
              inactive,
            detail:
              inactive ===
                null
                ? 'Inactivity threshold not configured'
                : 'Outside the configured activity threshold',
            icon:
              <PersonOffRoundedIcon fontSize="small" />,
            accent:
              'text.secondary',
          },
        ],
      [
        active,
        disabled,
        guests,
        inactive,
        pending,
        privileged,
        total,
      ],
    )

  const activeMetric:
    UserMetricFilterKey =
      props.state.pendingReviewOnly
        ? 'pending'
        : props.state.focusOnly
          ? 'inactive'
          : (
              props
                .state
                .filters
                .privilegedOnly ??
              ''
            )
              .trim()
              .toLowerCase() ===
              'true'
            ? 'privileged'
            : (
                props
                  .state
                  .filters
                  .userTypes ??
                ''
              )
                .trim()
                .toLowerCase() ===
                'guest'
              ? 'guests'
              : (
                  props
                    .state
                    .filters
                    .statuses ??
                  ''
                )
                  .split(',')
                  .map(
                    value =>
                      value
                        .trim()
                        .toLowerCase(),
                  )
                  .filter(
                    Boolean,
                  )
                  .sort()
                  .join(',') ===
                  '1,active,enabled,true'
                ? 'active'
                : 'total'
  const pageIds =

    props
      .response
      .items
      .map(
        row =>
          text(
            row.id,
            '',
          ),
      )
      .filter(
        Boolean,
      )

  const selectedOnPage =
    pageIds.filter(
      id =>
        selected.has(
          id,
        ),
    )

  const allSelected =
    pageIds.length >
      0 &&
    selectedOnPage.length ===
      pageIds.length

  const partiallySelected =
    selectedOnPage.length >
      0 &&
    !allSelected

  const toggleAll =
    () => {
      const next =
        new Set(
          selected,
        )

      if (
        allSelected
      ) {
        pageIds.forEach(
          id =>
            next.delete(
              id,
            ),
        )
      }
      else {
        pageIds.forEach(
          id =>
            next.add(
              id,
            ),
        )
      }

      setSelected(
        next,
      )
    }

  const toggleOne =
    (
      id:
        string,
    ) => {
      const next =
        new Set(
          selected,
        )

      if (
        next.has(
          id,
        )
      ) {
        next.delete(
          id,
        )
      }
      else {
        next.add(
          id,
        )
      }

      setSelected(
        next,
      )
    }

  const toggleColumn =
    (
      key:
        UserColumn,
    ) => {
      const next =
        new Set(
          visibleColumns,
        )

      if (
        next.has(
          key,
        )
      ) {
        if (
          next.size >
            1
        ) {
          next.delete(
            key,
          )
        }
      }
      else {
        next.add(
          key,
        )
      }

      setVisibleColumns(
        next,
      )
    }

  const openRowMenu =
    (
      event:
        MouseEvent<HTMLElement>,
      row:
        UserRow,
    ) => {
      event.stopPropagation()

      setRowMenu({
        anchor:
          event.currentTarget,
        row,
      })
    }

  const pendingLabel =
    pending ===
      null
      ? ''
      : ` \u2022 ${pending.toLocaleString()} pending review`

  return (
    <Stack
      spacing={1.5}
      data-testid="compliance-users-mockup-surface"
    >
      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              'repeat(2, minmax(0, 1fr))',
            md:
              'repeat(3, minmax(0, 1fr))',
            xl:
              'repeat(6, minmax(0, 1fr))',
          },
          gap:
            1.25,
        }}
      >
        {
          metrics.map(
            metric => (
              <MetricCard
                key={
                  metric.key
                }
                metric={
                  metric
                }
                active={
                  activeMetric ===
                  metric.key
                }
                disabled={
                  metric.value ===
                  null
                }
                onClick={() =>
                  props.onMetricFilter(
                    metric.key,
                  )
                }
              />
            ),
          )
        }
      </Box>

      <Paper
        variant="outlined"
        sx={{
          borderRadius:
            2.5,
          overflow:
            'hidden',
          bgcolor:
            'background.paper',
        }}
      >
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={1}
          sx={{
            px:
              2,
            py:
              1.25,
            alignItems: {
              xs:
                'stretch',
              md:
                'center',
            },
            justifyContent:
              'space-between',
            borderBottom:
              1,
            borderColor:
              'divider',
          }}
        >
          <Typography
            variant="subtitle2"
            sx={{
              fontWeight:
                800,
            }}
          >
            {
              props
                .response
                .totalCount
                .toLocaleString()
            } users
            {pendingLabel}
          </Typography>

          <Stack
            direction="row"
            spacing={0.75}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
              justifyContent: {
                md:
                  'flex-end',
              },
            }}
          >
            <Button
              size="small"
              variant="outlined"
              startIcon={
                <ViewColumnRoundedIcon />
              }
              onClick={
                event =>
                  setColumnsAnchor(
                    event.currentTarget,
                  )
              }
              aria-haspopup="menu"
            >
              Columns
            </Button>

            <Button
              size="small"
              variant="outlined"
              startIcon={
                <DownloadRoundedIcon />
              }
              disabled={
                !props.canExport
              }
              onClick={() =>
                exportCurrentPage(
                  props.response,
                )
              }
              aria-label="Export the current authorized user page as CSV"
            >
              Export
            </Button>

            <Box
              role="group"
              aria-label="Users display mode"
              sx={{
                display:
                  'flex',
                border:
                  1,
                borderColor:
                  'divider',
                borderRadius:
                  1.5,
                overflow:
                  'hidden',
              }}
            >
              <Tooltip title="List view">
                <IconButton
                  size="small"
                  aria-label="List view"
                  aria-pressed={
                    viewMode ===
                    'list'
                  }
                  onClick={() =>
                    setViewMode(
                      'list',
                    )
                  }
                  color={
                    viewMode ===
                      'list'
                      ? 'primary'
                      : 'default'
                  }
                  sx={{
                    borderRadius:
                      0,
                    bgcolor:
                      viewMode ===
                        'list'
                        ? 'action.selected'
                        : 'transparent',
                  }}
                >
                  <ViewListRoundedIcon fontSize="small" />
                </IconButton>
              </Tooltip>

              <Tooltip title="Grid view">
                <IconButton
                  size="small"
                  aria-label="Grid view"
                  aria-pressed={
                    viewMode ===
                    'grid'
                  }
                  onClick={() =>
                    setViewMode(
                      'grid',
                    )
                  }
                  color={
                    viewMode ===
                      'grid'
                      ? 'primary'
                      : 'default'
                  }
                  sx={{
                    borderLeft:
                      1,
                    borderColor:
                      'divider',
                    borderRadius:
                      0,
                    bgcolor:
                      viewMode ===
                        'grid'
                        ? 'action.selected'
                        : 'transparent',
                  }}
                >
                  <GridViewRoundedIcon fontSize="small" />
                </IconButton>
              </Tooltip>
            </Box>
          </Stack>
        </Stack>

        <Menu
          anchorEl={
            columnsAnchor
          }
          open={
            Boolean(
              columnsAnchor,
            )
          }
          onClose={() =>
            setColumnsAnchor(
              null,
            )
          }
        >
          {
            allColumns.map(
              column => (
                <MenuItem
                  key={
                    column.key
                  }
                  onClick={() =>
                    toggleColumn(
                      column.key,
                    )
                  }
                >
                  <Checkbox
                    size="small"
                    checked={
                      visibleColumns.has(
                        column.key,
                      )
                    }
                    disableRipple
                  />

                  {
                    column.label
                  }
                </MenuItem>
              ),
            )
          }
        </Menu>

        {
          viewMode ===
            'list'
            ? (
              <TableContainer>
                <Table
                  size="small"
                  sx={{
                    minWidth:
                      1080,
                  }}
                >
                  <TableHead>
                    <TableRow
                      sx={{
                        bgcolor:
                          'action.hover',
                      }}
                    >
                      <TableCell
                        padding="checkbox"
                      >
                        <Checkbox
                          size="small"
                          checked={
                            allSelected
                          }
                          indeterminate={
                            partiallySelected
                          }
                          onChange={
                            toggleAll
                          }
                          slotProps={{ input: { 'aria-label':
                              'Select all users on this page', } }}
                        />
                      </TableCell>

                      <TableCell
                        sx={{
                          minWidth:
                            260,
                          fontWeight:
                            800,
                        }}
                      >
                        <TableSortLabel
                          active={
                            props
                              .state
                              .sort ===
                            'name'
                          }
                          direction={
                            props
                              .state
                              .sort ===
                            'name'
                              ? props
                                  .state
                                  .direction
                              : 'asc'
                          }
                          onClick={() =>
                            props.onSort(
                              'name',
                            )
                          }
                        >
                          User
                        </TableSortLabel>
                      </TableCell>

                      {
                        visibleColumns.has(
                          'status',
                        ) && (
                          <TableCell
                            sx={{
                              minWidth:
                                120,
                              fontWeight:
                                800,
                            }}
                          >
                            <TableSortLabel
                              active={
                                props
                                  .state
                                  .sort ===
                                'status'
                              }
                              direction={
                                props
                                  .state
                                  .sort ===
                                'status'
                                  ? props
                                      .state
                                      .direction
                                  : 'asc'
                              }
                              onClick={() =>
                                props.onSort(
                                  'status',
                                )
                              }
                            >
                              Status
                            </TableSortLabel>
                          </TableCell>
                        )
                      }

                      {
                        visibleColumns.has(
                          'access',
                        ) && (
                          <TableCell
                            sx={{
                              minWidth:
                                150,
                              fontWeight:
                                800,
                            }}
                          >
                            Access / Role
                          </TableCell>
                        )
                      }

                      {
                        visibleColumns.has(
                          'groups',
                        ) && (
                          <TableCell
                            sx={{
                              minWidth:
                                130,
                              fontWeight:
                                800,
                            }}
                          >
                            Groups
                          </TableCell>
                        )
                      }

                      {
                        visibleColumns.has(
                          'lastSignIn',
                        ) && (
                          <TableCell
                            sx={{
                              minWidth:
                                150,
                              fontWeight:
                                800,
                            }}
                          >
                            <TableSortLabel
                              active={
                                props
                                  .state
                                  .sort ===
                                'lastsignin'
                              }
                              direction={
                                props
                                  .state
                                  .sort ===
                                'lastsignin'
                                  ? props
                                      .state
                                      .direction
                                  : 'asc'
                              }
                              onClick={() =>
                                props.onSort(
                                  'lastsignin',
                                )
                              }
                            >
                              Last Sign-in
                            </TableSortLabel>
                          </TableCell>
                        )
                      }

                      {
                        visibleColumns.has(
                          'risk',
                        ) && (
                          <TableCell
                            sx={{
                              minWidth:
                                170,
                              fontWeight:
                                800,
                            }}
                          >
                            Risk / Review
                          </TableCell>
                        )
                      }

                      <TableCell
                        align="right"
                        sx={{
                          minWidth:
                            130,
                          fontWeight:
                            800,
                        }}
                      >
                        Actions
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {
                      props
                        .response
                        .items
                        .map(
                          row => {
                            const id =
                              text(
                                row.id,
                                '',
                              )

                            return (
                              <TableRow
                                key={
                                  id ||
                                  text(
                                    row.displayName,
                                  )
                                }
                                hover
                                selected={
                                  id
                                    ? selected.has(
                                        id,
                                      )
                                    : false
                                }
                                sx={{
                                  '&:last-child td':
                                    {
                                      borderBottom:
                                        0,
                                    },
                                }}
                              >
                                <TableCell
                                  padding="checkbox"
                                >
                                  <Checkbox
                                    size="small"
                                    checked={
                                      id
                                        ? selected.has(
                                            id,
                                          )
                                        : false
                                    }
                                    disabled={
                                      !id
                                    }
                                    onChange={() =>
                                      id &&
                                      toggleOne(
                                        id,
                                      )
                                    }
                                    slotProps={{ input: { 'aria-label':
                                        `Select ${text(
                                          row.displayName,
                                          'user',
                                        )}`, } }}
                                  />
                                </TableCell>

                                <TableCell>
                                  <Button
                                      type="button"
                                      variant="text"
                                      onClick={() =>
                                        props.onOpenRecord(
                                          row,
                                        )
                                      }
                                      sx={{
                                        p:
                                          0,
                                        minWidth:
                                          0,
                                        textTransform:
                                          'none',
                                        color:
                                          'inherit',
                                        justifyContent:
                                          'flex-start',
                                        textAlign:
                                          'left',
                                      }}
                                    >
                                      <UserIdentity
                                        row={
                                          row
                                        }
                                      />
                                    </Button>
                                </TableCell>

                                {
                                  visibleColumns.has(
                                    'status',
                                  ) && (
                                    <TableCell>
                                      <StatusChip
                                        row={
                                          row
                                        }
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'access',
                                  ) && (
                                    <TableCell>
                                      <AccessChip
                                        row={
                                          row
                                        }
                                        onOpenPrivileged={() =>
                                          props.onOpenRecord(
                                            row,
                                            'privileged-access',
                                          )
                                        }
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'groups',
                                  ) && (
                                    <TableCell>
                                      <GroupsChip
                                        row={
                                          row
                                        }
                                        onOpenGroups={() =>
                                          props.onOpenRecord(
                                            row,
                                            'groups',
                                          )
                                        }
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'lastSignIn',
                                  ) && (
                                    <TableCell>
                                      <Typography
                                        variant="body2"
                                        color="text.secondary"
                                      >
                                        {
                                          relativeDateLabel(
                                            row.lastSignInAtUtc,
                                          )
                                        }
                                      </Typography>
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'risk',
                                  ) && (
                                    <TableCell>
                                      <ReviewChip
                                        row={
                                          row
                                        }
                                      />
                                    </TableCell>
                                  )
                                }

                                <TableCell
                                  align="right"
                                >
                                  <Stack
                                    direction="row"
                                    spacing={0.25}
                                    sx={{
                                      justifyContent:
                                        'flex-end',
                                      alignItems:
                                        'center',
                                    }}
                                  >
                                    <Button
                                      size="small"
                                      variant="outlined"
                                      onClick={() =>
                                        props.onOpenRecord(
                                          row,
                                        )
                                      }
                                    >
                                      View
                                    </Button>

                                    <IconButton
                                      size="small"
                                      aria-label={
                                        `More actions for ${text(
                                          row.displayName,
                                          'user',
                                        )}`
                                      }
                                      onClick={
                                        event =>
                                          openRowMenu(
                                            event,
                                            row,
                                          )
                                      }
                                    >
                                      <MoreVertRoundedIcon fontSize="small" />
                                    </IconButton>
                                  </Stack>
                                </TableCell>
                              </TableRow>
                            )
                          },
                        )
                    }

                    {
                      props
                        .response
                        .items
                        .length ===
                        0 && (
                        <TableRow>
                          <TableCell
                            colSpan={
                              visibleColumns.size +
                              3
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
                              No users match the active filters.
                            </Typography>
                          </TableCell>
                        </TableRow>
                      )
                    }
                  </TableBody>
                </Table>
              </TableContainer>
            )
            : (
              <Box
                sx={{
                  p:
                    2,
                  display:
                    'grid',
                  gridTemplateColumns: {
                    xs:
                      '1fr',
                    sm:
                      'repeat(2, minmax(0, 1fr))',
                    lg:
                      'repeat(3, minmax(0, 1fr))',
                    xl:
                      'repeat(4, minmax(0, 1fr))',
                  },
                  gap:
                    1.25,
                }}
              >
                {
                  props
                    .response
                    .items
                    .map(
                      row => {
                        const id =
                          text(
                            row.id,
                            '',
                          )

                        return (
                          <Card
                            key={
                              id ||
                              text(
                                row.displayName,
                              )
                            }
                            variant="outlined"
                            sx={{
                              borderRadius:
                                2,
                              minWidth:
                                0,
                            }}
                          >
                            <CardContent
                              sx={{
                                p:
                                  2,
                                '&:last-child': {
                                  pb:
                                    2,
                                },
                              }}
                            >
                              <Stack
                                direction="row"
                                spacing={1}
                                sx={{
                                  alignItems:
                                    'flex-start',
                                }}
                              >
                                <Checkbox
                                  size="small"
                                  checked={
                                    id
                                      ? selected.has(
                                          id,
                                        )
                                      : false
                                  }
                                  disabled={
                                    !id
                                  }
                                  onChange={() =>
                                    id &&
                                    toggleOne(
                                      id,
                                    )
                                  }
                                  sx={{
                                    mt:
                                      -0.5,
                                    ml:
                                      -0.75,
                                  }}
                                />

                                <Box
                                  sx={{
                                    flex:
                                      1,
                                    minWidth:
                                      0,
                                  }}
                                >
                                  <Button
                                      type="button"
                                      variant="text"
                                      onClick={() =>
                                        props.onOpenRecord(
                                          row,
                                        )
                                      }
                                      sx={{
                                        p:
                                          0,
                                        minWidth:
                                          0,
                                        textTransform:
                                          'none',
                                        color:
                                          'inherit',
                                        justifyContent:
                                          'flex-start',
                                        textAlign:
                                          'left',
                                      }}
                                    >
                                      <UserIdentity
                                        row={
                                          row
                                        }
                                      />
                                    </Button>
                                </Box>
                              </Stack>

                              <Stack
                                direction="row"
                                spacing={0.75}
                                useFlexGap
                                sx={{
                                  mt:
                                    1.5,
                                  flexWrap:
                                    'wrap',
                                }}
                              >
                                <StatusChip
                                  row={
                                    row
                                  }
                                />

                                <AccessChip
                                        row={
                                          row
                                        }
                                        onOpenPrivileged={() =>
                                          props.onOpenRecord(
                                            row,
                                            'privileged-access',
                                          )
                                        }
                                      />

                                <GroupsChip
                                        row={
                                          row
                                        }
                                        onOpenGroups={() =>
                                          props.onOpenRecord(
                                            row,
                                            'groups',
                                          )
                                        }
                                      />
                              </Stack>

                              <Stack
                                spacing={0.75}
                                sx={{
                                  mt:
                                    1.5,
                                }}
                              >
                                <Stack
                                  direction="row"
                                  sx={{
                                    justifyContent:
                                      'space-between',
                                    gap:
                                      1,
                                  }}
                                >
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    Last sign-in
                                  </Typography>

                                  <Typography
                                    variant="caption"
                                    sx={{
                                      fontWeight:
                                        650,
                                      textAlign:
                                        'right',
                                    }}
                                  >
                                    {
                                      relativeDateLabel(
                                        row.lastSignInAtUtc,
                                      )
                                    }
                                  </Typography>
                                </Stack>

                                <Stack
                                  direction="row"
                                  sx={{
                                    justifyContent:
                                      'space-between',
                                    gap:
                                      1,
                                    alignItems:
                                      'center',
                                  }}
                                >
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    Review
                                  </Typography>

                                  <ReviewChip
                                    row={
                                      row
                                    }
                                  />
                                </Stack>
                              </Stack>

                              <Button
                                fullWidth
                                size="small"
                                variant="outlined"
                                sx={{
                                  mt:
                                    1.75,
                                }}
                                onClick={() =>
                                  props.onOpenRecord(
                                    row,
                                  )
                                }
                              >
                                View
                              </Button>
                            </CardContent>
                          </Card>
                        )
                      },
                    )
                }

                {
                  props
                    .response
                    .items
                    .length ===
                    0 && (
                    <Box
                      sx={{
                        py:
                          5,
                        textAlign:
                          'center',
                        gridColumn:
                          '1 / -1',
                      }}
                    >
                      <Typography
                        variant="body2"
                        color="text.secondary"
                      >
                        No users match the active filters.
                      </Typography>
                    </Box>
                  )
                }
              </Box>
            )
        }

        <Menu
          anchorEl={
            rowMenu
              ?.anchor ??
            null
          }
          open={
            Boolean(
              rowMenu,
            )
          }
          onClose={() =>
            setRowMenu(
              null,
            )
          }
        >
          <MenuItem
            onClick={() => {
              if (
                rowMenu
              ) {
                props.onOpenRecord(
                  rowMenu.row,
                )
              }

              setRowMenu(
                null,
              )
            }}
          >
            View user
          </MenuItem>

          {
            rowMenu &&
            (
              count(
                rowMenu
                  .row
                  .privilegedRoleCount,
              ) ??
              0
            ) >
              0 && (
              <MenuItem
                onClick={() => {
                  props.onOpenRecord(
                    rowMenu.row,
                    'privileged-access',
                  )

                  setRowMenu(
                    null,
                  )
                }}
              >
                Open privileged access
              </MenuItem>
            )
          }

          {
            rowMenu &&
            text(
              rowMenu
                .row
                .reviewStatus,
              '',
            ) && (
              <MenuItem
                onClick={() => {
                  props.onOpenRecord(
                    rowMenu.row,
                    'reviews',
                  )

                  setRowMenu(
                    null,
                  )
                }}
              >
                Open reviews
              </MenuItem>
            )
          }
        </Menu>

        <TablePagination
          component="div"
          count={
            props
              .response
              .totalCount
          }
          page={
            Math.max(
              props
                .response
                .page -
                1,
              0,
            )
          }
          rowsPerPage={
            props
              .response
              .pageSize
          }
          rowsPerPageOptions={
            [
              10,
              25,
              50,
              100,
            ]
          }
          onPageChange={
            (
              _event,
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
    </Stack>
  )
}