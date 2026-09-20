import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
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
  FormControlLabel,
  MenuItem,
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
  TextField,
  Typography,
} from '@mui/material'

import {
  useLocation,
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
  buildComplianceScheduledReviewSearchParams,
  complianceScheduledReviewScopeKeys,
  complianceScheduledReviewStatuses,
  readComplianceScheduledReviewQuery,
  type ComplianceScheduledReviewQueryState,
  type ComplianceScheduledReviewStatus,
} from '../../models/complianceOperationsScheduledReviewWorkspaceModel'

import {
  complianceScheduledReviewErrorMessage,
  getComplianceOperationsScheduledReviews,
  type ComplianceOperationsScheduledReviewsListResponse,
} from '../../../../services/api/complianceOperationsScheduledReviews'

function displayDate(
  value: string,
) {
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

function Metric(
  props: {
    label: string
    value: number
    detail: string
  },
) {
  return (
    <Card
      variant="outlined"
      sx={{
        height:
          '100%',
      }}
    >
      <CardContent>
        <Typography
          variant="overline"
          color="text.secondary"
        >
          {props.label}
        </Typography>

        <Typography
          variant="h4"
          sx={{
            fontWeight:
              800,
          }}
        >
          {
            props.value
              .toLocaleString()
          }
        </Typography>

        <Typography
          variant="caption"
          color="text.secondary"
        >
          {props.detail}
        </Typography>
      </CardContent>
    </Card>
  )
}

function QueueLoading() {
  return (
    <Stack
      spacing={2}
      aria-label="Loading Scheduled Reviews"
    >
      <Skeleton
        variant="rounded"
        height={118}
      />

      <Skeleton
        variant="rounded"
        height={420}
      />
    </Stack>
  )
}

function toggleValue<
  T extends string
>(
  values: readonly T[],
  value: T,
) {
  return values.includes(
    value,
  )
    ? values.filter(
        item =>
          item !==
          value,
      )
    : [
        ...values,
        value,
      ]
}

export default function
  ComplianceOperationsScheduledReviewWorkspacePage() {
  const navigate =
    useNavigate()

  const location =
    useLocation()

  const [
    searchParams,
    setSearchParams,
  ] =
    useSearchParams()

  const query =
    useMemo(
      () =>
        readComplianceScheduledReviewQuery(
          searchParams,
        ),
      [
        searchParams,
      ],
    )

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

  const queryKey =
    buildComplianceScheduledReviewSearchParams(
      query,
    ).toString()

  const requestKey =
    activeScopeKey
      ? `${activeScopeKey}:${queryKey}`
      : null

  const [
    responseState,
    setResponseState,
  ] =
    useState<{
      key: string
      value: ComplianceOperationsScheduledReviewsListResponse
      evaluatedAtMs: number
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
    refreshVersion,
    setRefreshVersion,
  ] =
    useState(
      0,
    )

  const response =
    responseState?.key ===
      requestKey
      ? responseState.value
      : null

  const evaluatedAtMs =
    responseState?.key ===
      requestKey
      ? responseState.evaluatedAtMs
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
      if (!requestKey) {
        return
      }

      const controller =
        new AbortController()

      let active =
        true

      void getComplianceOperationsScheduledReviews(
        readScope,
        query,
        controller.signal,
      )
        .then(
          value => {
            if (
              !active ||
              controller
                .signal
                .aborted
            ) {
              return
            }

            setResponseState({
              key:
                requestKey,

              value,

              evaluatedAtMs:
                Date.now(),
            })

            setErrorState(
              null,
            )

            setCompletedKey(
              requestKey,
            )
          },
        )
        .catch(
          caught => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setErrorState({
                key:
                  requestKey,

                message:
                  complianceScheduledReviewErrorMessage(
                    caught,
                  ),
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
      query,
      readScope,
      refreshVersion,
      requestKey,
    ],
  )

  const updateQuery =
    (
      patch:
        Partial<
          ComplianceScheduledReviewQueryState
        >,

      resetPage =
        true,
    ) => {
      const next = {
        ...query,
        ...patch,

        page:
          resetPage
            ? 1
            : (
                patch.page ??
                query.page
              ),
      }

      setSearchParams(
        buildComplianceScheduledReviewSearchParams(
          next,
        ),
      )
    }

  const openDetail =
    (
      id: string,
    ) => {
      const from =
        `${location.pathname}${location.search}`

      navigate(
        `/compliance/scheduled-reviews/${encodeURIComponent(
          id,
        )}?from=${encodeURIComponent(
          from,
        )}`,
      )
    }

  const summary =
    response?.summary

  return (
    <Box
      component="main"
      aria-label="Scheduled Review Center"
      aria-busy={
        loading
      }
      sx={{
        width:
          '100%',

        maxWidth:
          1800,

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
      <Stack spacing={2.5}>
        <Stack
          direction={{
            xs:
              'column',

            md:
              'row',
          }}
          spacing={1.5}
          sx={{
            justifyContent:
              'space-between',

            alignItems: {
              xs:
                'stretch',

              md:
                'center',
            },
          }}
        >
          <Box>
            <Typography
              variant="overline"
              color="text.secondary"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Compliance Operations
            </Typography>

            <Typography
              variant="h4"
              component="h1"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Scheduled Review Center
            </Typography>

            <Typography
              variant="body1"
              color="text.secondary"
              sx={{
                mt:
                  0.5,

                maxWidth:
                  900,
              }}
            >
              Execute recurring certification reviews against immutable generated snapshots. Review schedules and templates remain governed in Settings.
            </Typography>
          </Box>

          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
            }}
          >
            <Button
              variant="outlined"
              onClick={() =>
                navigate(
                  '/compliance',
                )
              }
            >
              Compliance Overview
            </Button>

            <Button
              onClick={() =>
                setRefreshVersion(
                  value =>
                    value +
                    1,
                )
              }
              disabled={
                loading
              }
            >
              Refresh
            </Button>
          </Stack>
        </Stack>

        <Paper
          component="nav"
          aria-label="Compliance Operations workspace navigation"
          variant="outlined"
          sx={{
            position:
              'sticky',
            top:
              72,
            zIndex:
              5,
            maxWidth:
              '100%',
            px:
              1,
            py:
              1,
            bgcolor:
              'background.paper',
          }}
        >
          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
              '& > .MuiButton-root': {
                minHeight:
                  40,
              },
            }}
          >
            <Button
              onClick={() =>
                navigate(
                  '/compliance',
                )
              }
            >
              Overview
            </Button>

            <Button
              onClick={() =>
                navigate(
                  '/compliance/inventory',
                )
              }
            >
              Asset Inventory
            </Button>

            <Button
              onClick={() =>
                navigate(
                  '/compliance/change-reviews',
                )
              }
            >
              Change Review Center
            </Button>

            <Button
              variant="contained"
              disableElevation
              aria-current="page"
            >
              Scheduled Review Center
            </Button>

            <Button
              onClick={() =>
                navigate(
                  '/compliance/settings',
                )
              }
            >
              Settings
            </Button>
          </Stack>
        </Paper>

        {!activeScopeKey && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Scheduled Reviews are unavailable for the current Compliance Operations access path.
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

        {loading && (
          <QueueLoading />
        )}

        {summary && (
          <Box
            sx={{
              display:
                'grid',

              gridTemplateColumns: {
                xs:
                  '1fr',

                sm:
                  'repeat(2,minmax(0,1fr))',

                md:
                  'repeat(4,minmax(0,1fr))',

                xl:
                  'repeat(7,minmax(0,1fr))',
              },

              gap:
                1.5,
            }}
          >
            <Metric
              label="Total"
              value={
                summary.total
              }
              detail="Authorized generated reviews"
            />

            <Metric
              label="Pending"
              value={
                summary.pending
              }
              detail="Not started"
            />

            <Metric
              label="In progress"
              value={
                summary.inProgress
              }
              detail="Certification underway"
            />

            <Metric
              label="Completed"
              value={
                summary.completed
              }
              detail="Attested reviews"
            />

            <Metric
              label="Cancelled"
              value={
                summary.cancelled
              }
              detail="Terminal cancellations"
            />

            <Metric
              label="Overdue"
              value={
                summary.overdue
              }
              detail="Past due and still open"
            />

            <Metric
              label="Assigned to me"
              value={
                summary.assignedToCurrentUser
              }
              detail="Current reviewer assignments"
            />
          </Box>
        )}

        <Paper
          variant="outlined"
          sx={{
            p:
              2,
          }}
        >
          <Stack spacing={2}>
            <Stack
              direction={{
                xs:
                  'column',

                lg:
                  'row',
              }}
              spacing={1.5}
              sx={{
                alignItems: {
                  xs:
                    'stretch',

                  lg:
                    'center',
                },
              }}
            >
              <TextField
                label="Search scheduled reviews"
                value={
                  query.search
                }
                size="small"
                onChange={
                  event =>
                    updateQuery({
                      search:
                        event.target
                          .value
                          .slice(
                            0,
                            200,
                          ),
                    })
                }
                slotProps={{
                  htmlInput: {
                    maxLength:
                      200,
                  },
                }}
                sx={{
                  minWidth: {
                    md:
                      320,
                  },
                }}
              />

              <FormControlLabel
                control={
                  <Checkbox
                    checked={
                      query.assignedToMeOnly
                    }
                    onChange={
                      event =>
                        updateQuery({
                          assignedToMeOnly:
                            event
                              .target
                              .checked,
                        })
                    }
                  />
                }
                label="Assigned to me"
              />

              <FormControlLabel
                control={
                  <Checkbox
                    checked={
                      query.overdueOnly
                    }
                    onChange={
                      event =>
                        updateQuery({
                          overdueOnly:
                            event
                              .target
                              .checked,
                        })
                    }
                  />
                }
                label="Overdue only"
              />

              <TextField
                select
                label="Sort"
                size="small"
                value={
                  query.sort
                }
                onChange={
                  event =>
                    updateQuery({
                      sort:
                        event.target
                          .value as
                          ComplianceScheduledReviewQueryState['sort'],
                    })
                }
                sx={{
                  minWidth:
                    160,
                }}
              >
                <MenuItem value="due">
                  Due date
                </MenuItem>

                <MenuItem value="scheduled">
                  Scheduled date
                </MenuItem>

                <MenuItem value="updated">
                  Updated
                </MenuItem>

                <MenuItem value="friendlynumber">
                  Review number
                </MenuItem>

                <MenuItem value="status">
                  Status
                </MenuItem>

                <MenuItem value="scope">
                  Scope
                </MenuItem>
              </TextField>

              <Button
                variant="outlined"
                onClick={() =>
                  updateQuery({
                    direction:
                      query.direction ===
                        'asc'
                        ? 'desc'
                        : 'asc',
                  })
                }
              >
                {
                  query.direction ===
                    'asc'
                    ? 'Ascending'
                    : 'Descending'
                }
              </Button>
            </Stack>

            <Box>
              <Typography
                variant="caption"
                color="text.secondary"
                sx={{
                  display:
                    'block',

                  mb:
                    0.75,
                }}
              >
                Status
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
                {
                  complianceScheduledReviewStatuses.map(
                    status => (
                      <Chip
                        key={
                          status
                        }
                        label={
                          status ===
                            'InProgress'
                            ? 'In progress'
                            : status
                        }
                        variant={
                          query.statuses.includes(
                            status,
                          )
                            ? 'filled'
                            : 'outlined'
                        }
                        color={
                          query.statuses.includes(
                            status,
                          )
                            ? 'primary'
                            : 'default'
                        }
                        onClick={() =>
                          updateQuery({
                            statuses:
                              toggleValue<
                                ComplianceScheduledReviewStatus
                              >(
                                query.statuses,
                                status,
                              ),
                          })
                        }
                      />
                    ),
                  )
                }
              </Stack>
            </Box>

            <Box>
              <Typography
                variant="caption"
                color="text.secondary"
                sx={{
                  display:
                    'block',

                  mb:
                    0.75,
                }}
              >
                Certification scope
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
                {
                  complianceScheduledReviewScopeKeys.map(
                    scopeKey => (
                      <Chip
                        key={
                          scopeKey
                        }
                        label={
                          scopeKey
                        }
                        variant={
                          query.scopeKeys.includes(
                            scopeKey,
                          )
                            ? 'filled'
                            : 'outlined'
                        }
                        color={
                          query.scopeKeys.includes(
                            scopeKey,
                          )
                            ? 'primary'
                            : 'default'
                        }
                        onClick={() =>
                          updateQuery({
                            scopeKeys:
                              toggleValue(
                                query.scopeKeys,
                                scopeKey,
                              ),
                          })
                        }
                      />
                    ),
                  )
                }
              </Stack>
            </Box>
          </Stack>
        </Paper>

        {response && (
          <Paper
            variant="outlined"
            sx={{
              overflow:
                'hidden',
            }}
          >
            <TableContainer
              role="region"
              tabIndex={0}
              aria-label="Scheduled Review queue table scroll region"
              sx={{
                maxWidth:
                  '100%',
                overflowX:
                  'auto',
              }}
            >
              <Table
                aria-label="Scheduled Review queue"
                sx={{
                  minWidth:
                    1180,
                }}
              >
                <TableHead>
                  <TableRow>
                    <TableCell>
                      Review
                    </TableCell>

                    <TableCell>
                      Scope
                    </TableCell>

                    <TableCell>
                      Status
                    </TableCell>

                    <TableCell>
                      Reviewer
                    </TableCell>

                    <TableCell>
                      Due
                    </TableCell>

                    <TableCell align="right">
                      Pending
                    </TableCell>

                    <TableCell align="right">
                      Approved
                    </TableCell>

                    <TableCell align="right">
                      Exceptions
                    </TableCell>

                    <TableCell>
                      Actions
                    </TableCell>
                  </TableRow>
                </TableHead>

                <TableBody>
                  {
                    response.items.map(
                      item => (
                        <TableRow
                          key={
                            item.id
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
                                {
                                  item.friendlyNumber
                                }
                              </Typography>

                              <Typography
                                variant="caption"
                                color="text.secondary"
                                sx={{
                                  maxWidth:
                                    300,
                                }}
                              >
                                {
                                  item.title
                                }
                              </Typography>
                            </Stack>
                          </TableCell>

                          <TableCell>
                            <Stack spacing={0.25}>
                              <Chip
                                size="small"
                                label={
                                  item.scopeKey
                                }
                                variant="outlined"
                              />

                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {
                                  item.responsibilityArea
                                }
                              </Typography>
                            </Stack>
                          </TableCell>

                          <TableCell>
                            <Chip
                              size="small"
                              label={
                                item.status ===
                                  'InProgress'
                                  ? 'In progress'
                                  : item.status
                              }
                              color={
                                item.status ===
                                  'Completed'
                                  ? 'success'
                                  : (
                                      item.status ===
                                        'Cancelled'
                                        ? 'default'
                                        : 'warning'
                                    )
                              }
                              variant="outlined"
                            />
                          </TableCell>

                          <TableCell>
                            {
                              item.assignedReviewer
                                .visible
                                ? (
                                    item.assignedReviewer
                                      .displayName ??
                                    item.assignedReviewer
                                      .userPrincipalName ??
                                    (
                                      item.assignedToCurrentUser
                                        ? 'Assigned to me'
                                        : 'Assigned reviewer'
                                    )
                                  )
                                : 'Restricted'
                            }
                          </TableCell>

                          <TableCell>
                            <Stack spacing={0.25}>
                              <Typography variant="body2">
                                {
                                  displayDate(
                                    item.dueAtUtc,
                                  )
                                }
                              </Typography>

                              {
                                (
                                  item.status ===
                                    'Pending' ||
                                  item.status ===
                                    'InProgress'
                                ) &&
                                evaluatedAtMs !==
                                null &&
                              Date.parse(
                                item.dueAtUtc,
                              ) <
                                evaluatedAtMs && (
                                  <Chip
                                    size="small"
                                    label="Overdue"
                                    color="error"
                                    variant="outlined"
                                  />
                                )
                              }
                            </Stack>
                          </TableCell>

                          <TableCell align="right">
                            {
                              item.pendingItemCount
                            }
                          </TableCell>

                          <TableCell align="right">
                            {
                              item.approvedItemCount
                            }
                          </TableCell>

                          <TableCell align="right">
                            {
                              item.exceptionItemCount
                            }
                          </TableCell>

                          <TableCell>
                            <Button
                              size="small"
                              variant="outlined"
                              onClick={() =>
                                openDetail(
                                  item.id,
                                )
                              }
                            >
                              Open review
                            </Button>
                          </TableCell>
                        </TableRow>
                      ),
                    )
                  }

                  {
                    response.items.length ===
                      0 && (
                      <TableRow>
                        <TableCell
                          colSpan={9}
                        >
                          <Alert
                            severity="info"
                            variant="outlined"
                          >
                            No Scheduled Reviews match the current authorized filters.
                          </Alert>
                        </TableCell>
                      </TableRow>
                    )
                  }
                </TableBody>
              </Table>
            </TableContainer>

            <TablePagination
              component="div"
              count={
                response.totalCount
              }
              page={
                Math.max(
                  0,
                  response.page -
                    1,
                )
              }
              rowsPerPage={
                response.pageSize
              }
              rowsPerPageOptions={[
                10,
                25,
                50,
                100,
                200,
              ]}
              onPageChange={
                (
                  _,
                  page,
                ) =>
                  updateQuery(
                    {
                      page:
                        page +
                        1,
                    },
                    false,
                  )
              }
              onRowsPerPageChange={
                event =>
                  updateQuery({
                    pageSize:
                      Number.parseInt(
                        event.target
                          .value,
                        10,
                      ),
                  })
              }
            />
          </Paper>
        )}
      </Stack>
    </Box>
  )
}