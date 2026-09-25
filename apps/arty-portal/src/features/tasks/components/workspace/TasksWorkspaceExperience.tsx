import {
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Checkbox,
  Chip,
  CircularProgress,
  FormControl,
  InputLabel,
  ListItemText,
  MenuItem,
  Pagination,
  Paper,
  Select,
  Stack,
  Switch,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  ToggleButton,
  ToggleButtonGroup,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useSearchParams,
} from 'react-router-dom'

import {
  artyPermissions,
} from '../../../../auth/permissions'

import {
  listWorkManagementTasks,
  type WorkManagementTaskWorkspaceResult,
} from '../../../../services/api/workManagementTasks'

import ArtyActionButton from '../../../../components/actions/ArtyActionButton'

import EnterpriseWorkspaceLayout from '../../../shared/enterprise/components/EnterpriseWorkspaceLayout'

import {
  TaskCreateDialog,
} from './TaskWorkspaceMutationDialogs'

import {
  useComplianceWorkspace,
} from '../../../compliance/context/ComplianceOperationsWorkspaceContext'

import {
  defaultTaskWorkspaceQuery,
  groupTaskWorkspaceItems,
  parseTaskWorkspaceQuery,
  serializeTaskWorkspaceQuery,
  taskAssigneeLabel,
  taskDateLabel,
  taskPriorityLabel,
  taskStatusLabel,
  toTaskWorkspaceApiQuery,
  type TaskWorkspaceQueryState,
} from '../../models/taskWorkspaceModel'

function errorMessage(
  error: unknown,
) {
  if (
    typeof error === 'object' &&
    error !== null &&
    'response' in error
  ) {
    const response =
      (
        error as {
          response?: {
            data?: {
              detail?: unknown
              error?: unknown
              title?: unknown
            }
          }
        }
      ).response

    const candidate =
      response?.data?.detail ??
      response?.data?.error ??
      response?.data?.title

    if (
      typeof candidate ===
        'string' &&
      candidate.trim()
    ) {
      return candidate
    }
  }

  if (
    error instanceof Error &&
    error.message.trim()
  ) {
    return error.message
  }

  return 'Unable to load Tasks.'
}

