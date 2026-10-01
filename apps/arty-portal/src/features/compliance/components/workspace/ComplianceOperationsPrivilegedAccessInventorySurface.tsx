import AdminPanelSettingsRoundedIcon
  from '@mui/icons-material/AdminPanelSettingsRounded'
import CheckCircleRoundedIcon
  from '@mui/icons-material/CheckCircleRounded'
import DownloadRoundedIcon
  from '@mui/icons-material/DownloadRounded'
import GridViewRoundedIcon
  from '@mui/icons-material/GridViewRounded'
import KeyRoundedIcon
  from '@mui/icons-material/KeyRounded'
import MoreVertRoundedIcon
  from '@mui/icons-material/MoreVertRounded'
import PersonRoundedIcon
  from '@mui/icons-material/PersonRounded'
import ScheduleRoundedIcon
  from '@mui/icons-material/ScheduleRounded'
import SecurityRoundedIcon
  from '@mui/icons-material/SecurityRounded'
import ViewColumnRoundedIcon
  from '@mui/icons-material/ViewColumnRounded'
import ViewListRoundedIcon
  from '@mui/icons-material/ViewListRounded'
import WarningAmberRoundedIcon
  from '@mui/icons-material/WarningAmberRounded'

import {
  Box,
  Button,
  Card,
  CardActionArea,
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

import ComplianceOperationsInventoryMetricCard from './ComplianceOperationsInventoryMetricCard'

import type {
  ComplianceOperationsInventoryListResponse,
} from '../../../../services/api/complianceOperationsInventory'

import type {
  ComplianceInventoryQueryState,
} from '../../models/complianceOperationsInventoryWorkspaceModel'

type PrivilegedRow =
  ComplianceOperationsInventoryListResponse['items'][number]

type PrivilegedColumn =
  | 'role'
  | 'state'
  | 'path'
  | 'scope'
  | 'group'
  | 'pim'
  | 'lastObserved'
  | 'risk'

type PrivilegedViewMode =
  | 'list'
  | 'grid'

type MetricKey =
  | 'users'
  | 'assignments'
  | 'active'
  | 'eligible'
  | 'pim'
  | 'pending'

type MetricDefinition = {
  key: MetricKey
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
  selected: boolean
  patch: Partial<ComplianceInventoryQueryState>
}

type ColumnDefinition = {
  key: PrivilegedColumn
  label: string
  sort?: string
}

type Props = {
  response:
    ComplianceOperationsInventoryListResponse
  state:
    ComplianceInventoryQueryState
  canExport:
    boolean
  onOpenRecord:
    (
      row: PrivilegedRow,
      tab?: string,
    ) => void
  onFilter:
    (
      patch:
        Partial<ComplianceInventoryQueryState>,
    ) => void
  onSort:
    (field: string) => void
  onPage:
    (page: number) => void
  onPageSize:
    (pageSize: number) => void
}

const allColumns:
  readonly ColumnDefinition[] = [
    {
      key:
        'role',
      label:
        'Role',
      sort:
        'role',
    },
    {
      key:
        'state',
      label:
        'State',
      sort:
        'state',
    },
    {
      key:
        'path',
      label:
        'Path',
      sort:
        'path',
    },
    {
      key:
        'scope',
      label:
        'Scope',
      sort:
        'scope',
    },
    {
      key:
        'group',
      label:
        'Group / Source',
    },
    {
      key:
        'pim',
      label:
        'PIM',
    },
    {
      key:
        'lastObserved',
      label:
        'Last Observed',
      sort:
        'lastseen',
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
  return (
    typeof value ===
      'string' &&
    value.trim().length >
      0
  )
    ? value.trim()
    : fallback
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

function bool(
  value: unknown,
) {
  return value ===
    true
}

function dateLabel(
  value: unknown,
) {
  if (
    typeof value !==
      'string'
  ) {
    return '—'
  }

  const parsed =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return '—'
  }

  return parsed.toLocaleString(
    undefined,
    {
      dateStyle:
        'medium',
      timeStyle:
        'short',
    },
  )
}

function assignmentId(
  row:
    PrivilegedRow,
) {
  return text(
    row.assignmentId,
    'missing-assignment-id',
  )
}

function userName(
  row:
    PrivilegedRow,
) {
  return text(
    row.userDisplayName,
    text(
      row.userPrincipalName,
      'Unavailable user',
    ),
  )
}

function scopeLabel(
  row:
    PrivilegedRow,
) {
  return text(
    row.scopeDisplayName,
    text(
      row.scopeType,
      'Tenant',
    ),
  )
}

function groupSourceLabel(
  row:
    PrivilegedRow,
) {
  const path =
    text(
      row.assignmentPath,
      '',
    )

  if (
    path !==
      'GroupBased'
  ) {
    return '—'
  }

  if (
    row.groupDetailsVisible ===
      false
  ) {
    return 'Restricted'
  }

  return text(
    row.groupDisplayName,
    'Group',
  )
}

function pathLabel(
  row:
    PrivilegedRow,
) {
  const path =
    text(
      row.assignmentPath,
      'Unknown',
    )

  return path ===
    'GroupBased'
    ? 'Group'
    : path
}

function StateChip(
  props: {
    value:
      unknown
  },
) {
  const value =
    text(
      props.value,
      'Unknown',
    )

  if (
    value ===
      'Active'
  ) {
    return (
      <Chip
        size="small"
        label="Active"
        color="success"
        variant="outlined"
      />
    )
  }

  if (
    value ===
      'Eligible'
  ) {
    return (
      <Chip
        size="small"
        label="Eligible"
        color="info"
        variant="outlined"
      />
    )
  }

  return (
    <Chip
      size="small"
      label={value}
      variant="outlined"
    />
  )
}

function PathChip(
  props: {
    row:
      PrivilegedRow
  },
) {
  const value =
    pathLabel(
      props.row,
    )

  return (
    <Chip
      size="small"
      label={value}
      color={
        value ===
          'Direct'
          ? 'info'
          : value ===
              'Group'
            ? 'secondary'
            : 'default'
      }
      variant="outlined"
    />
  )
}

function ReviewChip(
  props: {
    row:
      PrivilegedRow
  },
) {
  const pending =
    count(
      props
        .row
        .pendingReviewCount,
    )

  if (
    props
      .row
      .pendingReviewCount ===
      null
  ) {
    return (
      <Chip
        size="small"
        label="Restricted"
        variant="outlined"
      />
    )
  }

  if (
    pending !==
      null &&
    pending >
      0
  ) {
    return (
      <Chip
        size="small"
        label={
          pending ===
            1
            ? 'Needs review'
            : `${pending.toLocaleString()} reviews`
        }
        color="warning"
        variant="outlined"
      />
    )
  }

  if (
    text(
      props
        .row
        .assignmentPath,
      '',
    ) ===
      'GroupBased'
  ) {
    return (
      <Chip
        size="small"
        label="Group inherited"
        color="info"
        variant="outlined"
      />
    )
  }

  if (
    bool(
      props
        .row
        .isPimAssignment,
    )
  ) {
    return (
      <Chip
        size="small"
        label="PIM"
        color="secondary"
        variant="outlined"
      />
    )
  }

  return (
    <Chip
      size="small"
      label="Review clear"
      color="success"
      variant="outlined"
    />
  )
}

function BaselineIndicator() {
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
        color="default"
        label="Baseline pending"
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

function MetricCard(
  props: {
    metric:
      MetricDefinition
    onClick:
      () => void
  },
) {
  return (
    <ComplianceOperationsInventoryMetricCard
      ariaLabel={
        `${props.metric.label}: ${
          props.metric.value ===
            null
            ? 'Restricted'
            : props.metric.value
              .toLocaleString()
        }`
      }
      label={
        props.metric.label
      }
      value={
        props.metric.value
      }
      detail={
        props.metric.detail
      }
      indicator={
        <BaselineIndicator />
      }
      icon={
        props.metric.icon
      }
      accent={
        props.metric.accent
      }
      pressed={
        props.metric.selected
      }
      onClick={
        props.onClick
      }
    />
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

  return `"${rendered.replaceAll(
    '"',
    '""',
  )}"`
}

function exportCurrentPage(
  response:
    ComplianceOperationsInventoryListResponse,
) {
  const header = [
    'User',
    'UPN',
    'Role',
    'State',
    'Path',
    'Scope',
    'Group / Source',
    'PIM',
    'Last Observed',
    'Pending Review Count',
  ]

  const rows =
    response
      .items
      .map(
        row => [
          row.userDisplayName,
          row.userPrincipalName,
          row.roleDisplayName,
          row.assignmentState,
          pathLabel(
            row,
          ),
          scopeLabel(
            row,
          ),
          groupSourceLabel(
            row,
          ),
          bool(
            row.isPimAssignment,
          )
            ? 'Yes'
            : 'No',
          row.lastObservedAtUtc,
          row.pendingReviewCount,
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
    `arty-privileged-access-page-${response.page}-${new Date()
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
  ComplianceOperationsPrivilegedAccessInventorySurface(
    props:
      Props,
  ) {
  // STEP240_PRIVILEGED_ACCESS_INTERACTIVE_MOCKUP_ALIGNMENT

  const summary =
    props
      .response
      .summary

  const privilegedUsers =
    count(
      summary
        .distinctPrivilegedUsers,
    )

  const directUsers =
    count(
      summary
        .directPrivilegedUsers,
    )

  const groupBasedUsers =
    count(
      summary
        .groupBasedPrivilegedUsers,
    )

  const assignments =
    count(
      summary
        .totalAssignments,
    )

  const active =
    count(
      summary
        .activeAssignments,
    )

  const eligible =
    count(
      summary
        .eligibleAssignments,
    )

  const pim =
    count(
      summary
        .pimAssignments,
    )

  const pending =
    count(
      summary
        .pendingReviewAssignments,
    )

  const pendingRestricted =
    summary
      .pendingReviewAssignments ===
      null

  const assignmentState =
    props
      .state
      .filters
      .assignmentStates ??
    ''

  const noFocusedFilters =
    !props
      .state
      .pendingReviewOnly &&
    !props
      .state
      .focusOnly &&
    !assignmentState &&
    !props
      .state
      .filters
      .assignmentPaths

  const userPathDetail =
    directUsers ===
      null ||
    groupBasedUsers ===
      null
      ? 'Current privileged identities'
      : `${directUsers.toLocaleString()} direct \u00B7 ${groupBasedUsers.toLocaleString()} group based`

  const metrics =
    useMemo(
      () => {
        const values:
          readonly MetricDefinition[] = [
        {
          key:
            'users',
          label:
            'Privileged Users',
          value:
            privilegedUsers,
          detail:
            userPathDetail,
          icon:
            <PersonRoundedIcon fontSize="small" />,
          accent:
            'info.main',
          selected:
            false,
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            filters:
              {},
            page:
              1,
          },
        },
        {
          key:
            'assignments',
          label:
            'Assignments',
          value:
            assignments,
          detail:
            'Across tenant and role scopes',
          icon:
            <KeyRoundedIcon fontSize="small" />,
          accent:
            'secondary.main',
          selected:
            noFocusedFilters,
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            filters:
              {},
            page:
              1,
          },
        },
        {
          key:
            'active',
          label:
            'Active',
          value:
            active,
          detail:
            active ===
              assignments &&
            active !==
              null
              ? 'All assignments currently active'
              : 'Current active role assignments',
          icon:
            <CheckCircleRoundedIcon fontSize="small" />,
          accent:
            'success.main',
          selected:
            assignmentState ===
              'Active' &&
            !props
              .state
              .pendingReviewOnly &&
            !props
              .state
              .focusOnly,
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            filters: {
              assignmentStates:
                'Active',
            },
            page:
              1,
          },
        },
        {
          key:
            'eligible',
          label:
            'Eligible',
          value:
            eligible,
          detail:
            eligible ===
              0
              ? 'No eligible assignments pending'
              : 'Eligible privileged assignments',
          icon:
            <ScheduleRoundedIcon fontSize="small" />,
          accent:
            'info.main',
          selected:
            assignmentState ===
              'Eligible' &&
            !props
              .state
              .pendingReviewOnly &&
            !props
              .state
              .focusOnly,
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            filters: {
              assignmentStates:
                'Eligible',
            },
            page:
              1,
          },
        },
        {
          key:
            'pim',
          label:
            'PIM',
          value:
            pim,
          detail:
            pim ===
              0
              ? 'No privileged identity management roles'
              : 'Privileged identity management assignments',
          icon:
            <SecurityRoundedIcon fontSize="small" />,
          accent:
            'error.main',
          selected:
            props
              .state
              .focusOnly,
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              true,
            filters:
              {},
            page:
              1,
          },
        },
        {
          key:
            'pending',
          label:
            'Pending Review',
          value:
            pendingRestricted
              ? null
              : pending,
          detail:
            pendingRestricted
              ? 'Restricted by Change Review permission'
              : pending ===
                  0
                ? 'No privileged assignments require review'
                : 'Privileged assignments requiring governance review',
          icon:
            <WarningAmberRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
          selected:
            props
              .state
              .pendingReviewOnly,
          patch: {
            pendingReviewOnly:
              true,
            focusOnly:
              false,
            filters:
              {},
            page:
              1,
          },
        },
        ]

        return values
      },
      [
        active,
        assignmentState,
        assignments,
        eligible,
        noFocusedFilters,
        pending,
        pendingRestricted,
        pim,
        privilegedUsers,
        props.state.focusOnly,
        props.state.pendingReviewOnly,
        userPathDetail,
      ],
    )

  const [
    visibleColumns,
    setVisibleColumns,
  ] =
    useState<
      ReadonlySet<PrivilegedColumn>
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
    columnsAnchor,
    setColumnsAnchor,
  ] =
    useState<
      HTMLElement | null
    >(
      null,
    )

  const [
    rowMenu,
    setRowMenu,
  ] =
    useState<{
      anchor: HTMLElement
      row: PrivilegedRow
    } | null>(
      null,
    )

  const [
    selectedIds,
    setSelectedIds,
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
    useState<
      PrivilegedViewMode
    >(
      'list',
    )

  const visible =
    useMemo(
      () =>
        allColumns.filter(
          column =>
            visibleColumns.has(
              column.key,
            ),
        ),
      [
        visibleColumns,
      ],
    )

  const currentIds =
    useMemo(
      () =>
        props
          .response
          .items
          .map(
            assignmentId,
          ),
      [
        props.response.items,
      ],
    )

  const allSelected =
    currentIds.length >
      0 &&
    currentIds.every(
      id =>
        selectedIds.has(
          id,
        ),
    )

  const someSelected =
    currentIds.some(
      id =>
        selectedIds.has(
          id,
        ),
    )

  function toggleAll(
    checked: boolean,
  ) {
    setSelectedIds(
      checked
        ? new Set(
          currentIds,
        )
        : new Set(),
    )
  }

  function toggleOne(
    id: string,
    checked: boolean,
  ) {
    setSelectedIds(
      current => {
        const next =
          new Set(
            current,
          )

        if (
          checked
        ) {
          next.add(
            id,
          )
        }
        else {
          next.delete(
            id,
          )
        }

        return next
      },
    )
  }

  function openMenu(
    event:
      MouseEvent<HTMLElement>,
    row:
      PrivilegedRow,
  ) {
    event.stopPropagation()

    setRowMenu({
      anchor:
        event.currentTarget,
      row,
    })
  }

  function sortableHeader(
    column:
      ColumnDefinition,
  ) {
    if (
      !column.sort
    ) {
      return (
        <TableCell
          key={
            column.key
          }
          sx={{
            whiteSpace:
              'nowrap',
            fontWeight:
              800,
          }}
        >
          {
            column.label
          }
        </TableCell>
      )
    }

    return (
      <TableCell
        key={
          column.key
        }
        sortDirection={
          props
            .state
            .sort ===
            column.sort
            ? props
              .state
              .direction
            : false
        }
        sx={{
          whiteSpace:
            'nowrap',
          fontWeight:
            800,
        }}
      >
        <TableSortLabel
          active={
            props
              .state
              .sort ===
            column.sort
          }
          direction={
            props
              .state
              .sort ===
            column.sort
              ? props
                .state
                .direction
              : 'asc'
          }
          onClick={() =>
            props.onSort(
              column.sort!,
            )
          }
        >
          {
            column.label
          }
        </TableSortLabel>
      </TableCell>
    )
  }

  function cell(
    row:
      PrivilegedRow,
    column:
      PrivilegedColumn,
  ) {
    switch (
      column
    ) {
      case 'role':
        return (
          <Typography
            variant="body2"
            sx={{
              fontWeight:
                600,
            }}
          >
            {
              text(
                row.roleDisplayName,
                text(
                  row.roleStableKey,
                ),
              )
            }
          </Typography>
        )

      case 'state':
        return (
          <StateChip
            value={
              row.assignmentState
            }
          />
        )

      case 'path':
        return (
          <PathChip
            row={row}
          />
        )

      case 'scope':
        return scopeLabel(
          row,
        )

      case 'group':
        return groupSourceLabel(
          row,
        )

      case 'pim':
        return (
          <Typography
            variant="body2"
          >
            {
              bool(
                row.isPimAssignment,
              )
                ? 'Yes'
                : 'No'
            }
          </Typography>
        )

      case 'lastObserved':
        return dateLabel(
          row.lastObservedAtUtc,
        )

      case 'risk':
        return (
          <ReviewChip
            row={row}
          />
        )

      default:
        return '—'
    }
  }

  const pendingHeader =
    pendingRestricted
      ? 'pending review restricted'
      : `${(
        pending ??
        0
      ).toLocaleString()} pending review`

  return (
    <Stack
      spacing={1.5}
    >
      <Box
        sx={{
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
                onClick={() =>
                  props.onFilter(
                    metric.patch,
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
          overflow:
            'hidden',
          borderRadius:
            2.5,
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
              1.5,
            py:
              1,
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
            } assignments {' \u00B7 '} {
              /* STEP240R9D_PRIVILEGED_SEPARATOR_ENCODING */
              pendingHeader
            }
          </Typography>

          <Stack
            direction="row"
            spacing={0.75}
            sx={{
              alignItems:
                'center',
              flexWrap:
                'wrap',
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
            >
              Export
            </Button>

            <Paper
              variant="outlined"
              sx={{
                display:
                  'flex',
                p:
                  0.25,
                borderRadius:
                  1.5,
              }}
            >
              <Tooltip title="List view">
                <IconButton
                  size="small"
                  aria-label="List view"
                  color={
                    viewMode ===
                      'list'
                      ? 'primary'
                      : 'default'
                  }
                  onClick={() =>
                    setViewMode(
                      'list',
                    )
                  }
                  sx={{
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
                  color={
                    viewMode ===
                      'grid'
                      ? 'primary'
                      : 'default'
                  }
                  onClick={() =>
                    setViewMode(
                      'grid',
                    )
                  }
                  sx={{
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
            </Paper>
          </Stack>
        </Stack>

        {
          viewMode ===
            'list'
            ? (
              <TableContainer
                sx={{
                  overflowX:
                    'auto',
                }}
              >
                <Table
                  stickyHeader
                  size="small"
                  aria-label="Privileged Access inventory"
                  sx={{
                    minWidth:
                      1260,
                  }}
                >
                  <TableHead>
                    <TableRow>
                      <TableCell
                        padding="checkbox"
                      >
                        <Checkbox
                          size="small"
                          checked={
                            allSelected
                          }
                          indeterminate={
                            !allSelected &&
                            someSelected
                          }
                          onChange={
                            event =>
                              toggleAll(
                                event
                                  .target
                                  .checked,
                              )
                          }
                          slotProps={{
                            input: {
                              'aria-label':
                                'Select all privileged assignments on this page',
                            },
                          }}
                        />
                      </TableCell>

                      <TableCell
                        sx={{
                          whiteSpace:
                            'nowrap',
                          fontWeight:
                            800,
                        }}
                      >
                        User
                      </TableCell>

                      {
                        visible.map(
                          sortableHeader,
                        )
                      }

                      <TableCell
                        align="right"
                        sx={{
                          whiteSpace:
                            'nowrap',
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
                              assignmentId(
                                row,
                              )

                            return (
                              <TableRow
                                hover
                                key={id}
                              >
                                <TableCell
                                  padding="checkbox"
                                >
                                  <Checkbox
                                    size="small"
                                    checked={
                                      selectedIds.has(
                                        id,
                                      )
                                    }
                                    onChange={
                                      event =>
                                        toggleOne(
                                          id,
                                          event
                                            .target
                                            .checked,
                                        )
                                    }
                                    slotProps={{
                                      input: {
                                        'aria-label':
                                          `Select ${userName(
                                            row,
                                          )} privileged assignment`,
                                      },
                                    }}
                                  />
                                </TableCell>

                                <TableCell
                                  sx={{
                                    minWidth:
                                      190,
                                  }}
                                >
                                  <Stack
                                    spacing={0.15}
                                  >
                                    <Typography
                                      variant="body2"
                                      sx={{
                                        fontWeight:
                                          700,
                                      }}
                                    >
                                      {
                                        userName(
                                          row,
                                        )
                                      }
                                    </Typography>

                                    {
                                      text(
                                        row.userPrincipalName,
                                        '',
                                      ) && (
                                        <Typography
                                          variant="caption"
                                          color="text.secondary"
                                        >
                                          {
                                            text(
                                              row.userPrincipalName,
                                            )
                                          }
                                        </Typography>
                                      )
                                    }
                                  </Stack>
                                </TableCell>

                                {
                                  visible.map(
                                    column => (
                                      <TableCell
                                        key={
                                          column.key
                                        }
                                        sx={{
                                          whiteSpace:
                                            column.key ===
                                              'role' ||
                                            column.key ===
                                              'group'
                                              ? 'normal'
                                              : 'nowrap',
                                        }}
                                      >
                                        {
                                          cell(
                                            row,
                                            column.key,
                                          )
                                        }
                                      </TableCell>
                                    ),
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
                                    }}
                                  >
                                    <Button
                                      size="small"
                                      variant="text"
                                      onClick={() =>
                                        props.onOpenRecord(
                                          row,
                                        )
                                      }
                                    >
                                      View
                                    </Button>

                                    <Tooltip title="Actions">
                                      <IconButton
                                        size="small"
                                        aria-label={
                                          `Open ${userName(
                                            row,
                                          )} assignment actions`
                                        }
                                        onClick={
                                          event =>
                                            openMenu(
                                              event,
                                              row,
                                            )
                                        }
                                      >
                                        <MoreVertRoundedIcon fontSize="small" />
                                      </IconButton>
                                    </Tooltip>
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
                              visible.length +
                              3
                            }
                            align="center"
                            sx={{
                              py:
                                6,
                            }}
                          >
                            <AdminPanelSettingsRoundedIcon
                              color="disabled"
                              sx={{
                                mb:
                                  1,
                              }}
                            />

                            <Typography
                              variant="body2"
                              color="text.secondary"
                            >
                              No privileged assignments match the current filters.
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
                    1.5,
                  display:
                    'grid',
                  gridTemplateColumns: {
                    xs:
                      '1fr',
                    md:
                      'repeat(2, minmax(0, 1fr))',
                    xl:
                      'repeat(3, minmax(0, 1fr))',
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
                      row => (
                        <Card
                          key={
                            assignmentId(
                              row,
                            )
                          }
                          variant="outlined"
                          sx={{
                            borderRadius:
                              2,
                          }}
                        >
                          <CardActionArea
                            onClick={() =>
                              props.onOpenRecord(
                                row,
                              )
                            }
                          >
                            <CardContent>
                              <Stack
                                spacing={1.25}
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
                                        36,
                                      height:
                                        36,
                                      display:
                                        'grid',
                                      placeItems:
                                        'center',
                                      borderRadius:
                                        2,
                                      bgcolor:
                                        'action.hover',
                                      color:
                                        'primary.main',
                                    }}
                                  >
                                    <PersonRoundedIcon fontSize="small" />
                                  </Box>

                                  <Box
                                    sx={{
                                      minWidth:
                                        0,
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
                                        userName(
                                          row,
                                        )
                                      }
                                    </Typography>

                                    <Typography
                                      variant="body2"
                                      color="text.secondary"
                                    >
                                      {
                                        text(
                                          row.roleDisplayName,
                                          text(
                                            row.roleStableKey,
                                          ),
                                        )
                                      }
                                    </Typography>
                                  </Box>
                                </Stack>

                                <Stack
                                  direction="row"
                                  spacing={0.75}
                                  useFlexGap
                                  sx={{
                                    flexWrap:
                                      'wrap',
                                  }}
                                >
                                  <StateChip
                                    value={
                                      row.assignmentState
                                    }
                                  />

                                  <PathChip
                                    row={row}
                                  />

                                  {
                                    bool(
                                      row.isPimAssignment,
                                    ) && (
                                      <Chip
                                        size="small"
                                        label="PIM"
                                        color="secondary"
                                        variant="outlined"
                                      />
                                    )
                                  }
                                </Stack>

                                <Typography
                                  variant="body2"
                                >
                                  {
                                    scopeLabel(
                                      row,
                                    )
                                  }
                                </Typography>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {
                                    groupSourceLabel(
                                      row,
                                    )
                                  }
                                </Typography>

                                <ReviewChip
                                  row={row}
                                />
                              </Stack>
                            </CardContent>
                          </CardActionArea>
                        </Card>
                      ),
                    )
                }

                {
                  props
                    .response
                    .items
                    .length ===
                    0 && (
                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{
                        p:
                          3,
                      }}
                    >
                      No privileged assignments match the current filters.
                    </Typography>
                  )
                }
              </Box>
            )
        }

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
              props
                .response
                .page -
                1,
            )
          }
          rowsPerPage={
            props
              .response
              .pageSize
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
                Number(
                  event
                    .target
                    .value,
                ),
              )
          }
        />
      </Paper>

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
                  setVisibleColumns(
                    current => {
                      const next =
                        new Set(
                          current,
                        )

                      if (
                        next.has(
                          column.key,
                        )
                      ) {
                        next.delete(
                          column.key,
                        )
                      }
                      else {
                        next.add(
                          column.key,
                        )
                      }

                      return next
                    },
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
                />

                {
                  column.label
                }
              </MenuItem>
            ),
          )
        }
      </Menu>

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
          Open assignment
        </MenuItem>
      </Menu>
    </Stack>
  )
}