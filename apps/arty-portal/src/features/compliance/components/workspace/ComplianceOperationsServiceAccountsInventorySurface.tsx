import AdminPanelSettingsRoundedIcon
  from '@mui/icons-material/AdminPanelSettingsRounded'
import BlockRoundedIcon
  from '@mui/icons-material/BlockRounded'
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
  Fragment,
  useMemo,
  useState,
  type MouseEvent,
  type ReactNode,
} from 'react'

import type {
  ComplianceOperationsInventoryListResponse,
} from '../../../../services/api/complianceOperationsInventory'

import {
  complianceInventoryAreaDefinition,
  type ComplianceInventoryQueryState,
} from '../../models/complianceOperationsInventoryWorkspaceModel'

import ComplianceOperationsInventoryMetricCard
  from './ComplianceOperationsInventoryMetricCard'

type Row =
  ComplianceOperationsInventoryListResponse['items'][number]

type ColumnKey =
  | 'account'
  | 'upn'
  | 'detection'
  | 'subtype'
  | 'privileged'
  | 'signals'
  | 'lastReviewed'
  | 'nextReview'
  | 'risk'

type ViewMode =
  | 'list'
  | 'grid'

type ColumnDefinition = Readonly<{
  key: ColumnKey
  label: string
  sort?: string
  align?: 'left' | 'right' | 'center'
}>

type MetricDefinition = Readonly<{
  key: string
  label: string
  value:
    number
    | null
  detail: string
  icon: ReactNode
  accent: string
  selected: boolean
  patch:
    Partial<ComplianceInventoryQueryState>
}>

