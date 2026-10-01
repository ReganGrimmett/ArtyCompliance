import AdminPanelSettingsRoundedIcon
  from '@mui/icons-material/AdminPanelSettingsRounded'
import AppsRoundedIcon
  from '@mui/icons-material/AppsRounded'
import CheckCircleRoundedIcon
  from '@mui/icons-material/CheckCircleRounded'
import DevicesRoundedIcon
  from '@mui/icons-material/DevicesRounded'
import DownloadRoundedIcon
  from '@mui/icons-material/DownloadRounded'
import GridViewRoundedIcon
  from '@mui/icons-material/GridViewRounded'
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

import {
  complianceInventoryClassificationLabel,
} from '../../models/complianceOperationsInventoryPresentationModel'

type DeviceRow =
  ComplianceOperationsInventoryListResponse['items'][number]

type DeviceMetricKey =
  | 'total'
  | 'managed'
  | 'cui'
  | 'defender'
  | 'intune'
  | 'pending'

type DeviceColumn =
  | 'owner'
  | 'classification'
  | 'os'
  | 'management'
  | 'security'
  | 'compliance'
  | 'lastObserved'
  | 'risk'

type ViewMode =
  | 'list'
  | 'grid'

type MetricDefinition = {
  key:
    DeviceMetricKey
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
    (
      value:
        number,
    ) => string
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
        DeviceMetricKey,
    ) => void
  onOpenRecord:
    (
      row:
        DeviceRow,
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
      DeviceColumn
    label:
      string
    sort?:
      string
  }> = [
    {
      key:
        'owner',
      label:
        'Owner / Primary User',
    },
    {
      key:
        'classification',
      label:
        'Classification',
      sort:
        'classification',
    },
    {
      key:
        'os',
      label:
        'Operating System',
      sort:
        'os',
    },
    {
      key:
        'management',
      label:
        'Management',
    },
    {
      key:
        'security',
      label:
        'Security',
    },
    {
      key:
        'compliance',
      label:
        'Compliance',
      sort:
        'compliance',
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
    Record<
      string,
      unknown
    >,
  field:
    string,
) {
  return numberValue(
    summary[
      field
    ],
  )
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

function statusTone(
  value:
    string,
) {
  const normalized =
    value
      .toLowerCase()

  if (
    normalized.includes(
      'missing',
    ) ||
    normalized.includes(
      'noncompliant',
    ) ||
    normalized.includes(
      'non-compliant',
    ) ||
    normalized.includes(
      'failed',
    )
  ) {
    return 'error' as const
  }

  if (
    normalized.includes(
      'found',
    ) ||
    normalized.includes(
      'compliant',
    ) ||
    normalized.includes(
      'current',
    )
  ) {
    return 'success' as const
  }

  if (
    normalized.includes(
      'pending',
    ) ||
    normalized.includes(
      'review',
    ) ||
    normalized.includes(
      'inactive',
    )
  ) {
    return 'warning' as const
  }

  return 'default' as const
}

function CoverageBadge(
  props: {
    label:
      string
    status:
      string
  },
) {
  return (
    <Chip
      size="small"
      color={
        statusTone(
          props.status,
        )
      }
      label={
        <Stack
          spacing={0}
        >
          <Typography
            component="span"
            variant="caption"
            sx={{
              fontWeight:
                800,
              lineHeight:
                1.05,
            }}
          >
            {
              props.label
            }
          </Typography>

          <Typography
            component="span"
            variant="caption"
            sx={{
              fontWeight:
                700,
              lineHeight:
                1.05,
            }}
          >
            {
              props.status
            }
          </Typography>
        </Stack>
      }
      sx={{
        height:
          'auto',
        minHeight:
          34,
        borderRadius:
          1.5,
        '& .MuiChip-label': {
          display:
            'block',
          px:
            1,
          py:
            0.45,
        },
      }}
    />
  )
}

function ReviewChip(
  props: {
    row:
      DeviceRow
  },
) {
  const review =
    text(
      props
        .row
        .reviewStatus,
      '',
    )

  if (
    review
      .toLowerCase()
      .includes(
        'pending',
      )
  ) {
    return (
      <Chip
        size="small"
        color="warning"
        label="Pending review"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  const intune =
    text(
      props
        .row
        .intuneCoverage,
      '',
    )

  const defender =
    text(
      props
        .row
        .defenderCoverage,
      '',
    )

  if (
    intune
      .toLowerCase()
      .includes(
        'missing',
      ) ||
    defender
      .toLowerCase()
      .includes(
        'missing',
      )
  ) {
    return (
      <Chip
        size="small"
        color="warning"
        label="Needs review"
        sx={{
          fontWeight:
            700,
        }}
      />
    )
  }

  const inactiveDays =
    numberValue(
      props
        .row
        .inactiveDays,
    )

  if (
    inactiveDays !==
      null &&
    inactiveDays >
      0
  ) {
    return (
      <Chip
        size="small"
        color="warning"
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
      color="success"
      label="Current"
      sx={{
        fontWeight:
          700,
      }}
    />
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
  const dynamicAlert =
    (
      props
        .metric
        .key ===
        'defender' ||
      props
        .metric
        .key ===
        'intune' ||
      props
        .metric
        .key ===
        'pending'
    ) &&
    props.value !==
      null &&
    props.value >
      0

  const resolvedAccent =
    (
      (
        props
          .metric
          .key ===
          'defender' ||
        props
          .metric
          .key ===
          'intune' ||
        props
          .metric
          .key ===
          'pending'
      ) &&
      props.value ===
        0
    )
      ? 'success.main'
      : props
          .metric
          .accent

  return (
    <Card
      component="button"
      type="button"
      disabled={
        props.value ===
        null
      }
      aria-label={`Filter Devices by ${props.metric.label}`}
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
            ? resolvedAccent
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
                  resolvedAccent,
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
                resolvedAccent,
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

        <Chip
          size="small"
          variant="outlined"
          label={
            dynamicAlert
              ? 'Attention required'
              : 'Baseline pending'
          }
          color={
            dynamicAlert
              ? props
                  .metric
                  .key ===
                  'defender'
                ? 'error'
                : 'warning'
              : 'default'
          }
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
                  .detail(
                    props.value,
                  )
          }
        </Typography>
      </CardContent>
    </Card>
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
    'Device',
    'Owner / Primary User',
    'Classification',
    'Operating System',
    'Management',
    'Security',
    'Compliance',
    'Last Observed',
    'Risk / Review',
  ]

  const rows =
    response
      .items
      .map(
        row => [
          row.displayName,
          row.primaryUserDisplayName,
          row.classificationKey,
          [
            row.operatingSystem,
            row.operatingSystemVersion,
          ]
            .filter(
              Boolean,
            )
            .join(
              ' ',
            ),
          row.intuneCoverage,
          row.defenderCoverage,
          row.complianceState,
          row.lastObservedAtUtc,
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
    `arty-devices-page-${response.page}-${new Date()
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
  ComplianceOperationsDevicesInventorySurface(
    props:
      Props,
  ) {
  // STEP240_DEVICES_INTERACTIVE_MOCKUP_ALIGNMENT

  const metrics =
    useMemo<
      readonly MetricDefinition[]
    >(
      () => [
        {
          key:
            'total',
          label:
            'Total Devices',
          field:
            'totalDevices',
          icon:
            <DevicesRoundedIcon fontSize="small" />,
          accent:
            'info.main',
          detail:
            value =>
              `${value.toLocaleString()} discovered endpoint${value === 1 ? '' : 's'}`,
        },
        {
          key:
            'managed',
          label:
            'Managed Devices',
          field:
            'managedDevices',
          icon:
            <CheckCircleRoundedIcon fontSize="small" />,
          accent:
            'success.main',
          detail:
            value =>
              `${value.toLocaleString()} enrolled in Intune`,
        },
        {
          key:
            'cui',
          label:
            'CUI Devices',
          field:
            'cuiDevices',
          icon:
            <AdminPanelSettingsRoundedIcon fontSize="small" />,
          accent:
            'secondary.main',
          detail:
            value =>
              value ===
                0
                ? 'No classified endpoints'
                : `${value.toLocaleString()} CUI endpoint${value === 1 ? '' : 's'}`,
        },
        {
          key:
            'defender',
          label:
            'Missing Defender',
          field:
            'missingDefenderDevices',
          icon:
            <WarningAmberRoundedIcon fontSize="small" />,
          accent:
            'error.main',
          detail:
            value =>
              value ===
                0
                ? 'Defender coverage complete'
                : `${value.toLocaleString()} endpoint${value === 1 ? '' : 's'} without protection`,
        },
        {
          key:
            'intune',
          label:
            'Missing Intune',
          field:
            'missingIntuneDevices',
          icon:
            <AppsRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
          detail:
            value =>
              value ===
                0
                ? 'Intune enrollment complete'
                : `${value.toLocaleString()} endpoint${value === 1 ? '' : 's'} not enrolled`,
        },
        {
          key:
            'pending',
          label:
            'Pending Review',
          field:
            'pendingReviewDevices',
          icon:
            <ScheduleRoundedIcon fontSize="small" />,
          accent:
            'warning.main',
          detail:
            value =>
              value ===
                0
                ? 'No records need validation'
                : `${value.toLocaleString()} record${value === 1 ? '' : 's'} need validation`,
        },
      ],
      [],
    )

  const [
    visibleColumns,
    setVisibleColumns,
  ] =
    useState<
      ReadonlySet<DeviceColumn>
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
        DeviceRow
    } | null>(
      null,
    )

  const activeMetric:
    DeviceMetricKey | null =
      props.state
        .pendingReviewOnly
        ? 'pending'
        : props.state
            .focusOnly
          ? null
          : (
              props
                .state
                .filters
                .managedOnly ??
              ''
            )
              .trim()
              .toLowerCase() ===
              'true'
            ? 'managed'
            : (
                props
                  .state
                  .filters
                  .classificationKeys ??
                ''
              )
                .trim()
                .toUpperCase() ===
                'CUI'
              ? 'cui'
              : (
                  props
                    .state
                    .filters
                    .missingSourceKeys ??
                  ''
                )
                  .trim()
                  .toLowerCase() ===
                  'defender'
                ? 'defender'
                : (
                    props
                      .state
                      .filters
                      .missingSourceKeys ??
                    ''
                  )
                    .trim()
                    .toLowerCase() ===
                    'intune'
                  ? 'intune'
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

  const pending =
    summaryCount(
      props
        .response
        .summary,
      'pendingReviewDevices',
    )

  const visible =
    columns.filter(
      column =>
        visibleColumns.has(
          column.key,
        ),
    )

  const openMenu =
    (
      event:
        MouseEvent<
          HTMLElement
        >,
      row:
        DeviceRow,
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
      data-testid="compliance-devices-inventory-surface"
    >
      <Box
        aria-label="Devices key metrics"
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
            } {
              props
                .response
                .totalCount ===
                1
                ? 'device'
                : 'devices'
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
              aria-label="Devices display mode"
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
                  aria-label="Devices inventory"
                  sx={{
                    minWidth:
                      1400,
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
                                'Select all devices on this page',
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
                          Device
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

                            const deviceName =
                              text(
                                row.displayName,
                                'Unnamed device',
                              )

                            const owner =
                              bool(
                                row.primaryUserAssociationAvailable,
                              ) &&
                              text(
                                row.primaryUserDisplayName,
                                '',
                              )
                                ? text(
                                    row.primaryUserDisplayName,
                                  )
                                : 'Unassigned'

                            const classification =
                              complianceInventoryClassificationLabel(
                                text(
                                  row.classificationKey,
                                  'Unclassified',
                                ),
                              )

                            const os =
                              text(
                                row.operatingSystem,
                                '—',
                              )

                            const osVersion =
                              text(
                                row.operatingSystemVersion,
                                '—',
                              )

                            const intune =
                              text(
                                row.intuneCoverage,
                                'Unknown',
                              )

                            const defender =
                              text(
                                row.defenderCoverage,
                                'Unknown',
                              )

                            const compliance =
                              text(
                                row.complianceState,
                                '',
                              )

                            return (
                              <TableRow
                                key={
                                  id ||
                                  deviceName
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
                                          `Select ${deviceName}`,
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
                                        display:
                                          'grid',
                                        placeItems:
                                          'center',
                                        bgcolor:
                                          'action.hover',
                                        color:
                                          'info.main',
                                        flex:
                                          '0 0 auto',
                                      }}
                                    >
                                      <DevicesRoundedIcon
                                        fontSize="small"
                                      />
                                    </Box>

                                    <Stack
                                      spacing={0}
                                    >
                                      <Typography
                                        variant="body2"
                                        sx={{
                                          fontWeight:
                                            800,
                                        }}
                                      >
                                        {
                                          deviceName
                                        }
                                      </Typography>

                                      <Typography
                                        variant="caption"
                                        color="text.secondary"
                                      >
                                        {
                                          text(
                                            row.deviceType,
                                            deviceName,
                                          )
                                        }
                                      </Typography>
                                    </Stack>
                                  </Stack>
                                </TableCell>

                                {
                                  visibleColumns.has(
                                    'owner',
                                  ) && (
                                    <TableCell>
                                      <Chip
                                        size="small"
                                        label={
                                          owner
                                        }
                                        sx={{
                                          fontWeight:
                                            650,
                                        }}
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'classification',
                                  ) && (
                                    <TableCell>
                                      <Chip
                                        size="small"
                                        variant="outlined"
                                        label={
                                          classification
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
                                    'os',
                                  ) && (
                                    <TableCell>
                                      <Stack
                                        spacing={0}
                                      >
                                        <Typography
                                          variant="body2"
                                          sx={{
                                            fontWeight:
                                              650,
                                          }}
                                        >
                                          {
                                            os
                                          }
                                        </Typography>

                                        <Typography
                                          variant="caption"
                                          color="text.secondary"
                                        >
                                          {
                                            osVersion
                                          }
                                        </Typography>
                                      </Stack>
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'management',
                                  ) && (
                                    <TableCell>
                                      <CoverageBadge
                                        label="Intune"
                                        status={
                                          intune
                                        }
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'security',
                                  ) && (
                                    <TableCell>
                                      <CoverageBadge
                                        label="Defender"
                                        status={
                                          defender
                                        }
                                      />
                                    </TableCell>
                                  )
                                }

                                {
                                  visibleColumns.has(
                                    'compliance',
                                  ) && (
                                    <TableCell>
                                      {
                                        compliance
                                          ? (
                                            <Chip
                                              size="small"
                                              variant="outlined"
                                              color={
                                                statusTone(
                                                  compliance,
                                                )
                                              }
                                              label={
                                                compliance
                                              }
                                              sx={{
                                                fontWeight:
                                                  700,
                                              }}
                                            />
                                          )
                                          : (
                                            <Chip
                                              size="small"
                                              label="—"
                                            />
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
                                        aria-label={`Open ${deviceName} actions`}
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
                              No devices match the current filters.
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
                        const deviceName =
                          text(
                            row.displayName,
                            'Unnamed device',
                          )

                        return (
                          <Card
                            key={
                              text(
                                row.id,
                                deviceName,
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
                                  <DevicesRoundedIcon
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
                                      deviceName
                                    }
                                  </Typography>
                                </Stack>

                                <CoverageBadge
                                  label="Intune"
                                  status={
                                    text(
                                      row.intuneCoverage,
                                      'Unknown',
                                    )
                                  }
                                />

                                <CoverageBadge
                                  label="Defender"
                                  status={
                                    text(
                                      row.defenderCoverage,
                                      'Unknown',
                                    )
                                  }
                                />

                                <ReviewChip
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
          Open device
        </MenuItem>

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