export default function TasksWorkspaceExperience() {
  const navigate =
    useNavigate()

  const runtime =
    useComplianceWorkspace()

  const [
    searchParams,
    setSearchParams,
  ] =
    useSearchParams()

  const query =
    useMemo(
      () =>
        parseTaskWorkspaceQuery(
          searchParams,
        ),
      [
        searchParams,
      ],
    )

  const [
    data,
    setData,
  ] =
    useState<
      WorkManagementTaskWorkspaceResult |
      null
    >(
      null,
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

  /*
   * STEP240OBR35BB2BC_TASK_CREATE_GUI
   *
   * Create Task is a governed Work.Create action. The backend
   * reauthorizes the active target, Assessment scope, selectors,
   * and canonical Work Management mutation.
   */
  const [
    createOpen,
    setCreateOpen,
  ] =
    useState(
      false,
    )

  const canCreate =
    Boolean(
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .workCreate,
        ),
    )

  const canView =
    Boolean(
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .workView,
        ),
    )

  const updateQuery =
    useCallback(
      (
        patch:
          Partial<
            TaskWorkspaceQueryState
          >,
      ) => {
        const next = {
          ...query,
          ...patch,
        }

        setSearchParams(
          serializeTaskWorkspaceQuery(
            next,
          ),
          {
            replace:
              true,
          },
        )
      },
      [
        query,
        setSearchParams,
      ],
    )

  useEffect(
    () => {
      if (
        !runtime.scope ||
        !canView
      ) {
        return
      }

      const controller =
        new AbortController()

      const targetOrganizationId =
        runtime.scope
          .targetOrganizationId

      queueMicrotask(
        () => {
          if (
            controller
              .signal
              .aborted
          ) {
            return
          }

          setData(
            null,
          )

          setLoading(
            true,
          )

          setError(
            null,
          )
        },
      )

      void listWorkManagementTasks(
        targetOrganizationId,
        toTaskWorkspaceApiQuery(
          query,
        ),
        controller.signal,
      )
        .then(
          result => {
            if (
              controller
                .signal
                .aborted
            ) {
              return
            }

            setData(
              result,
            )
          },
        )
        .catch(
          caught => {
            if (
              controller
                .signal
                .aborted
            ) {
              return
            }

            setData(
              null,
            )

            setError(
              errorMessage(
                caught,
              ),
            )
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

      return () =>
        controller.abort()
    },
    [
      runtime.scope,
      runtime.refreshVersion,
      canView,
      query,
    ],
  )

  const groups =
    useMemo(
      () =>
        groupTaskWorkspaceItems(
          data?.items ??
            [],
          query.groupBy,
        ),
      [
        data?.items,
        query.groupBy,
      ],
    )

  const pageCount =
    Math.max(
      1,
      Math.ceil(
        (
          data?.totalCount ??
          0
        ) /
        (
          data?.pageSize ??
          query.pageSize
        ),
      ),
    )

  if (!runtime.scope) {
    return (
      <Alert severity="warning">
        Select an authorized Compliance Operations workspace.
      </Alert>
    )
  }

  if (!canView) {
    return (
      <Alert severity="error">
        You do not have permission to view Tasks for this target.
      </Alert>
    )
  }

  return (
    <EnterpriseWorkspaceLayout
      title="Tasks / My Tasks"
      description="Manage canonical Arty Tasks for the active Compliance Operations target."
    >
      <Stack
        spacing={2.5}
        data-testid="canonical-task-workspace"
      >
        {canCreate && (
          <Box
            sx={{
              display:
                'flex',
              justifyContent:
                'flex-end',
            }}
          >
            <ArtyActionButton
              intent="create"
              onClick={() =>
                setCreateOpen(
                  true,
                )
              }
            >
              Create Task
            </ArtyActionButton>
          </Box>
        )}

        {createOpen && (
          <TaskCreateDialog
            open
            organizationId={
              runtime.scope
                .targetOrganizationId
            }
            onClose={() =>
              setCreateOpen(
                false,
              )
            }
            onCreated={
              workItemId => {
                setCreateOpen(
                  false,
                )

                navigate(
                  `/compliance/tasks/${workItemId}`,
                )
              }
            }
          />
        )}

        <ToggleButtonGroup
          exclusive
          size="small"
          value={query.view}
          onChange={(
            _,
            value:
              'all' |
              'mine' |
              null,
          ) => {
            if (!value) {
              return
            }

            updateQuery({
              view:
                value,
              page:
                1,
            })
          }}
          aria-label="Task view"
        >
          <ToggleButton
            value="all"
          >
            Tasks
          </ToggleButton>

          <ToggleButton
            value="mine"
          >
            My Tasks
          </ToggleButton>
        </ToggleButtonGroup>

        <Box
          sx={{
            display:
              'grid',
            gridTemplateColumns: {
              xs:
                '1fr',
              sm:
                'repeat(2, minmax(0, 1fr))',
              xl:
                'repeat(4, minmax(0, 1fr))',
            },
            gap:
              1.5,
          }}
        >
          {[
            [
              'Matching Tasks',
              data?.summary
                .matchingCount ??
                0,
            ],
            [
              'My Tasks',
              data?.summary
                .myMatchingCount ??
                0,
            ],
            [
              'Overdue',
              data?.summary
                .overdueCount ??
                0,
            ],
            [
              'Due Next 7 Days',
              data?.summary
                .dueSoonCount ??
                0,
            ],
          ].map(
            (
              [
                label,
                value,
              ],
            ) => (
              <Card
                key={label}
                variant="outlined"
              >
                <CardContent>
                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    {label}
                  </Typography>

                  <Typography
                    variant="h5"
                    sx={{
                      mt:
                        0.5,
                      fontWeight:
                        750,
                    }}
                  >
                    {value}
                  </Typography>
                </CardContent>
              </Card>
            ),
          )}
        </Box>

        <Paper
          variant="outlined"
          sx={{
            p:
              2,
          }}
        >
          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                md:
                  'minmax(240px, 2fr) repeat(4, minmax(150px, 1fr))',
              },
              gap:
                1.5,
              alignItems:
                'center',
            }}
          >
            <TextField
              size="small"
              label="Search Tasks"
              value={query.search}
              slotProps={{
                htmlInput: {
                  maxLength:
                    200,
                },
              }}
              onChange={
                event =>
                  updateQuery({
                    search:
                      event.target
                        .value,
                    page:
                      1,
                  })
              }
            />

            <FormControl
              size="small"
              fullWidth
            >
              <InputLabel id="task-status-filter-label">
                Status
              </InputLabel>

              <Select
                labelId="task-status-filter-label"
                multiple
                label="Status"
                value={
                  query.statuses
                }
                renderValue={
                  selected =>
                    selected
                      .map(
                        taskStatusLabel,
                      )
                      .join(
                        ', ',
                      )
                }
                onChange={
                  event =>
                    updateQuery({
                      statuses:
                        typeof event
                          .target
                          .value ===
                        'string'
                          ? event
                              .target
                              .value
                              .split(
                                ',',
                              )
                          : event
                              .target
                              .value as
                              string[],
                      page:
                        1,
                    })
                }
              >
                {(
                  data
                    ?.availableStatuses ??
                  []
                ).map(
                  status => (
                    <MenuItem
                      key={status}
                      value={status}
                    >
                      <Checkbox
                        checked={
                          query.statuses
                            .includes(
                              status,
                            )
                        }
                      />

                      <ListItemText
                        primary={
                          taskStatusLabel(
                            status,
                          )
                        }
                      />
                    </MenuItem>
                  ),
                )}
              </Select>
            </FormControl>

            <FormControl
              size="small"
              fullWidth
            >
              <InputLabel id="task-priority-filter-label">
                Priority
              </InputLabel>

              <Select
                labelId="task-priority-filter-label"
                multiple
                label="Priority"
                value={
                  query.priorities
                }
                renderValue={
                  selected =>
                    selected
                      .map(
                        taskPriorityLabel,
                      )
                      .join(
                        ', ',
                      )
                }
                onChange={
                  event =>
                    updateQuery({
                      priorities:
                        typeof event
                          .target
                          .value ===
                        'string'
                          ? event
                              .target
                              .value
                              .split(
                                ',',
                              )
                          : event
                              .target
                              .value as
                              string[],
                      page:
                        1,
                    })
                }
              >
                {(
                  data
                    ?.availablePriorities ??
                  []
                ).map(
                  priority => (
                    <MenuItem
                      key={priority}
                      value={priority}
                    >
                      <Checkbox
                        checked={
                          query.priorities
                            .includes(
                              priority,
                            )
                        }
                      />

                      <ListItemText
                        primary={
                          taskPriorityLabel(
                            priority,
                          )
                        }
                      />
                    </MenuItem>
                  ),
                )}
              </Select>
            </FormControl>

            <FormControl
              size="small"
              fullWidth
            >
              <InputLabel id="task-group-label">
                Group by
              </InputLabel>

              <Select
                labelId="task-group-label"
                label="Group by"
                value={
                  query.groupBy
                }
                onChange={
                  event =>
                    updateQuery({
                      groupBy:
                        event.target
                          .value as
                          TaskWorkspaceQueryState[
                            'groupBy'
                          ],
                    })
                }
              >
                <MenuItem value="none">
                  No grouping
                </MenuItem>
                <MenuItem value="status">
                  Status
                </MenuItem>
                <MenuItem value="priority">
                  Priority
                </MenuItem>
                <MenuItem value="source">
                  Source workspace
                </MenuItem>
                <MenuItem value="assignee">
                  Assignee
                </MenuItem>
              </Select>
            </FormControl>

            <FormControl
              size="small"
              fullWidth
            >
              <InputLabel id="task-sort-label">
                Sort
              </InputLabel>

              <Select
                labelId="task-sort-label"
                label="Sort"
                value={
                  `${query.sort}:${query.direction}`
                }
                onChange={
                  event => {
                    const [
                      sort,
                      direction,
                    ] =
                      event.target
                        .value
                        .split(
                          ':',
                        )

                    updateQuery({
                      sort:
                        sort as
                          TaskWorkspaceQueryState[
                            'sort'
                          ],
                      direction:
                        direction as
                          TaskWorkspaceQueryState[
                            'direction'
                          ],
                      page:
                        1,
                    })
                  }
                }
              >
                <MenuItem value="due:asc">
                  Due date — earliest
                </MenuItem>
                <MenuItem value="due:desc">
                  Due date — latest
                </MenuItem>
                <MenuItem value="priority:desc">
                  Priority
                </MenuItem>
                <MenuItem value="status:asc">
                  Status
                </MenuItem>
                <MenuItem value="reference:asc">
                  Task ID
                </MenuItem>
                <MenuItem value="title:asc">
                  Title
                </MenuItem>
                <MenuItem value="updated:desc">
                  Recently updated
                </MenuItem>
              </Select>
            </FormControl>
          </Box>

          <Stack
            direction={{
              xs:
                'column',
              sm:
                'row',
            }}
            spacing={1}
            sx={{
              alignItems: {
                xs:
                  'flex-start',
                sm:
                  'center',
              },
              justifyContent:
                'space-between',
              mt:
                1.5,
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
              <Switch
                size="small"
                checked={
                  query.includeArchived
                }
                onChange={
                  event =>
                    updateQuery({
                      includeArchived:
                        event.target
                          .checked,
                      page:
                        1,
                    })
                }
                slotProps={{
                  input: {
                    'aria-label':
                      'Include archived Tasks',
                  },
                }}
              />

              <Typography variant="body2">
                Include archived
              </Typography>
            </Stack>

            <Button
              size="small"
              onClick={() =>
                setSearchParams(
                  serializeTaskWorkspaceQuery(
                    defaultTaskWorkspaceQuery,
                  ),
                  {
                    replace:
                      true,
                  },
                )
              }
            >
              Clear filters
            </Button>
          </Stack>
        </Paper>

        {error && (
          <Alert severity="error">
            {error}
          </Alert>
        )}

        {loading && !data && (
          <Stack
            direction="row"
            spacing={1.5}
            sx={{
              alignItems:
                'center',
              justifyContent:
                'center',
              py:
                6,
            }}
          >
            <CircularProgress
              size={24}
            />
            <Typography color="text.secondary">
              Loading Tasks…
            </Typography>
          </Stack>
        )}

        {!loading &&
          data &&
          data.totalCount === 0 && (
            <Alert severity="info">
              No Tasks match the current view and filters.
            </Alert>
          )}

        {data &&
          data.totalCount > 0 &&
          groups.map(
            group => (
              <Stack
                key={group.key}
                spacing={1}
              >
                {query.groupBy !==
                  'none' && (
                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{
                      alignItems:
                        'center',
                    }}
                  >
                    <Typography
                      variant="subtitle1"
                      sx={{
                        fontWeight:
                          700,
                      }}
                    >
                      {group.label}
                    </Typography>

                    <Chip
                      size="small"
                      label={
                        group.items
                          .length
                      }
                    />
                  </Stack>
                )}

                <TableContainer
                  component={Paper}
                  variant="outlined"
                >
                  <Table
                    size="small"
                    aria-label={`${group.label} Task table`}
                  >
                    <TableHead>
                      <TableRow>
                        <TableCell>
                          Task ID
                        </TableCell>
                        <TableCell>
                          Task
                        </TableCell>
                        <TableCell>
                          Status
                        </TableCell>
                        <TableCell>
                          Priority
                        </TableCell>
                        <TableCell>
                          Assignee
                        </TableCell>
                        <TableCell>
                          Due
                        </TableCell>
                        <TableCell>
                          Source
                        </TableCell>
                      </TableRow>
                    </TableHead>

                    <TableBody>
                      {group.items.map(
                        item => (
                          <TableRow
                            key={
                              item.workItemId
                            }
                            hover
                          >
                            <TableCell>
                              <Button
                                size="small"
                                variant="text"
                                sx={{
                                  minWidth:
                                    0,
                                  px:
                                    0,
                                  textTransform:
                                    'none',
                                  fontWeight:
                                    700,
                                }}
                                onClick={() =>
                                  navigate(
                                    `/compliance/tasks/${item.workItemId}`,
                                  )
                                }
                              >
                                {
                                  item.workItemKey
                                }
                              </Button>
                            </TableCell>

                            <TableCell>
                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    600,
                                }}
                              >
                                {
                                  item.title
                                }
                              </Typography>

                              {item.description && (
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                  sx={{
                                    display:
                                      'block',
                                    maxWidth:
                                      520,
                                    overflow:
                                      'hidden',
                                    textOverflow:
                                      'ellipsis',
                                    whiteSpace:
                                      'nowrap',
                                  }}
                                >
                                  {
                                    item.description
                                  }
                                </Typography>
                              )}
                            </TableCell>

                            <TableCell>
                              <Chip
                                size="small"
                                variant="outlined"
                                label={
                                  taskStatusLabel(
                                    item.status,
                                  )
                                }
                              />
                            </TableCell>

                            <TableCell>
                              {
                                taskPriorityLabel(
                                  item.priority,
                                )
                              }
                            </TableCell>

                            <TableCell>
                              {
                                taskAssigneeLabel(
                                  item,
                                )
                              }
                            </TableCell>

                            <TableCell>
                              {
                                taskDateLabel(
                                  item.dueAtUtc,
                                )
                              }
                            </TableCell>

                            <TableCell>
                              <Stack
                                direction="row"
                                spacing={0.75}
                                useFlexGap
                                sx={{
                                  alignItems:
                                    'center',
                                  flexWrap:
                                    'wrap',
                                }}
                              >
                                <Chip
                                  size="small"
                                  label={
                                    item.sourceWorkspace
                                  }
                                />

                                {item.changeReviewReference && (
                                  <Chip
                                    size="small"
                                    variant="outlined"
                                    label={
                                      item.changeReviewReference
                                    }
                                  />
                                )}
                              </Stack>
                            </TableCell>
                          </TableRow>
                        ),
                      )}
                    </TableBody>
                  </Table>
                </TableContainer>
              </Stack>
            ),
          )}

        {data &&
          data.totalCount >
            data.pageSize && (
            <Stack
              direction={{
                xs:
                  'column',
                sm:
                  'row',
              }}
              spacing={1.5}
              sx={{
                alignItems:
                  'center',
                justifyContent:
                  'space-between',
              }}
            >
              <Typography
                variant="body2"
                color="text.secondary"
              >
                {data.totalCount} Tasks
              </Typography>

              <Pagination
                page={
                  data.page
                }
                count={
                  pageCount
                }
                onChange={(
                  _,
                  page,
                ) =>
                  updateQuery({
                    page,
                  })
                }
              />
            </Stack>
          )}
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}