import AdminPanelSettingsRoundedIcon
  from '@mui/icons-material/AdminPanelSettingsRounded'
import AppsRoundedIcon
  from '@mui/icons-material/AppsRounded'
import CheckCircleRoundedIcon
  from '@mui/icons-material/CheckCircleRounded'
import DownloadRoundedIcon
  from '@mui/icons-material/DownloadRounded'
import GridViewRoundedIcon
  from '@mui/icons-material/GridViewRounded'
import GroupsRoundedIcon
  from '@mui/icons-material/GroupsRounded'
import KeyRoundedIcon
  from '@mui/icons-material/KeyRounded'
import MoreVertRoundedIcon
  from '@mui/icons-material/MoreVertRounded'
import ScheduleRoundedIcon
  from '@mui/icons-material/ScheduleRounded'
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

type GroupRow =
  ComplianceOperationsInventoryListResponse['items'][number]

type GroupMetricKey =
  | 'total'
  | 'security'
  | 'dynamic'
  | 'role'
  | 'privileged'
  | 'pending'

type GroupColumn =
  | 'type'
  | 'membership'
  | 'accessProfile'
  | 'security'
  | 'users'
  | 'privilegedAssignments'
  | 'lastObserved'
  | 'risk'

type ViewMode =
  | 'list'
  | 'grid'

type MetricDefinition = {
  key:
    GroupMetricKey
  label:
    string
  field:
    string
  icon:
    ReactNode
  accent:
    | 'success.main'
    | 'info.main'
    | 'secondary.main'
    | 'error.main'
    | 'warning.main'
  detail:
    string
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
        GroupMetricKey,
    ) => void
  onOpenRecord:
    (
      row:
        GroupRow,
      tab?: string,
    ) => void
  onSort:
    (
      field:
        string,
    ) => void
  onPage:
    (
      page:
        number,
    ) => void
  onPageSize:
    (
      pageSize:
        number,
    ) => void
}

const columns:
  ReadonlyArray<{
    key:
      GroupColumn
    label:
      string
    sort?:
      string
  }> = [
    {
      key:
        'type',
      label:
        'Type',
      sort:
        'type',
    },
    {
      key:
        'membership',
      label:
        'Membership',
      sort:
        'membership',
    },
    {
      key:
        'accessProfile',
      label:
        'Access Profile',
      sort:
        'roleassignable',
    },
    {
      key:
        'security',
      label:
        'Security',
      sort:
        'security',
    },
    {
      key:
        'users',
      label:
        'Users',
    },
    {
      key:
        'privilegedAssignments',
      label:
        'Privileged Assignments',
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
  value:
    unknown,
  fallback =
    '—',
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

function numberValue(
  value:
    unknown,
): number | null {
  return (
    typeof value ===
      'number' &&
    Number.isFinite(
      value,
    )
  )
    ? value
    : null
}

function bool(
  value:
    unknown,
) {
  return value ===
    true
}

function summaryCount(
  summary:
    ComplianceOperationsInventoryListResponse['summary'],
  field:
    string,
) {
  return numberValue(
    summary[
      field
    ],
  )
}

function titleCase(
  value:
    string,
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

function groupTypeLabel(
  value:
    unknown,
) {
  const raw =
    text(
      value,
      'Unknown',
    )

  const normalized =
    raw
      .replace(
        /[\s_-]+/g,
        '',
      )
      .toLowerCase()

  if (
    normalized ===
      'microsoft365' ||
    normalized ===
      'unified' ||
    normalized ===
      'office365'
  ) {
    return 'Microsoft 365'
  }

  if (
    normalized.includes(
      'security',
    )
  ) {
    return 'Security'
  }

  return titleCase(
    raw,
  )
}

function membershipLabel(
  value:
    unknown,
) {
  const raw =
    text(
      value,
      'Assigned',
    )

  return raw
    .toLowerCase()
    .includes(
      'dynamic',
    )
    ? 'Dynamic'
    : 'Assigned'
}

function dateLabel(
  value:
    unknown,
) {
  if (
    typeof value !==
      'string' ||
    !value.trim()
  ) {
    return '—'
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

  return new Intl.DateTimeFormat(
    undefined,
    {
      month:
        'short',
      day:
        'numeric',
      year:
        'numeric',
      hour:
        'numeric',
      minute:
        '2-digit',
    },
  ).format(
    date,
  )
}

function MetricCard(
  props: {
    metric:
      MetricDefinition
    value:
      number | null
    active:
      boolean
    onClick:
      () => void
  },
) {
  return (
    <Card
      component="button"
      type="button"
      disabled={
        props.value ===
        null
      }
      aria-label={`Filter Groups by ${props.metric.label}`}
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
            ? props
                .metric
                .accent
            : 'divider',
        borderRadius:
          2.5,
        cursor:
          props.value ===
            null
            ? 'not-allowed'
            : 'pointer',
        opacity:
          props.value ===
            null
            ? 0.6
            : 1,
        transition:
          'transform 150ms ease, box-shadow 150ms ease, border-color 150ms ease',
        '&:hover':
          props.value ===
            null
            ? {}
            : {
                transform:
                  'translateY(-2px)',
                boxShadow:
                  4,
                borderColor:
                  props
                    .metric
                    .accent,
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
            }}
          >
            {
              props
                .metric
                .label
            }
          </Typography>
        </Stack>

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
          }}
        />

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
            props.value ===
              null
              ? '—'
              : props
                  .value
                  .toLocaleString()
          }
        </Typography>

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
            props.value ===
              null
              ? 'Restricted by current permissions'
              : props
                  .metric
                  .detail
          }
        </Typography>
      </CardContent>
    </Card>
  )
}

