import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Button,
  Card,
  CardContent,
  Checkbox,
  FormControlLabel,
  MenuItem,
  Stack,
  TablePagination,
  TextField,
  Typography,
} from '@mui/material'

import {
  useNavigate,
} from 'react-router-dom'

import {
  artyPermissions,
} from '../../../../auth/permissions'

import {
  getFindingInventory,
  getFindingWorkspaceSummary,
  type FindingInventoryItem,
  type FindingInventoryResponse,
  type FindingInventorySort,
  type FindingWorkspaceSummary,
  type InventorySortDirection,
} from '../../../../services/api/findingsWorkspace'

import EnterpriseWorkspaceLayout
  from '../../../shared/enterprise/components/EnterpriseWorkspaceLayout'

import InteractiveWorkspaceTable
  from '../../../shared/enterprise/components/InteractiveWorkspaceTable'

import WorkspaceSearchToolbar
  from '../../../shared/enterprise/components/WorkspaceSearchToolbar'

import type {
  WorkspaceTableColumn,
} from '../../../shared/enterprise/models/workspaceTableModel'

import {
  useComplianceWorkspace,
} from '../../../compliance/context/ComplianceOperationsWorkspaceContext'

type FindingGroupBy =
  | 'none'
  | 'status'
  | 'severity'
  | 'assessment'
  | 'type'

const findingColumns:
WorkspaceTableColumn<FindingInventoryItem>[] = [
  {
    field:
      'reference',
    label:
      'Reference',
    sortable:
      true,
    width:
      130,
    getValue:
      row =>
        row.referenceCode,
  },
  {
    field:
      'title',
    label:
      'Finding',
    sortable:
      true,
    width:
      260,
    getValue:
      row =>
        row.title,
  },
  {
    field:
      'assessment',
    label:
      'Assessment',
    sortable:
      true,
    width:
      220,
    getValue:
      row =>
        row.assessmentName ??
        'Organization-wide',
  },
  {
    field:
      'severity',
    label:
      'Severity',
    sortable:
      true,
    width:
      120,
    getValue:
      row =>
        row.severityKey ??
        '',
    renderCell:
      row =>
        row.severityKey ??
        'Not set',
  },
  {
    field:
      'status',
    label:
      'Status',
    sortable:
      true,
    width:
      140,
    getValue:
      row =>
        row.lifecycleState,
  },
  {
    field:
      'type',
    label:
      'Type',
    width:
      150,
    getValue:
      row =>
        row.findingTypeKey,
  },
  {
    field:
      'updated',
    label:
      'Last Updated',
    sortable:
      true,
    width:
      150,
    getValue:
      row =>
        row.updatedAtUtc ??
        row.createdAtUtc,
    renderCell:
      row =>
        formatDate(
          row.updatedAtUtc ??
          row.createdAtUtc,
        ),
  },
]

function formatDate(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return 'Not available'
  }

  const parsed =
    new Date(
      value,
    )

  return Number.isNaN(
    parsed.getTime(),
  )
    ? 'Not available'
    : parsed.toLocaleDateString()
}

function MetricCard(
  props: {
    label: string
    value: number
  },
) {
  return (
    <Card
      variant="outlined"
      sx={{
        flex:
          1,
        minWidth:
          180,
      }}
    >
      <CardContent>
        <Typography
          variant="body2"
          color="text.secondary"
        >
          {props.label}
        </Typography>

        <Typography
          variant="h4"
          sx={{
            mt:
              0.5,
            fontWeight:
              800,
          }}
        >
          {props.value}
        </Typography>
      </CardContent>
    </Card>
  )
}

function findingGroupLabel(
  row: FindingInventoryItem,
  groupBy: FindingGroupBy,
) {
  switch (groupBy) {
    case 'status':
      return row.lifecycleState
    case 'severity':
      return row.severityKey ??
        'Not set'
    case 'assessment':
      return row.assessmentName ??
        'Organization-wide'
    case 'type':
      return row.findingTypeKey
    default:
      return 'All Findings'
  }
}

