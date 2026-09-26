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
  getPoamInventory,
  getPoamWorkspaceSummary,
  type PoamInventoryItem,
  type PoamInventoryResponse,
  type PoamInventorySort,
  type PoamSortDirection,
  type PoamWorkspaceSummary,
} from '../../../../services/api/poamWorkspace'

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

type PoamGroupBy =
  | 'none'
  | 'status'
  | 'assessment'
  | 'purpose'

const columns:
WorkspaceTableColumn<PoamInventoryItem>[] = [
  {
    field:
      'key',
    label:
      'POA&M ID',
    sortable:
      true,
    width:
      135,
    getValue:
      row =>
        row.planKey,
  },
  {
    field:
      'title',
    label:
      'Plan',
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
        row.assessmentName,
  },
  {
    field:
      'status',
    label:
      'Status',
    sortable:
      true,
    width:
      150,
    getValue:
      row =>
        row.status,
  },
  {
    field:
      'purpose',
    label:
      'Purpose',
    sortable:
      true,
    width:
      160,
    getValue:
      row =>
        row.purposeKey,
  },
  {
    field:
      'items',
    label:
      'Items',
    width:
      90,
    getValue:
      row =>
        row.itemCount,
  },
  {
    field:
      'openItems',
    label:
      'Open',
    width:
      90,
    getValue:
      row =>
        row.openItemCount,
  },
  {
    field:
      'overdue',
    label:
      'Overdue',
    width:
      90,
    getValue:
      row =>
        row.overdueItemCount,
  },
  {
    field:
      'due',
    label:
      'Closeout Due',
    sortable:
      true,
    width:
      150,
    getValue:
      row =>
        row.closeoutDueAtUtc ??
        '',
    renderCell:
      row =>
        formatDate(
          row.closeoutDueAtUtc,
        ),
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

function groupLabel(
  row: PoamInventoryItem,
  groupBy: PoamGroupBy,
) {
  switch (groupBy) {
    case 'status':
      return row.status
    case 'assessment':
      return row.assessmentName
    case 'purpose':
      return row.purposeKey
    default:
      return 'All POA&M Plans'
  }
}

export default function
POAMWorkspaceExperience() {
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
            .poamView,
        ),
    )

  const [
    summary,
    setSummary,
  ] =
    useState<
      PoamWorkspaceSummary |
      null
    >(
      null,
    )

  const [
    inventory,
    setInventory,
  ] =
    useState<
      PoamInventoryResponse |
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
    purpose,
    setPurpose,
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
    overdueOnly,
    setOverdueOnly,
  ] =
    useState(
      false,
    )

  const [
    groupBy,
    setGroupBy,
  ] =
    useState<PoamGroupBy>(
      'none',
    )

  const [
    sortBy,
    setSortBy,
  ] =
    useState<PoamInventorySort>(
      'updated',
    )

  const [
    sortDirection,
    setSortDirection,
  ] =
    useState<PoamSortDirection>(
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

      void getPoamWorkspaceSummary(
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

      void getPoamInventory(
        organizationId,
        {
          search:
            debouncedSearch ||
            undefined,
          status:
            status ||
            undefined,
          purpose:
            purpose ||
            undefined,
          includeArchived,
          overdueOnly,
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
                'Unable to load the authorized POA&M portfolio.',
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
      overdueOnly,
      page,
      pageSize,
      purpose,
      runtime.refreshVersion,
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
            PoamInventoryItem[]
          >()

        for (
          const row
          of rows
        ) {
          const label =
            groupLabel(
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
      setPurpose(
        '',
      )
      setIncludeArchived(
        false,
      )
      setOverdueOnly(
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
        PoamSortDirection,
    ) => {
      if (
        field !==
          'key' &&
        field !==
          'title' &&
        field !==
          'assessment' &&
        field !==
          'status' &&
        field !==
          'purpose' &&
        field !==
          'due' &&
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
      title="POA&M"
      description="Track canonical remediation plans and items across the active Compliance Operations target."
    >
      <Stack
        spacing={2.5}
      >
        {!runtime.scope && (
          <Alert
            severity="warning"
          >
            POA&M is unavailable because no authorized workspace target is active.
          </Alert>
        )}

        {runtime.scope &&
          !canRead && (
          <Alert
            severity="info"
          >
            You do not have permission to view POA&M records for this target.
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
              label="Total Plans"
              value={
                summary
                  .totalPlans
              }
            />

            <MetricCard
              label="Active Plans"
              value={
                summary
                  .activePlans
              }
            />

            <MetricCard
              label="Ready for Closeout"
              value={
                summary
                  .readyForCloseoutPlans
              }
            />

            <MetricCard
              label="Overdue Items"
              value={
                summary
                  .overdueItems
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
                  placeholder="Search POA&M ID, title, assessment, purpose, or status"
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
                  />

                  <TextField
                    size="small"
                    label="Purpose"
                    value={
                      purpose
                    }
                    onChange={
                      event => {
                        setPurpose(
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
                            PoamGroupBy,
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
                    <MenuItem value="assessment">
                      Assessment
                    </MenuItem>
                    <MenuItem value="purpose">
                      Purpose
                    </MenuItem>
                  </TextField>

                  <FormControlLabel
                    control={
                      <Checkbox
                        checked={
                          overdueOnly
                        }
                        onChange={
                          event => {
                            setOverdueOnly(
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
                    label="Overdue only"
                  />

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
                    purpose ||
                    overdueOnly ||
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
                    Loading POA&M.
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

                        <InteractiveWorkspaceTable<PoamInventoryItem>
                          columns={
                            columns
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
                            planId =>
                              navigate(
                                `/compliance/findings/poam/${planId}`,
                              )
                          }
                          emptyMessage="No authorized POA&M plans match the current filters."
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