function RiskChip(
  props: {
    row:
      GroupRow
  },
) {
  const pending =
    numberValue(
      props
        .row
        .pendingReviewCount,
    )

  const privileged =
    numberValue(
      props
        .row
        .privilegedAssignmentCount,
    )

  const roleAssignable =
    bool(
      props
        .row
        .isRoleAssignable,
    )

  const security =
    bool(
      props
        .row
        .isSecurityEnabled,
    )

  const membership =
    membershipLabel(
      props
        .row
        .membershipType,
    )

  if (
    pending !==
      null &&
    pending >
      0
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

  if (
    roleAssignable
  ) {
    return (
      <Chip
        size="small"
        color="error"
        icon={
          <KeyRoundedIcon />
        }
        label="Elevated"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  if (
    membership ===
      'Dynamic'
  ) {
    return (
      <Chip
        size="small"
        color="info"
        icon={
          <AppsRoundedIcon />
        }
        label="Dynamic"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  if (
    security
  ) {
    return (
      <Chip
        size="small"
        color="success"
        icon={
          <CheckCircleRoundedIcon />
        }
        label="Compliant"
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

function csvCell(
  value:
    unknown,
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

  return `"${rendered.replace(
    /"/g,
    '""',
  )}"`
}

function exportCurrentPage(
  response:
    ComplianceOperationsInventoryListResponse,
) {
  const header = [
    'Group',
    'Type',
    'Membership',
    'Access Profile',
    'Security',
    'Users',
    'Privileged Assignments',
    'Last Observed',
    'Risk / Review',
  ]

  const rows =
    response
      .items
      .map(
        row => [
          row.displayName,
          row.groupType,
          row.membershipType,
          bool(
            row.isRoleAssignable,
          )
            ? 'Role assignable'
            : 'Standard',
          bool(
            row.isSecurityEnabled,
          )
            ? 'Enabled'
            : 'Not enabled',
          row.userMemberCount,
          row.privilegedAssignmentCount,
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
    `arty-groups-page-${response.page}-${new Date()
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
  ComplianceOperationsGroupsInventorySurface(
    props:
      Props,
  ) {
  // STEP240_GROUPS_INTERACTIVE_MOCKUP_ALIGNMENT

  const securityCount =
    summaryCount(
      props
        .response
        .summary,
      'securityEnabledGroups',
    )

  const dynamicCount =
    summaryCount(
      props
        .response
        .summary,
      'dynamicGroups',
    )

  const metrics:
    readonly MetricDefinition[] = [
      {
        key:
          'total',
        label:
          'Total Groups',
        field:
          'totalGroups',
        icon:
          <GroupsRoundedIcon fontSize="small" />,
        accent:
          'info.main',
        detail:
          [
            securityCount ===
              null
              ? null
              : `${securityCount.toLocaleString()} security enabled`,
            dynamicCount ===
              null
              ? null
              : `${dynamicCount.toLocaleString()} dynamic`,
          ]
            .filter(
              Boolean,
            )
            .join(
              ' • ',
            ) ||
          'Current canonical group inventory',
      },
      {
        key:
          'security',
        label:
          'Security Enabled',
        field:
          'securityEnabledGroups',
        icon:
          <CheckCircleRoundedIcon fontSize="small" />,
        accent:
          'success.main',
        detail:
          'Protection enforced',
      },
      {
        key:
          'dynamic',
        label:
          'Dynamic',
        field:
          'dynamicGroups',
        icon:
          <AppsRoundedIcon fontSize="small" />,
        accent:
          'secondary.main',
        detail:
          'Rule-based membership',
      },
      {
        key:
          'role',
        label:
          'Role Assignable',
        field:
          'roleAssignableGroups',
        icon:
          <KeyRoundedIcon fontSize="small" />,
        accent:
          'info.main',
        detail:
          'Eligible for privileged roles',
      },
      {
        key:
          'privileged',
        label:
          'Privileged Groups',
        field:
          'privilegedGroups',
        icon:
          <AdminPanelSettingsRoundedIcon fontSize="small" />,
        accent:
          'error.main',
        detail:
          'Groups with elevated access',
      },
      {
        key:
          'pending',
        label:
          'Pending Review',
        field:
          'pendingReviewGroups',
        icon:
          <ScheduleRoundedIcon fontSize="small" />,
        accent:
          'warning.main',
        detail:
          'Review stale or elevated groups',
      },
    ]

  const [
    visibleColumns,
    setVisibleColumns,
  ] =
    useState<
      ReadonlySet<GroupColumn>
    >(
      () =>
        new Set(
          columns.map(
            value =>
              value.key,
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
    useState<ViewMode>(
      'list',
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
      anchor:
        HTMLElement
      row:
        GroupRow
    } | null>(
      null,
    )

  const activeMetric:
    GroupMetricKey | null =
      props.state
        .pendingReviewOnly
        ? 'pending'
        : props.state
            .focusOnly
          ? 'privileged'
          : (
              props
                .state
                .filters
                .roleAssignableOnly ??
              ''
            )
              .trim()
              .toLowerCase() ===
              'true'
            ? 'role'
            : (
                props
                  .state
                  .filters
                  .securityEnabledOnly ??
                ''
              )
                .trim()
                .toLowerCase() ===
                'true'
              ? 'security'
              : (
                  props
                    .state
                    .filters
                    .membershipTypes ??
                  ''
                )
                  .trim()
                  .toLowerCase() ===
                  'dynamic'
                ? 'dynamic'
                : 'total'

  const pageIds =
    props.response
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

  const allSelected =
    pageIds.length >
      0 &&
    pageIds.every(
      id =>
        selected.has(
          id,
        ),
    )

  const someSelected =
    !allSelected &&
    pageIds.some(
      id =>
        selected.has(
          id,
        ),
    )

  const toggleOne =
    (
      id:
        string,
    ) => {
      setSelected(
        current => {
          const next =
            new Set(
              current,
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

          return next
        },
      )
    }

  const toggleAll =
    () => {
      setSelected(
        current => {
          const next =
            new Set(
              current,
            )

          if (
            allSelected
          ) {
            for (
              const id
              of pageIds
            ) {
              next.delete(
                id,
              )
            }
          }
          else {
            for (
              const id
              of pageIds
            ) {
              next.add(
                id,
              )
            }
          }

          return next
        },
      )
    }

  const visible =
    columns.filter(
      column =>
        visibleColumns.has(
          column.key,
        ),
    )

  const pending =
    summaryCount(
      props
        .response
        .summary,
      'pendingReviewGroups',
    )

  const openMenu =
    (
      event:
        MouseEvent<
          HTMLElement
        >,
      row:
        GroupRow,
    ) => {
      event.stopPropagation()

      setRowMenu({
        anchor:
          event.currentTarget,
        row,
      })
    }

  return (
    <Stack
      spacing={1.5}
      data-testid="compliance-groups-inventory-surface"
    >
      <Box
        aria-label="Groups key metrics"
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
            metric => {
              const value =
                summaryCount(
                  props
                    .response
                    .summary,
                  metric.field,
                )

              return (
                <MetricCard
                  key={
                    metric.key
                  }
                  metric={
                    metric
                  }
                  value={
                    value
                  }
                  active={
                    activeMetric ===
                    metric.key
                  }
                  onClick={() =>
                    props.onMetricFilter(
                      metric.key,
                    )
                  }
                />
              )
            },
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
            variant="subtitle1"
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
            } {
              props
                .response
                .totalCount ===
                1
                ? 'group'
                : 'groups'
            }{
              pending ===
                null
                ? ''
                : ` • ${pending.toLocaleString()} pending review`
            }
          </Typography>

          <Stack
            direction="row"
            spacing={0.75}
            useFlexGap
            sx={{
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

            <Box
              role="group"
              aria-label="Groups display mode"
              sx={{
                display:
                  'flex',
                border:
                  1,
                borderColor:
                  'divider',
                borderRadius:
                  1.5,
              }}
            >
              <Tooltip title="List view">
                <IconButton
                  size="small"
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
                  aria-label="List view"
                >
                  <ViewListRoundedIcon />
                </IconButton>
              </Tooltip>

              <Tooltip title="Grid view">
                <IconButton
                  size="small"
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
                  aria-label="Grid view"
                >
                  <GridViewRoundedIcon />
                </IconButton>
              </Tooltip>
            </Box>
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
                  aria-label="Groups inventory"
                  sx={{
                    minWidth:
                      1380,
                  }}
                >
                  <TableHead>
                    <TableRow>
                      <TableCell
                        padding="checkbox"
                      >
                        <Checkbox
                          checked={
                            allSelected
                          }
                          indeterminate={
                            someSelected
                          }
                          onChange={
                            toggleAll
                          }
                          slotProps={{
                            input: {
                              'aria-label':
                                'Select all groups on this page',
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
                          Group
                        </TableSortLabel>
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
                                  'nowrap',
                                fontWeight:
                                  800,
                              }}
                            >
                              {
                                column.sort
                                  ? (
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
                                  )
                                  : column.label
                              }
                            </TableCell>
                          ),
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
                              text(
                                row.id,
                                '',
                              )

                            const name =
                              text(
                                row.displayName,
                                'Unnamed group',
                              )

                            const groupType =
                              groupTypeLabel(
                                row.groupType,
                              )

                            const membership =
                              membershipLabel(
                                row.membershipType,
                              )

                            const roleAssignable =
                              bool(
                                row.isRoleAssignable,
                              )

                            const security =
                              bool(
                                row.isSecurityEnabled,
                              )

                            const users =
                              numberValue(
                                row.userMemberCount,
                              )

                            const privileged =
                              numberValue(
                                row.privilegedAssignmentCount,
                              )

                            const email =
                              text(
                                row.email,
                                '',
                              )

                            const subtitle =
                              email ||
                              `${groupType} group`

                            return (
                              <TableRow
                                key={
                                  id ||
                                  name
                                }
                                hover
                                tabIndex={0}
                                role="link"
                                onClick={() =>
                                  props.onOpenRecord(
                                    row,
                                  )
                                }
                                onKeyDown={
                                  event => {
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
                                }
                                sx={{
                                  cursor:
                                    'pointer',
                                }}
                              >
                                <TableCell
                                  padding="checkbox"
                                  onClick={
                                    event =>
                                      event.stopPropagation()
                                  }
                                >
                                  <Checkbox
                                    checked={
                                      Boolean(
                                        id &&
                                        selected.has(
                                          id,
                                        ),
                                      )
                                    }
                                    disabled={
                                      !id
                                    }
                                    onChange={() => {
                                      if (
                                        id
                                      ) {
                                        toggleOne(
                                          id,
                                        )
                                      }
                                    }}
                                    slotProps={{
                                      input: {
                                        'aria-label':
                                          `Select ${name}`,
                                      },
                                    }}
                                  />
                                </TableCell>

                                <TableCell>
                                  <Stack
                                    direction="row"
                                    spacing={1}
                                    sx={{
                                      alignItems:
                                        'center',
                                      minWidth:
                                        0,
                                    }}
                                  >
                                    <Box
                                      sx={{
                                        width:
                                          32,
                                        height:
                                          32,
                                        borderRadius:
                                          2,
                                        bgcolor:
                                          'action.hover',
                                        color:
                                          'info.main',
                                        display:
                                          'grid',
                                        placeItems:
                                          'center',
                                        flex:
                                          '0 0 auto',
                                      }}
                                    >
                                      <GroupsRoundedIcon
                                        fontSize="small"
                                      />
                                    </Box>

                                    <Stack
                                      spacing={0}
                                      sx={{
                                        minWidth:
                                          0,
                                      }}
                                    >
                                      <Typography
                                        variant="body2"
                                        sx={{
                                          fontWeight:
                                            800,
                                        }}
                                      >
                                        {
                                          name
                                        }
                                      </Typography>

                                      <Typography
                                        variant="caption"
                                        color="text.secondary"
                                      >
                                        {
                                          subtitle
                                        }
                                      </Typography>
                                    </Stack>
                                  </Stack>
                                </TableCell>

                                {
                                  visibleColumns.has(
                                    'type',
                                  ) && (
                                    <TableCell>
                                      <Chip
                                        size="small"
                                        color={
                                          groupType ===
                                            'Security'
                                            ? 'secondary'
                                            : 'info'
                                        }
                                        label={
                                          groupType
                                        }
                                        sx={{
                                          fontWeight:
                                            700,
                                        }}
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'membership',
                                  ) && (
                                    <TableCell>
                                      <Chip
                                        size="small"
                                        color={
                                          membership ===
                                            'Dynamic'
                                            ? 'secondary'
                                            : 'primary'
                                        }
                                        label={
                                          membership
                                        }
                                        sx={{
                                          fontWeight:
                                            700,
                                        }}
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'accessProfile',
                                  ) && (
                                    <TableCell>
                                      <Chip
                                        size="small"
                                        color={
                                          roleAssignable
                                            ? 'info'
                                            : 'default'
                                        }
                                        label={
                                          roleAssignable
                                            ? 'Role assignable'
                                            : 'Standard'
                                        }
                                        sx={{
                                          fontWeight:
                                            700,
                                        }}
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'security',
                                  ) && (
                                    <TableCell>
                                      <Chip
                                        size="small"
                                        color={
                                          security
                                            ? 'success'
                                            : 'error'
                                        }
                                        icon={
                                          security
                                            ? <CheckCircleRoundedIcon />
                                            : <WarningAmberRoundedIcon />
                                        }
                                        label={
                                          security
                                            ? 'Enabled'
                                            : 'Not enabled'
                                        }
                                        sx={{
                                          fontWeight:
                                            700,
                                        }}
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'users',
                                  ) && (
                                    <TableCell>
                                      <Typography
                                        variant="body2"
                                      >
                                        {
                                          users ===
                                            null
                                            ? 'Restricted'
                                            : users.toLocaleString()
                                        }
                                      </Typography>
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'privilegedAssignments',
                                  ) && (
                                    <TableCell>
                                      {
                                        privileged ===
                                          null
                                          ? (
                                            <Typography
                                              variant="body2"
                                              color="text.secondary"
                                            >
                                              Restricted
                                            </Typography>
                                          )
                                          : privileged >
                                              0
                                            ? (
                                              <Button
                                                size="small"
                                                variant="text"
                                                onClick={
                                                  event => {
                                                    event.stopPropagation()

                                                    props.onOpenRecord(
                                                      row,
                                                      'privileged-access',
                                                    )
                                                  }
                                                }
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
                                                  privileged
                                                    .toLocaleString()
                                                }
                                              </Button>
                                            )
                                            : (
                                              <Typography
                                                variant="body2"
                                              >
                                                0
                                              </Typography>
                                            )
                                      }
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'lastObserved',
                                  ) && (
                                    <TableCell>
                                      <Typography
                                        variant="body2"
                                        sx={{
                                          whiteSpace:
                                            'nowrap',
                                        }}
                                      >
                                        {
                                          dateLabel(
                                            row.lastObservedAtUtc,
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
                                      <RiskChip
                                        row={
                                          row
                                        }
                                      />
                                    </TableCell>
                                  )
                                }

                                <TableCell
                                  align="right"
                                  onClick={
                                    event =>
                                      event.stopPropagation()
                                  }
                                >
                                  <Stack
                                    direction="row"
                                    spacing={0.5}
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

                                    <Tooltip title="Actions">
                                      <IconButton
                                        size="small"
                                        aria-label={`Open ${name} actions`}
                                        onClick={
                                          event =>
                                            openMenu(
                                              event,
                                              row,
                                            )
                                        }
                                      >
                                        <MoreVertRoundedIcon />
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
                            sx={{
                              py:
                                5,
                              textAlign:
                                'center',
                            }}
                          >
                            <Typography
                              variant="body2"
                              color="text.secondary"
                            >
                              No groups match the current filters.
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
                      row => {
                        const name =
                          text(
                            row.displayName,
                            'Unnamed group',
                          )

                        return (
                          <Card
                            key={
                              text(
                                row.id,
                                name,
                              )
                            }
                            variant="outlined"
                            onClick={() =>
                              props.onOpenRecord(
                                row,
                              )
                            }
                            sx={{
                              cursor:
                                'pointer',
                              borderRadius:
                                2,
                              '&:hover': {
                                bgcolor:
                                  'action.hover',
                              },
                            }}
                          >
                            <CardContent>
                              <Stack spacing={1.25}>
                                <Stack
                                  direction="row"
                                  spacing={1}
                                  sx={{
                                    alignItems:
                                      'center',
                                  }}
                                >
                                  <GroupsRoundedIcon
                                    color="primary"
                                  />

                                  <Typography
                                    variant="subtitle2"
                                    sx={{
                                      fontWeight:
                                        800,
                                    }}
                                  >
                                    {
                                      name
                                    }
                                  </Typography>
                                </Stack>

                                <Chip
                                  size="small"
                                  label={
                                    groupTypeLabel(
                                      row.groupType,
                                    )
                                  }
                                />

                                <Chip
                                  size="small"
                                  label={
                                    membershipLabel(
                                      row.membershipType,
                                    )
                                  }
                                />

                                <RiskChip
                                  row={
                                    row
                                  }
                                />
                              </Stack>
                            </CardContent>
                          </Card>
                        )
                      },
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
          columns.map(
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
          Open group
        </MenuItem>

        {
          rowMenu &&
          (
            numberValue(
              rowMenu
                .row
                .privilegedAssignmentCount,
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

        <MenuItem
          onClick={() => {
            if (
              rowMenu
            ) {
              props.onOpenRecord(
                rowMenu.row,
                'changes',
              )
            }

            setRowMenu(
              null,
            )
          }}
        >
          Open changes
        </MenuItem>
      </Menu>
    </Stack>
  )
}