export default function
FindingWorkspaceExperience() {
  const navigate =
    useNavigate()

  const runtime =
    useComplianceWorkspace()

  const organizationId =
    runtime.scope
      ?.targetOrganizationId ??
    null

  const canRead =
    Boolean(
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .complianceWorkspaceView,
        ) &&
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .findingView,
        ),
    )

  const [
    summary,
    setSummary,
  ] =
    useState<
      FindingWorkspaceSummary |
      null
    >(
      null,
    )

  const [
    inventory,
    setInventory,
  ] =
    useState<
      FindingInventoryResponse |
      null
    >(
      null,
    )

  const [
    search,
    setSearch,
  ] =
    useState(
      '',
    )

  const [
    debouncedSearch,
    setDebouncedSearch,
  ] =
    useState(
      '',
    )

  const [
    status,
    setStatus,
  ] =
    useState(
      '',
    )

  const [
    severity,
    setSeverity,
  ] =
    useState(
      '',
    )

  const [
    includeArchived,
    setIncludeArchived,
  ] =
    useState(
      false,
    )

  const [
    groupBy,
    setGroupBy,
  ] =
    useState<FindingGroupBy>(
      'none',
    )

  const [
    sortBy,
    setSortBy,
  ] =
    useState<FindingInventorySort>(
      'updated',
    )

  const [
    sortDirection,
    setSortDirection,
  ] =
    useState<InventorySortDirection>(
      'desc',
    )

  const [
    page,
    setPage,
  ] =
    useState(
      1,
    )

  const [
    pageSize,
    setPageSize,
  ] =
    useState(
      50,
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      false,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            setDebouncedSearch(
              search.trim(),
            )
          },
          300,
        )

      return () => {
        window.clearTimeout(
          timer,
        )
      }
    },
    [
      search,
    ],
  )

  useEffect(
    () => {
      if (
        !organizationId ||
        !canRead
      ) {
        return
      }

      const controller =
        new AbortController()

      void getFindingWorkspaceSummary(
        organizationId,
        controller.signal,
      )
        .then(
          value => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setSummary(
                value,
              )
            }
          },
        )
        .catch(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setSummary(
                null,
              )
            }
          },
        )

      return () => {
        controller.abort()
      }
    },
    [
      canRead,
      organizationId,
      runtime.refreshVersion,
    ],
  )

  useEffect(
    () => {
      if (
        !organizationId ||
        !canRead
      ) {
        return
      }

      const controller =
        new AbortController()

      void Promise.resolve().then(
        () => {
          if (
            !controller
              .signal
              .aborted
          ) {
            setLoading(
              true,
            )

            setError(
              null,
            )
          }
        },
      )

      void getFindingInventory(
        organizationId,
        {
          search:
            debouncedSearch ||
            undefined,
          status:
            status ||
            undefined,
          severity:
            severity.trim() ||
            undefined,
          includeArchived,
          sortBy,
          sortDirection,
          page,
          pageSize,
        },
        controller.signal,
      )
        .then(
          value => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setInventory(
                value,
              )
            }
          },
        )
        .catch(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setError(
                'Unable to load the authorized Finding portfolio.',
              )
            }
          },
        )
        .finally(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setLoading(
                false,
              )
            }
          },
        )

      return () => {
        controller.abort()
      }
    },
    [
      canRead,
      debouncedSearch,
      includeArchived,
      organizationId,
      page,
      pageSize,
      runtime.refreshVersion,
      severity,
      sortBy,
      sortDirection,
      status,
    ],
  )

  const summaryIsCurrent =
    summary?.organizationId ===
      organizationId

  const groups =
    useMemo(
      () => {
        const rows =
          inventory
            ?.organizationId ===
          organizationId
            ? inventory.items
            : []

        if (
          groupBy ===
          'none'
        ) {
          return [
            {
              key:
                'all',
              label:
                null,
              rows,
            },
          ]
        }

        const grouped =
          new Map<
            string,
            FindingInventoryItem[]
          >()

        for (
          const row
          of rows
        ) {
          const label =
            findingGroupLabel(
              row,
              groupBy,
            )

          const current =
            grouped.get(
              label,
            ) ??
            []

          current.push(
            row,
          )

          grouped.set(
            label,
            current,
          )
        }

        return Array.from(
          grouped.entries(),
        )
          .sort(
            (
              left,
              right,
            ) =>
              left[0]
                .localeCompare(
                  right[0],
                ),
          )
          .map(
            (
              [
                label,
                rows,
              ],
            ) => ({
              key:
                label,
              label,
              rows,
            }),
          )
      },
      [
        groupBy,
        inventory,
        organizationId,
      ],
    )

  const clearFilters =
    () => {
      setSearch(
        '',
      )
      setDebouncedSearch(
        '',
      )
      setStatus(
        '',
      )
      setSeverity(
        '',
      )
      setIncludeArchived(
        false,
      )
      setGroupBy(
        'none',
      )
      setPage(
        1,
      )
    }

  const handleSort =
    (
      field: string,
      direction:
        InventorySortDirection,
    ) => {
      if (
        field !==
          'reference' &&
        field !==
          'title' &&
        field !==
          'assessment' &&
        field !==
          'severity' &&
        field !==
          'status' &&
        field !==
          'created' &&
        field !==
          'updated'
      ) {
        return
      }

      setSortBy(
        field,
      )

      setSortDirection(
        direction,
      )

      setPage(
        1,
      )
    }

  return (
    <EnterpriseWorkspaceLayout
      title="Findings"
      description="Review canonical Findings across the active Compliance Operations target."
    >
      <Stack
        spacing={2.5}
      >
        {!runtime.scope && (
          <Alert
            severity="warning"
          >
            Findings are unavailable because no authorized workspace target is active.
          </Alert>
        )}

        {runtime.scope &&
          !canRead && (
          <Alert
            severity="info"
          >
            You do not have permission to view Findings for this target.
          </Alert>
        )}

        {canRead &&
          summaryIsCurrent &&
          summary && (
          <Stack
            direction={{
              xs:
                'column',
              md:
                'row',
            }}
            spacing={1.5}
          >
            <MetricCard
              label="Total Findings"
              value={
                summary
                  .totalFindings
              }
            />

            <MetricCard
              label="Open Findings"
              value={
                summary
                  .openFindings
              }
            />

            <MetricCard
              label="Critical"
              value={
                summary
                  .criticalFindings
              }
            />

            <MetricCard
              label="High Risk"
              value={
                summary
                  .highRiskFindings
              }
            />
          </Stack>
        )}

        {canRead && (
          <Card
            variant="outlined"
          >
            <CardContent>
              <Stack
                spacing={2}
              >
                <WorkspaceSearchToolbar
                  search={
                    search
                  }
                  onSearch={
                    value => {
                      setSearch(
                        value,
                      )
                      setPage(
                        1,
                      )
                    }
                  }
                  placeholder="Search Finding, reference, assessment, type, status, or severity"
                  onRefresh={
                    runtime
                      .refresh
                  }
                />

                <Stack
                  direction={{
                    xs:
                      'column',
                    md:
                      'row',
                  }}
                  spacing={1.5}
                  useFlexGap
                  sx={{
                    alignItems: {
                      xs:
                        'stretch',
                      md:
                        'center',
                    },
                    flexWrap:
                      'wrap',
                  }}
                >
                  <TextField
                    select
                    size="small"
                    label="Status"
                    value={
                      status
                    }
                    onChange={
                      event => {
                        setStatus(
                          event
                            .target
                            .value,
                        )
                        setPage(
                          1,
                        )
                      }
                    }
                    sx={{
                      minWidth:
                        180,
                    }}
                  >
                    <MenuItem
                      value=""
                    >
                      All statuses
                    </MenuItem>
                    <MenuItem
                      value="Open"
                    >
                      Open
                    </MenuItem>
                    <MenuItem
                      value="UnderReview"
                    >
                      Under review
                    </MenuItem>
                    <MenuItem
                      value="Resolved"
                    >
                      Resolved
                    </MenuItem>
                    <MenuItem
                      value="Closed"
                    >
                      Closed
                    </MenuItem>
                  </TextField>

                  <TextField
                    size="small"
                    label="Severity"
                    value={
                      severity
                    }
                    onChange={
                      event => {
                        setSeverity(
                          event
                            .target
                            .value,
                        )
                        setPage(
                          1,
                        )
                      }
                    }
                    placeholder="Critical, High..."
                    sx={{
                      minWidth:
                        180,
                    }}
                  />

                  <TextField
                    select
                    size="small"
                    label="Group By"
                    value={
                      groupBy
                    }
                    onChange={
                      event =>
                        setGroupBy(
                          event
                            .target
                            .value as
                            FindingGroupBy,
                        )
                    }
                    sx={{
                      minWidth:
                        180,
                    }}
                  >
                    <MenuItem value="none">
                      No grouping
                    </MenuItem>
                    <MenuItem value="status">
                      Status
                    </MenuItem>
                    <MenuItem value="severity">
                      Severity
                    </MenuItem>
                    <MenuItem value="assessment">
                      Assessment
                    </MenuItem>
                    <MenuItem value="type">
                      Type
                    </MenuItem>
                  </TextField>

                  <FormControlLabel
                    control={
                      <Checkbox
                        checked={
                          includeArchived
                        }
                        onChange={
                          event => {
                            setIncludeArchived(
                              event
                                .target
                                .checked,
                            )
                            setPage(
                              1,
                            )
                          }
                        }
                      />
                    }
                    label="Include archived"
                  />

                  {(
                    search ||
                    status ||
                    severity ||
                    includeArchived ||
                    groupBy !==
                      'none'
                  ) && (
                    <Button
                      variant="text"
                      onClick={
                        clearFilters
                      }
                    >
                      Clear Filters
                    </Button>
                  )}
                </Stack>

                {error && (
                  <Alert
                    severity="error"
                  >
                    {error}
                  </Alert>
                )}

                {loading && (
                  <Alert
                    severity="info"
                  >
                    Loading Findings.
                  </Alert>
                )}

                {!loading &&
                  !error &&
                  groups.map(
                    group => (
                      <Stack
                        key={
                          group.key
                        }
                        spacing={1}
                      >
                        {group.label && (
                          <Typography
                            variant="subtitle1"
                            sx={{
                              fontWeight:
                                800,
                            }}
                          >
                            {group.label} ({group.rows.length})
                          </Typography>
                        )}

                        <InteractiveWorkspaceTable<FindingInventoryItem>
                          columns={
                            findingColumns
                          }
                          rows={
                            group.rows
                          }
                          sortField={
                            sortBy
                          }
                          sortDirection={
                            sortDirection
                          }
                          onSort={
                            handleSort
                          }
                          onSelect={
                            findingId =>
                              navigate(
                                `/compliance/findings/finding/${findingId}`,
                              )
                          }
                          emptyMessage="No authorized Findings match the current filters."
                        />
                      </Stack>
                    ),
                  )}

                <TablePagination
                  component="div"
                  count={
                    inventory
                      ?.organizationId ===
                    organizationId
                      ? inventory.totalCount
                      : 0
                  }
                  page={
                    Math.max(
                      page -
                        1,
                      0,
                    )
                  }
                  rowsPerPage={
                    pageSize
                  }
                  rowsPerPageOptions={[
                    25,
                    50,
                    100,
                    200,
                  ]}
                  onPageChange={
                    (
                      _event,
                      nextPage,
                    ) =>
                      setPage(
                        nextPage +
                          1,
                      )
                  }
                  onRowsPerPageChange={
                    event => {
                      setPageSize(
                        Number(
                          event
                            .target
                            .value,
                        ),
                      )
                      setPage(
                        1,
                      )
                    }
                  }
                />
              </Stack>
            </CardContent>
          </Card>
        )}
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}