type Props = {
  response:
    ComplianceOperationsInventoryListResponse
  state:
    ComplianceInventoryQueryState
  canExport:
    boolean
  onOpenRecord:
    (
      row: Row,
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

const columns:
  readonly ColumnDefinition[] = [
    {
      key:
        'account',
      label:
        'Account',
      sort:
        'name',
    },
    {
      key:
        'upn',
      label:
        'UPN',
    },
    {
      key:
        'detection',
      label:
        'Detection',
      sort:
        'status',
    },
    {
      key:
        'subtype',
      label:
        'Subtype',
      sort:
        'subtype',
    },
    {
      key:
        'privileged',
      label:
        'Privileged',
    },
    {
      key:
        'signals',
      label:
        'Signals',
      align:
        'center',
    },
    {
      key:
        'lastReviewed',
      label:
        'Last Reviewed',
      sort:
        'lastreviewed',
    },
    {
      key:
        'nextReview',
      label:
        'Next Review',
      sort:
        'nextreview',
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
    value.trim()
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
): boolean | null {
  return typeof value ===
    'boolean'
    ? value
    : null
}

function dateLabel(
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

function profileId(
  row: Row,
) {
  return text(
    row.profileId,
    text(
      row.complianceUserId,
      'missing-profile-id',
    ),
  )
}

function accountName(
  row: Row,
) {
  return text(
    row.displayName,
    text(
      row.userPrincipalName,
      'Unnamed account',
    ),
  )
}

function detectionLabel(
  row: Row,
) {
  const value =
    text(
      row.detectionStatus,
      'Unknown',
    )

  switch (value) {
    case 'NotServiceAccount':
      return 'Not service account'
    default:
      return value
  }
}

function DetectionChip(
  props: {
    row: Row
  },
) {
  const value =
    detectionLabel(
      props.row,
    )

  const color =
    value ===
      'Confirmed'
      ? 'success'
      : value ===
          'Likely'
        ? 'warning'
        : value ===
            'Possible'
          ? 'info'
          : 'default'

  return (
    <Chip
      size="small"
      label={
        value
      }
      color={
        color
      }
      variant="outlined"
      sx={{
        fontWeight:
          700,
      }}
    />
  )
}

function PrivilegedChip(
  props: {
    row: Row
  },
) {
  const privileged =
    bool(
      props
        .row
        .isPrivileged,
    )

  if (
    privileged ===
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

  return (
    <Chip
      size="small"
      label={
        privileged
          ? 'Yes'
          : 'No'
      }
      color={
        privileged
          ? 'error'
          : 'default'
      }
      variant="outlined"
      sx={{
        fontWeight:
          700,
      }}
    />
  )
}

function RiskChip(
  props: {
    row: Row
  },
) {
  const active =
    bool(
      props
        .row
        .isActive,
    )

  const subtype =
    text(
      props
        .row
        .subtype,
      '',
    )

  const privileged =
    bool(
      props
        .row
        .isPrivileged,
    )

  const pending =
    count(
      props
        .row
        .pendingReviewCount,
    )

  if (
    active ===
    false
  ) {
    return (
      <Chip
        size="small"
        label="Inactive"
        variant="outlined"
      />
    )
  }

  if (
    subtype ===
    'BreakGlass'
  ) {
    return (
      <Chip
        size="small"
        label="High priority"
        color="error"
        variant="outlined"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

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
        label="Needs review"
        color="warning"
        variant="outlined"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  if (
    privileged
  ) {
    return (
      <Chip
        size="small"
        label="Privileged"
        color="error"
        variant="outlined"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  if (
    detectionLabel(
      props.row,
    ) ===
    'Confirmed'
  ) {
    return (
      <Chip
        size="small"
        label="Review clear"
        color="success"
        variant="outlined"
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
      label="Review candidate"
      color="info"
      variant="outlined"
      sx={{
        fontWeight:
          700,
      }}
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

export default function
  ComplianceOperationsServiceAccountsInventorySurface(
    props:
      Props,
  ) {
  // STEP240_SERVICE_ACCOUNTS_INTERACTIVE_MOCKUP_ALIGNMENT

  const summary =
    props
      .response
      .summary

  const total =
    count(
      summary.totalProfiles,
    )

  const confirmed =
    count(
      summary
        .confirmedServiceAccounts,
    )

  const candidates =
    count(
      summary
        .candidateServiceAccounts,
    )

  const inactive =
    count(
      summary
        .inactiveProfiles,
    )

  const privileged =
    count(
      summary
        .privilegedServiceAccounts,
    )

  const pending =
    count(
      summary
        .pendingReviewProfiles,
    )

  const active =
    total !==
      null &&
    inactive !==
      null
      ? Math.max(
          0,
          total -
            inactive,
        )
      : null

  const filters =
    props
      .state
      .filters

  const metrics =
    useMemo(
      () => {
        const values:
          readonly MetricDefinition[] = [
        {
          key:
            'profiles',
          label:
            'Profiles',
          value:
            total,
          detail:
            active !==
                null &&
              inactive !==
                null
              ? `${active.toLocaleString()} active · ${inactive.toLocaleString()} inactive`
              : 'Current governed Service Account profiles',
          icon:
            <PersonRoundedIcon />,
          accent:
            '#1976d2',
          selected:
            props
              .state
              .focusOnly &&
            !filters.inactiveOnly,
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              true,
            groupBy:
              '',
            filters:
              {},
            sort:
              'name',
            direction:
              'asc',
            page:
              1,
          },
        },
        {
          key:
            'confirmed',
          label:
            'Confirmed',
          value:
            confirmed,
          detail:
            'Governed confirmed service identities',
          icon:
            <CheckCircleRoundedIcon />,
          accent:
            '#2e7d32',
          selected:
            filters.detectionStatuses ===
              'Confirmed',
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            groupBy:
              '',
            filters: {
              detectionStatuses:
                'Confirmed',
            },
            page:
              1,
          },
        },
        {
          key:
            'candidates',
          label:
            'Candidates',
          value:
            candidates,
          detail:
            'Possible or likely service identities',
          icon:
            <KeyRoundedIcon />,
          accent:
            '#7b1fa2',
          selected:
            filters.detectionStatuses ===
              'Possible,Likely',
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            groupBy:
              '',
            filters: {
              detectionStatuses:
                'Possible,Likely',
            },
            page:
              1,
          },
        },
        {
          key:
            'inactive',
          label:
            'Inactive',
          value:
            inactive,
          detail:
            'Inactive governed Service Account profiles',
          icon:
            <BlockRoundedIcon />,
          accent:
            '#d32f2f',
          selected:
            filters.inactiveOnly ===
              'true',
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              true,
            groupBy:
              '',
            filters: {
              inactiveOnly:
                'true',
            },
            page:
              1,
          },
        },
        {
          key:
            'privileged',
          label:
            'Privileged',
          value:
            privileged,
          detail:
            privileged ===
              null
              ? 'Privileged Access permission is required'
              : 'Profiles with current privileged access',
          icon:
            <AdminPanelSettingsRoundedIcon />,
          accent:
            '#d32f2f',
          selected:
            filters.privilegedOnly ===
              'true',
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            groupBy:
              '',
            filters: {
              privilegedOnly:
                'true',
            },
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
            summary
                .pendingReviewProfiles ===
              null
              ? null
              : pending,
          detail:
            summary
                .pendingReviewProfiles ===
              null
              ? 'Change Review permission is required'
              : 'Profiles requiring authorized governance review',
          icon:
            <WarningAmberRoundedIcon />,
          accent:
            '#ed6c02',
          selected:
            props
              .state
              .pendingReviewOnly,
          patch: {
            pendingReviewOnly:
              true,
            focusOnly:
              false,
            groupBy:
              '',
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
        candidates,
        confirmed,
        filters,
        inactive,
        pending,
        privileged,
        props.state.focusOnly,
        props.state.pendingReviewOnly,
        summary.pendingReviewProfiles,
        total,
      ],
    )

  const [
    visibleColumns,
    setVisibleColumns,
  ] =
    useState<
      ReadonlySet<ColumnKey>
    >(
      () =>
        new Set(
          columns.map(
            column =>
              column.key,
          ),
        ),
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
        Row
    } | null>(
      null,
    )

  const selectedColumns =
    columns.filter(
      column =>
        visibleColumns.has(
          column.key,
        ),
    )

  const currentIds =
    props
      .response
      .items
      .map(
        profileId,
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

  const definition =
    complianceInventoryAreaDefinition(
      'service-accounts',
    )

  const groupDefinition =
    definition
      .groupFields
      .find(
        value =>
          value.key ===
          props.state.groupBy,
      )

  const groupValue =
    (
      row:
        Row,
    ) =>
      groupDefinition
        ? text(
            row[
              groupDefinition
                .field
            ],
            'Not specified',
          )
        : null

  const groupStarts =
    (
      row:
        Row,
      index:
        number,
    ) => {
      if (
        !groupDefinition
      ) {
        return null
      }

      const current =
        groupValue(
          row,
        )

      if (
        index ===
        0
      ) {
        return current
      }

      const previous =
        groupValue(
          props
            .response
            .items[
              index -
                1
            ]!,
        )

      return current !==
        previous
        ? current
        : null
    }

  const pendingHeader =
    summary
        .pendingReviewProfiles ===
      null
      ? 'pending review restricted'
      : `${(
          pending ??
          0
        ).toLocaleString()} pending review`

  function toggleAll(
    checked:
      boolean,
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
    id:
      string,
    checked:
      boolean,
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
      Row,
  ) {
    event.stopPropagation()

    setRowMenu({
      anchor:
        event.currentTarget,
      row,
    })
  }

  function cellText(
    row:
      Row,
    key:
      ColumnKey,
  ) {
    switch (
      key
    ) {
      case 'account':
        return accountName(
          row,
        )
      case 'upn':
        return text(
          row.userPrincipalName,
        )
      case 'detection':
        return detectionLabel(
          row,
        )
      case 'subtype':
        return text(
          row.subtype,
        )
      case 'privileged':
        return bool(
          row.isPrivileged,
        ) ===
          null
          ? 'Restricted'
          : bool(
                row.isPrivileged,
              )
            ? 'Yes'
            : 'No'
      case 'signals':
        return (
          count(
            row.candidateSignalCount,
          ) ??
          0
        ).toLocaleString()
      case 'lastReviewed':
        return dateLabel(
          row.lastReviewedAtUtc,
        )
      case 'nextReview':
        return dateLabel(
          row.nextReviewAtUtc,
        )
      case 'risk':
        if (
          row.pendingReviewCount ===
          null
        ) {
          return 'Restricted'
        }

        if (
          text(
            row.subtype,
            '',
          ) ===
          'BreakGlass'
        ) {
          return 'High priority'
        }

        if (
          (
            count(
              row.pendingReviewCount,
            ) ??
            0
          ) >
          0
        ) {
          return 'Needs review'
        }

        if (
          bool(
            row.isPrivileged,
          )
        ) {
          return 'Privileged'
        }

        return detectionLabel(
          row,
        ) ===
          'Confirmed'
          ? 'Review clear'
          : 'Review candidate'
    }
  }

  function renderCell(
    row:
      Row,
    key:
      ColumnKey,
  ) {
    switch (
      key
    ) {
      case 'account':
        return (
          <Typography
            variant="body2"
            sx={{
              fontWeight:
                700,
            }}
          >
            {
              accountName(
                row,
              )
            }
          </Typography>
        )

      case 'detection':
        return (
          <DetectionChip
            row={
              row
            }
          />
        )

      case 'privileged':
        return (
          <PrivilegedChip
            row={
              row
            }
          />
        )

      case 'risk':
        return (
          <RiskChip
            row={
              row
            }
          />
        )

      default:
        return (
          <Typography
            variant="body2"
          >
            {
              cellText(
                row,
                key,
              )
            }
          </Typography>
        )
    }
  }

  function exportCurrentPage() {
    if (
      !props.canExport
    ) {
      return
    }

    const header =
      selectedColumns.map(
        column =>
          column.label,
      )

    const rows =
      props
        .response
        .items
        .map(
          row =>
            selectedColumns.map(
              column =>
                cellText(
                  row,
                  column.key,
                ),
            ),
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
      `arty-service-accounts-page-${props.response.page}-${new Date()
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

  return (
    <Stack
      spacing={1.5}
    >
      <Box
        aria-label="Service Accounts key metrics"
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
            1.5,
        }}
      >
        {
          metrics.map(
            metric => (
              <ComplianceOperationsInventoryMetricCard
                key={
                  metric.key
                }
                ariaLabel={
                  `${metric.label}: ${
                    metric.value ===
                      null
                      ? 'Restricted'
                      : metric.value
                        .toLocaleString()
                  }`
                }
                label={
                  metric.label
                }
                value={
                  metric.value
                }
                detail={
                  metric.detail
                }
                indicator={
                  <BaselineIndicator />
                }
                icon={
                  metric.icon
                }
                accent={
                  metric.accent
                }
                pressed={
                  metric.selected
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
            } accounts · {
              pendingHeader
            }
          </Typography>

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
              onClick={
                exportCurrentPage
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
                  aria-label="Service Accounts inventory"
                  sx={{
                    minWidth:
                      1320,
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
                                'Select all Service Accounts on this page',
                            },
                          }}
                        />
                      </TableCell>

                      {
                        selectedColumns.map(
                          column => (
                            <TableCell
                              key={
                                column.key
                              }
                              align={
                                column.align ??
                                'left'
                              }
                              sx={{
                                whiteSpace:
                                  'nowrap',
                                fontWeight:
                                  800,
                              }}
                            >
                              {
                                column.sort &&
                                !groupDefinition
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
                          (
                            row,
                            index,
                          ) => {
                            const id =
                              profileId(
                                row,
                              )

                            const group =
                              groupStarts(
                                row,
                                index,
                              )

                            return (
                              <Fragment
                                key={
                                  id
                                }
                              >
                                {
                                  group && (
                                    <TableRow>
                                      <TableCell
                                        colSpan={
                                          selectedColumns
                                            .length +
                                          2
                                        }
                                        sx={{
                                          py:
                                            0.75,
                                          bgcolor:
                                            'action.hover',
                                        }}
                                      >
                                        <Typography
                                          variant="caption"
                                          sx={{
                                            fontWeight:
                                              800,
                                          }}
                                        >
                                          {
                                            groupDefinition
                                              ?.label
                                          }: {
                                            group
                                          }
                                        </Typography>
                                      </TableCell>
                                    </TableRow>
                                  )
                                }

                                <TableRow
                                  hover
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
                                            `Select ${accountName(
                                              row,
                                            )}`,
                                        },
                                      }}
                                    />
                                  </TableCell>

                                  {
                                    selectedColumns.map(
                                      column => (
                                        <TableCell
                                          key={
                                            column.key
                                          }
                                          align={
                                            column.align ??
                                            'left'
                                          }
                                          sx={{
                                            whiteSpace:
                                              column.key ===
                                                'account' ||
                                              column.key ===
                                                'upn'
                                                ? 'normal'
                                                : 'nowrap',
                                          }}
                                        >
                                          {
                                            renderCell(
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
                                          aria-label={
                                            `Open ${accountName(
                                              row,
                                            )} actions`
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
                              </Fragment>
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
                              selectedColumns
                                .length +
                              2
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
                              No Service Accounts match the current filters.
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
                            profileId(
                              row,
                            )
                          }
                          variant="outlined"
                          sx={{
                            borderRadius:
                              2,
                          }}
                        >
                          <CardContent>
                            <Stack
                              spacing={1}
                            >
                              <Typography
                                variant="subtitle2"
                                sx={{
                                  fontWeight:
                                    800,
                                }}
                              >
                                {
                                  accountName(
                                    row,
                                  )
                                }
                              </Typography>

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

                              <Stack
                                direction="row"
                                spacing={0.75}
                                useFlexGap
                                sx={{
                                  flexWrap:
                                    'wrap',
                                }}
                              >
                                <DetectionChip
                                  row={
                                    row
                                  }
                                />

                                <PrivilegedChip
                                  row={
                                    row
                                  }
                                />

                                <RiskChip
                                  row={
                                    row
                                  }
                                />
                              </Stack>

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
                            </Stack>
                          </CardContent>
                        </Card>
                      ),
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
          Open Service Account
        </MenuItem>
      </Menu>
    </Stack>
  )
}