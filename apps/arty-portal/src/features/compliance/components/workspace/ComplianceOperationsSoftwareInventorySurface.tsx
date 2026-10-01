import BlockRoundedIcon
  from '@mui/icons-material/BlockRounded'
import BusinessRoundedIcon
  from '@mui/icons-material/BusinessRounded'
import DownloadRoundedIcon
  from '@mui/icons-material/DownloadRounded'
import GridViewRoundedIcon
  from '@mui/icons-material/GridViewRounded'
import Inventory2RoundedIcon
  from '@mui/icons-material/Inventory2Rounded'
import MoreVertRoundedIcon
  from '@mui/icons-material/MoreVertRounded'
import ScheduleRoundedIcon
  from '@mui/icons-material/ScheduleRounded'
import SystemUpdateAltRoundedIcon
  from '@mui/icons-material/SystemUpdateAltRounded'
import VerifiedUserRoundedIcon
  from '@mui/icons-material/VerifiedUserRounded'
import ViewColumnRoundedIcon
  from '@mui/icons-material/ViewColumnRounded'
import ViewListRoundedIcon
  from '@mui/icons-material/ViewListRounded'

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
  | 'software'
  | 'publisher'
  | 'governance'
  | 'versions'
  | 'installations'
  | 'devices'
  | 'risk'
  | 'lastObserved'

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
        'software',
      label:
        'Software',
      sort:
        'name',
    },
    {
      key:
        'publisher',
      label:
        'Publisher',
      sort:
        'publisher',
    },
    {
      key:
        'governance',
      label:
        'Governance',
      sort:
        'governance',
    },
    {
      key:
        'versions',
      label:
        'Versions',
      align:
        'center',
    },
    {
      key:
        'installations',
      label:
        'Installations',
      align:
        'center',
    },
    {
      key:
        'devices',
      label:
        'Devices',
      align:
        'center',
    },
    {
      key:
        'risk',
      label:
        'Risk / Review',
    },
    {
      key:
        'lastObserved',
      label:
        'Last Observed',
      sort:
        'lastseen',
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

function productId(
  row: Row,
) {
  return text(
    row.productId,
    'missing-product-id',
  )
}

function productName(
  row: Row,
) {
  return text(
    row.displayName,
    'Unnamed software',
  )
}

function governanceLabel(
  row: Row,
) {
  const value =
    text(
      row.governanceStatus,
      'ReviewRequired',
    )

  switch (
    value
  ) {
    case 'ReviewRequired':
      return 'Review required'
    case 'Authorized':
      return 'Authorized'
    case 'Unauthorized':
      return 'Unauthorized'
    case 'Exception':
      return 'Exception'
    default:
      return value
  }
}

function GovernanceChip(
  props: {
    row: Row
  },
) {
  const value =
    governanceLabel(
      props.row,
    )

  const color =
    value ===
      'Authorized'
      ? 'success'
      : value ===
          'Unauthorized'
        ? 'error'
        : value ===
            'Review required'
          ? 'warning'
          : 'info'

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

function RiskChip(
  props: {
    row: Row
  },
) {
  const governance =
    governanceLabel(
      props.row,
    )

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
    governance ===
    'Unauthorized'
  ) {
    return (
      <Chip
        size="small"
        label="High risk"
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
    pending !==
      null &&
    pending >
      0
  ) {
    return (
      <Chip
        size="small"
        label={
          governance ===
            'Review required'
            ? 'Needs review'
            : 'Pending review'
        }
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
    governance ===
    'Review required'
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
    governance ===
    'Authorized'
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
      label="Exception"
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
  ComplianceOperationsSoftwareInventorySurface(
    props:
      Props,
  ) {
  // STEP240_SOFTWARE_INTERACTIVE_MOCKUP_ALIGNMENT

  const summary =
    props
      .response
      .summary

  const total =
    count(
      summary.totalProducts,
    )

  const installations =
    count(
      summary.totalInstallations,
    )

  const authorized =
    count(
      summary.authorizedProducts,
    )

  const unauthorized =
    count(
      summary.unauthorizedProducts,
    )

  const pending =
    count(
      summary.pendingReviewProducts,
    )

  const publishers =
    count(
      summary.publisherCount,
    )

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
            'products',
          label:
            'Products',
          value:
            total,
          detail:
            'Current canonical software products',
          icon:
            <Inventory2RoundedIcon />,
          accent:
            '#1976d2',
          selected:
            !props
              .state
              .pendingReviewOnly &&
            !props
              .state
              .focusOnly &&
            !filters.governanceStatuses &&
            !props
              .state
              .groupBy,
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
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
            'installations',
          label:
            'Installations',
          value:
            installations,
          detail:
            'Current observed software installations',
          icon:
            <SystemUpdateAltRoundedIcon />,
          accent:
            '#2e7d32',
          selected:
            props
              .state
              .focusOnly,
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              true,
            groupBy:
              '',
            filters:
              {},
            page:
              1,
          },
        },
        {
          key:
            'authorized',
          label:
            'Authorized',
          value:
            authorized,
          detail:
            'Approved by software governance',
          icon:
            <VerifiedUserRoundedIcon />,
          accent:
            '#7b1fa2',
          selected:
            filters.governanceStatuses ===
              'Authorized',
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            groupBy:
              '',
            filters: {
              governanceStatuses:
                'Authorized',
            },
            page:
              1,
          },
        },
        {
          key:
            'unauthorized',
          label:
            'Unauthorized',
          value:
            unauthorized,
          detail:
            'Products requiring governance action',
          icon:
            <BlockRoundedIcon />,
          accent:
            '#d32f2f',
          selected:
            filters.governanceStatuses ===
              'Unauthorized',
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            groupBy:
              '',
            filters: {
              governanceStatuses:
                'Unauthorized',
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
                .pendingReviewProducts ===
              null
              ? null
              : pending,
          detail:
            summary
                .pendingReviewProducts ===
              null
              ? 'Change Review permission is required'
              : 'Products awaiting authorized governance review',
          icon:
            <ScheduleRoundedIcon />,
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
        {
          key:
            'publishers',
          label:
            'Publishers',
          value:
            publishers,
          detail:
            'Distinct normalized software publishers',
          icon:
            <BusinessRoundedIcon />,
          accent:
            '#3f51b5',
          selected:
            props
              .state
              .groupBy ===
            'publisher',
          patch: {
            pendingReviewOnly:
              false,
            focusOnly:
              false,
            groupBy:
              'publisher',
            filters:
              {},
            sort:
              'publisher',
            direction:
              'asc',
            page:
              1,
          },
        },
        ]

        return values
      },
      [
        authorized,
        filters,
        installations,
        pending,
        props.state.focusOnly,
        props.state.groupBy,
        props.state.pendingReviewOnly,
        publishers,
        summary.pendingReviewProducts,
        total,
        unauthorized,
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
        productId,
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
      'software',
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
        .pendingReviewProducts ===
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
      case 'software':
        return productName(
          row,
        )
      case 'publisher':
        return text(
          row.publisher,
          'Unknown publisher',
        )
      case 'governance':
        return governanceLabel(
          row,
        )
      case 'versions': {
        const value =
          count(
            row.versionCount,
          ) ??
          0

        return `${value.toLocaleString()} ${
          value ===
            1
            ? 'version'
            : 'versions'
        }`
      }
      case 'installations':
        return (
          count(
            row.installationCount,
          ) ??
          0
        ).toLocaleString()
      case 'devices':
        return (
          count(
            row.deviceCount,
          ) ??
          0
        ).toLocaleString()
      case 'risk':
        if (
          row.pendingReviewCount ===
          null
        ) {
          return 'Restricted'
        }

        if (
          governanceLabel(
            row,
          ) ===
          'Unauthorized'
        ) {
          return 'High risk'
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
          return governanceLabel(
            row,
          ) ===
            'Review required'
            ? 'Needs review'
            : 'Pending review'
        }

        return governanceLabel(
          row,
        ) ===
          'Authorized'
          ? 'Review clear'
          : governanceLabel(
              row,
            )
      case 'lastObserved':
        return dateLabel(
          row.lastObservedAtUtc,
        )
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
      case 'software':
        return (
          <Stack
            direction="row"
            spacing={1}
            sx={{
              alignItems:
                'center',
              minWidth:
                180,
            }}
          >
            <Box
              sx={{
                width:
                  30,
                height:
                  30,
                borderRadius:
                  1.5,
                bgcolor:
                  'action.hover',
                color:
                  'primary.main',
                display:
                  'grid',
                placeItems:
                  'center',
                flex:
                  '0 0 auto',
              }}
            >
              <Inventory2RoundedIcon fontSize="small" />
            </Box>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  700,
              }}
            >
              {
                productName(
                  row,
                )
              }
            </Typography>
          </Stack>
        )

      case 'governance':
        return (
          <GovernanceChip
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
      `arty-software-page-${props.response.page}-${new Date()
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
        aria-label="Software key metrics"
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
            } products · {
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
                  aria-label="Software inventory"
                  sx={{
                    minWidth:
                      1240,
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
                                'Select all software products on this page',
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
                              productId(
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
                                            `Select ${productName(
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
                                                'software' ||
                                              column.key ===
                                                'publisher'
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
                                            `Open ${productName(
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
                              No software products match the current filters.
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
                            productId(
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
                              {
                                renderCell(
                                  row,
                                  'software',
                                )
                              }

                              <Typography
                                variant="body2"
                                color="text.secondary"
                              >
                                {
                                  text(
                                    row.publisher,
                                    'Unknown publisher',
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
                                <GovernanceChip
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
          Open software product
        </MenuItem>
      </Menu>
    </Stack>
  )
}