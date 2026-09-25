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
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControl,
  FormControlLabel,
  InputLabel,
  ListItemText,
  MenuItem,
  Paper,
  Select,
  Skeleton,
  Stack,
  Switch,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  TableSortLabel,
  TextField,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useSearchParams,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'

import {
  complianceScopeKey,
} from '../../security/complianceOperationsAccess'

import {
  complianceOperationsRequestScope,
} from '../../security/complianceOperationsSessionScope'

import {
  buildComplianceChangeReviewDetailPath,
  complianceChangeReviewCategories,
  complianceChangeReviewStatuses,
  parseComplianceChangeReviewQueryState,
  serializeComplianceChangeReviewQueryState,
  type ComplianceChangeReviewCategory,
  type ComplianceChangeReviewQueryState,
  type ComplianceChangeReviewSortField,
  type ComplianceChangeReviewStatus,
} from '../../models/complianceOperationsChangeReviewWorkspaceModel'

import {
  complianceChangeReviewCategoryLabel,
  complianceChangeReviewChangeTypeLabel,
  complianceChangeReviewSubjectLabel,
} from '../../models/complianceOperationsChangeReviewPresentationModel'

import ComplianceOperationsChangeReviewInlineActionDialog, {
  type ComplianceOperationsChangeReviewInlineAction,
} from './ComplianceOperationsChangeReviewInlineActionDialog'

import {
  bulkApproveComplianceChangeReviews,
  complianceChangeReviewErrorMessage,
  getComplianceOperationsChangeReviews,
  type ComplianceOperationsChangeReviewListItem,
  type ComplianceOperationsChangeReviewsListResponse,
} from '../../../../services/api/complianceOperationsChangeReviews'

function displayDate(
  value: string | null,
) {
  if (!value) {
    return 'Not available'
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

function reviewerLabel(
  item:
    ComplianceOperationsChangeReviewListItem,
) {
  const reviewer =
    item.assignedReviewer

  if (!reviewer.visible) {
    return 'Restricted'
  }

  return (
    reviewer.displayName ??
    reviewer.userPrincipalName ??
    (
      reviewer.userId
        ? 'Assigned reviewer'
        : 'Unassigned'
    )
  )
}

function SummaryCard(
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
        minWidth:
          0,
      }}
    >
      <CardContent>
        <Stack
          spacing={0.5}
        >
          <Typography
            variant="overline"
            color="text.secondary"
            sx={{
              fontWeight:
                700,
            }}
          >
            {props.label}
          </Typography>

          <Typography
            variant="h5"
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
        </Stack>
      </CardContent>
    </Card>
  )
}

function LoadingState() {
  return (
    <Stack
      spacing={1.5}
      aria-label="Loading Change Reviews"
    >
      <Skeleton
        variant="rounded"
        height={112}
      />
      <Skeleton
        variant="rounded"
        height={420}
      />
    </Stack>
  )
}

function statusColor(
  status:
    ComplianceChangeReviewStatus,
):
  | 'default'
  | 'success'
  | 'warning'
  | 'error'
  | 'info' {
  switch (status) {
    case 'Approved':
      return 'success'
    case 'Declined':
      return 'error'
    case 'Resolved':
      return 'info'
    default:
      return 'warning'
  }
}

export default function
  ComplianceOperationsChangeReviewWorkspacePage() {
  const { refreshVersion: workspaceRefreshVersion } = useComplianceWorkspace()
  const navigate =
    useNavigate()

  const [
    searchParams,
    setSearchParams,
  ] =
    useSearchParams()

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

  const queryState =
    useMemo(
      () =>
        parseComplianceChangeReviewQueryState(
          searchParams,
        ),
      [
        searchParams,
      ],
    )

  const queryKey =
    serializeComplianceChangeReviewQueryState(
      queryState,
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
      value: ComplianceOperationsChangeReviewsListResponse
    } | null>(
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
    completedKey,
    setCompletedKey,
  ] =
    useState<string | null>(
      null,
    )

  const [
    refreshVersion,
    setRefreshVersion,
  ] =
    useState(
      0,
    )

  const [
    selectionState,
    setSelectionState,
  ] =
    useState<{
      key: string
      ids: ReadonlySet<string>
    } | null>(
      null,
    )

  const [
    bulkDialogOpen,
    setBulkDialogOpen,
  ] =
    useState(
      false,
    )

  const [
    bulkReason,
    setBulkReason,
  ] =
    useState(
      '',
    )

  const [
    actionBusy,
    setActionBusy,
  ] =
    useState(
      false,
    )

  const [
    operationMessage,
    setOperationMessage,
  ] =
    useState<string | null>(
      null,
    )

  const [
    inlineAction,
    setInlineAction,
  ] =
    useState<
      ComplianceOperationsChangeReviewInlineAction
      | null
    >(
      null,
    )

  const response =
    responseState?.key ===
      requestKey
      ? responseState.value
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

  const organizationTarget =
    activeScope?.target.kind ===
    'Organization'
  const selectedIds =
    selectionState?.key ===
      requestKey
      ? new Set(
          Array.from(
            selectionState.ids,
          ).filter(
            id =>
              Boolean(
                organizationTarget &&
                response?.items.some(
                  item =>
                    item.id ===
                      id &&
                    item.status ===
                      'Pending' &&
                    item.capabilities
                      .canBulkApprove,
                ),
              ),
          ),
        )
      : new Set<string>()

  const setSelectedIds =
    useCallback(
      (
        value:
          ReadonlySet<string>
          | ((
              current:
                ReadonlySet<string>,
            ) =>
              ReadonlySet<string>),
      ) => {
        if (!requestKey) {
          return
        }

        setSelectionState(
          current => {
            const currentIds =
              current?.key ===
                requestKey
                ? current.ids
                : new Set<string>()

            const selectableIds =
              new Set(
                (
                  response?.items ??
                  []
                )
                  .filter(
                    item =>
                      Boolean(
                        organizationTarget &&
                        item.status ===
                          'Pending' &&
                        item.capabilities
                          .canBulkApprove,
                      ),
                  )
                  .map(
                    item =>
                      item.id,
                  ),
              )

            const normalizedCurrent =
              new Set(
                Array.from(
                  currentIds,
                ).filter(
                  id =>
                    selectableIds.has(
                      id,
                    ),
                ),
              )

            const nextIds =
              typeof value ===
                'function'
                ? value(
                    normalizedCurrent,
                  )
                : value

            return {
              key:
                requestKey,
              ids:
                new Set(
                  nextIds,
                ),
            }
          },
        )
      },
      [
        organizationTarget,
        requestKey,
        response,
      ],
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

      void getComplianceOperationsChangeReviews(
        readScope,
        queryState,
        controller.signal,
      )
        .then(
          value => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setResponseState({
                key:
                  requestKey,
                value,
              })
              setErrorState(
                null,
              )
              setCompletedKey(
                requestKey,
              )
            }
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
                  complianceChangeReviewErrorMessage(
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
      queryKey,
      queryState,
      readScope,
      refreshVersion,
      workspaceRefreshVersion,
      requestKey,
    ],
  )


  const setQuery =
    useCallback(
      (
        patch:
          Partial<
            ComplianceChangeReviewQueryState
          >,
        resetPage = true,
      ) => {
        const next = {
          ...queryState,
          ...patch,
          page:
            resetPage
              ? 1
              : (
                  patch.page ??
                  queryState.page
                ),
        }

        setSearchParams(
          serializeComplianceChangeReviewQueryState(
            next,
          ),
          {
            replace:
              true,
          },
        )
      },
      [
        queryState,
        setSearchParams,
      ],
    )

  const openReview =
    useCallback(
      (
        item:
          ComplianceOperationsChangeReviewListItem,
      ) => {
        navigate(
          buildComplianceChangeReviewDetailPath(
            item.id,
            queryKey,
          ),
        )
      },
      [
        navigate,
        queryKey,
      ],
    )

  const selectableRows =
    response
      ?.items
      .filter(
        item =>
          organizationTarget &&
          item.status ===
            'Pending' &&
          item.capabilities
            .canBulkApprove,
      ) ??
    []

  const selectedRows =
    response
      ?.items
      .filter(
        item =>
          selectedIds.has(
            item.id,
          ),
      ) ??
    []

  const allVisibleSelected =
    selectableRows.length >
      0 &&
    selectableRows.every(
      item =>
        selectedIds.has(
          item.id,
        ),
    )

  const someVisibleSelected =
    selectableRows.some(
      item =>
        selectedIds.has(
          item.id,
        ),
    )

  const toggleAllVisible =
    () => {
      setSelectedIds(
        current => {
          const next =
            new Set(
              current,
            )

          if (
            allVisibleSelected
          ) {
            for (
              const item
              of selectableRows
            ) {
              next.delete(
                item.id,
              )
            }
          }
          else {
            for (
              const item
              of selectableRows
            ) {
              if (
                next.size >=
                100
              ) {
                break
              }

              next.add(
                item.id,
              )
            }
          }

          return next
        },
      )
    }

  const toggleSelected =
    (
      item:
        ComplianceOperationsChangeReviewListItem,
    ) => {
      setSelectedIds(
        current => {
          const next =
            new Set(
              current,
            )

          if (
            next.has(
              item.id,
            )
          ) {
            next.delete(
              item.id,
            )
          }
          else if (
            next.size <
            100
          ) {
            next.add(
              item.id,
            )
          }

          return next
        },
      )
    }

  const sortBy =
    (
      field:
        ComplianceChangeReviewSortField,
    ) => {
      const direction =
        queryState.sort ===
          field &&
        queryState.direction ===
          'asc'
          ? 'desc'
          : 'asc'

      setQuery({
        sort:
          field,
        direction,
      })
    }

  const completeInlineAction =
    (
      itemId:
        string,
      message:
        string,
    ) => {
      setInlineAction(
        null,
      )

      setSelectedIds(
        current => {
          const next =
            new Set(
              current,
            )

          next.delete(
            itemId,
          )

          return next
        },
      )

      setOperationMessage(
        message,
      )

      /*
       * STEP240OBR34D_MUTATION_REFRESH
       * Re-read the server-backed queue after every successful inline
       * decision. The refreshed record carries the new concurrency
       * token and canonical lifecycle state.
       */
      setRefreshVersion(
        value =>
          value +
          1,
      )
    }

  const runBulkApproval =
    async () => {
      if (
        selectedRows.length ===
        0
      ) {
        return
      }

      setActionBusy(
        true,
      )
      setOperationMessage(
        null,
      )

      try {
        const result =
          await bulkApproveComplianceChangeReviews(
            readScope,
            selectedRows.map(
              item => ({
                changeReviewId:
                  item.id,
                expectedConcurrencyToken:
                  item.concurrencyToken,
                categoryKey:
                  item.categoryKey,
                reason:
                  bulkReason,
              }),
            ),
          )

        setBulkDialogOpen(
          false,
        )
        setBulkReason(
          '',
        )
        setSelectedIds(
          new Set(),
        )
        setOperationMessage(
          result.failedCount ===
            0
            ? `${result.succeededCount} Change Review${
                result.succeededCount === 1
                  ? ''
                  : 's'
              } approved.`
            : `${result.succeededCount} approved; ${result.failedCount} failed. Use Refresh status and review the failed records before retrying.`,
        )
        setRefreshVersion(
          value =>
            value +
            1,
        )
      }
      catch (caught) {
        setOperationMessage(
          complianceChangeReviewErrorMessage(
            caught,
          ),
        )
      }
      finally {
        setActionBusy(
          false,
        )
      }
    }

  return (
    <Box
      component="main"
      aria-label="Change Review Center"
      aria-busy={
        loading
      }
      sx={{
        width:
          '100%',
        maxWidth:
          1900,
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
      <Stack
        spacing={2.5}
      >
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={2}
          sx={{
            alignItems: {
              xs:
                'flex-start',
              md:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <Box>
            <Typography
              variant="h4"
              component="h1"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Change Review Center
            </Typography>

            <Typography
              variant="body1"
              color="text.secondary"
              sx={{
                mt:
                  0.5,
                maxWidth:
                  920,
              }}
            >
              Review governed inventory changes for the active Compliance Operations target. Decisions remain subject-aware, concurrency-protected, and server-authorized.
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
            {context
              ?.targetOrganizationName && (
              <Chip
                label={
                  context
                    .targetOrganizationName
                }
                variant="outlined"
              />
            )}

            {activeScope && (
              <Chip
                label={
                  activeScope
                    .target
                    .kind ===
                    'ProviderSelf'
                    ? 'Provider self'
                    : (
                        context
                          ?.accessPath ===
                          'ProviderDelegated'
                          ? 'Provider delegated'
                          : 'Organization'
                      )
                }
                color="primary"
                variant="outlined"
              />
            )}
          </Stack>
        </Stack>


        {!activeScopeKey && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Change Review Center is unavailable for the current workspace access path.
          </Alert>
        )}

        {operationMessage && (
          <Alert
            severity="info"
            variant="outlined"
            onClose={() =>
              setOperationMessage(
                null,
              )
            }
          >
            {operationMessage}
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
          <LoadingState />
        )}

        {response && (
          <>
            <Box
              sx={{
                display:
                  'grid',
                gridTemplateColumns: {
                  xs:
                    '1fr',
                  sm:
                    'repeat(2,minmax(0,1fr))',
                  lg:
                    'repeat(4,minmax(0,1fr))',
                  xl:
                    'repeat(7,minmax(0,1fr))',
                },
                gap:
                  1.5,
              }}
            >
              <SummaryCard
                label="Total"
                value={
                  response
                    .summary
                    .total
                }
                detail="Authorized records"
              />
              <SummaryCard
                label="Pending"
                value={
                  response
                    .summary
                    .pending
                }
                detail="Awaiting decision"
              />
              <SummaryCard
                label="Approved"
                value={
                  response
                    .summary
                    .approved
                }
                detail="Approved changes"
              />
              <SummaryCard
                label="Declined"
                value={
                  response
                    .summary
                    .declined
                }
                detail="Remediation required"
              />
              <SummaryCard
                label="Resolved"
                value={
                  response
                    .summary
                    .resolved
                }
                detail="Remediation closed"
              />
              <SummaryCard
                label="Overdue"
                value={
                  response
                    .summary
                    .overdue
                }
                detail="Past due"
              />
              <SummaryCard
                label="Assigned to me"
                value={
                  response
                    .summary
                    .assignedToCurrentUser
                }
                detail="Current reviewer"
              />
            </Box>

            <Paper
              variant="outlined"
              sx={{
                p:
                  2,
              }}
            >
              <Stack
                spacing={2}
              >
                <Box
                  sx={{
                    display:
                      'grid',
                    gridTemplateColumns: {
                      xs:
                        '1fr',
                      md:
                        'minmax(220px,2fr) minmax(180px,1fr) minmax(220px,1.25fr)',
                    },
                    gap:
                      1.5,
                  }}
                >
                  <TextField
                    label="Search Change Reviews"
                    value={
                      queryState.search
                    }
                    onChange={
                      event =>
                        setQuery({
                          search:
                            event
                              .target
                              .value,
                        })
                    }
                    slotProps={{
                      htmlInput: {
                        maxLength:
                          200,
                      },
                    }}
                  />

                  <FormControl>
                    <InputLabel id="change-review-status-filter-label">
                      Status
                    </InputLabel>
                    <Select
                      labelId="change-review-status-filter-label"
                      multiple
                      label="Status"
                      value={
                        queryState
                          .statuses as
                            ComplianceChangeReviewStatus[]
                      }
                      onChange={
                        event => {
                          const value =
                            event
                              .target
                              .value

                          setQuery({
                            statuses:
                              (
                                typeof value ===
                                  'string'
                                  ? value.split(',')
                                  : value
                              )
                                .filter(
                                  (
                                    item,
                                  ): item is ComplianceChangeReviewStatus =>
                                    (
                                      complianceChangeReviewStatuses as
                                        readonly string[]
                                    ).includes(
                                      item,
                                    ),
                                ),
                          })
                        }
                      }
                      renderValue={
                        selected =>
                          selected
                            .join(
                              ', ',
                            )
                      }
                    >
                      {complianceChangeReviewStatuses.map(
                        status => (
                          <MenuItem
                            key={
                              status
                            }
                            value={
                              status
                            }
                          >
                            <Checkbox
                              checked={
                                queryState
                                  .statuses
                                  .includes(
                                    status,
                                  )
                              }
                            />
                            <ListItemText
                              primary={
                                status
                              }
                            />
                          </MenuItem>
                        ),
                      )}
                    </Select>
                  </FormControl>

                  <FormControl>
                    <InputLabel id="change-review-category-filter-label">
                      Category
                    </InputLabel>
                    <Select
                      labelId="change-review-category-filter-label"
                      multiple
                      label="Category"
                      value={
                        queryState
                          .categories as
                            ComplianceChangeReviewCategory[]
                      }
                      onChange={
                        event => {
                          const value =
                            event
                              .target
                              .value

                          setQuery({
                            categories:
                              (
                                typeof value ===
                                  'string'
                                  ? value.split(',')
                                  : value
                              )
                                .filter(
                                  (
                                    item,
                                  ): item is ComplianceChangeReviewCategory =>
                                    (
                                      complianceChangeReviewCategories as
                                        readonly string[]
                                    ).includes(
                                      item,
                                    ),
                                ),
                          })
                        }
                      }
                      renderValue={
                        selected =>
                          selected
                            .join(
                              ', ',
                            )
                      }
                    >
                      {complianceChangeReviewCategories.map(
                        category => (
                          <MenuItem
                            key={
                              category
                            }
                            value={
                              category
                            }
                          >
                            <Checkbox
                              checked={
                                queryState
                                  .categories
                                  .includes(
                                    category,
                                  )
                              }
                            />
                            <ListItemText
                              primary={
                                category
                              }
                            />
                          </MenuItem>
                        ),
                      )}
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
                  spacing={1.5}
                  sx={{
                    alignItems: {
                      xs:
                        'stretch',
                      sm:
                        'center',
                    },
                    justifyContent:
                      'space-between',
                  }}
                >
                  <Stack
                    direction={{
                      xs:
                        'column',
                      sm:
                        'row',
                    }}
                    spacing={1.5}
                  >
                    <FormControlLabel
                      control={
                        <Switch
                          checked={
                            queryState
                              .assignedToMeOnly
                          }
                          onChange={
                            event =>
                              setQuery({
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
                        <Switch
                          checked={
                            queryState
                              .overdueOnly
                          }
                          onChange={
                            event =>
                              setQuery({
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
                  </Stack>

                  {organizationTarget &&
                    selectedIds.size >
                      0 && (
                    <Button
                      variant="contained"
                      onClick={() =>
                        setBulkDialogOpen(
                          true,
                        )
                      }
                      disabled={
                        actionBusy
                      }
                    >
                      Approve selected ({selectedIds.size})
                    </Button>
                  )}
                </Stack>
              </Stack>
            </Paper>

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
                aria-label="Change Reviews table scroll region"
                sx={{
                  maxWidth:
                    '100%',
                  overflowX:
                    'auto',
                }}
              >
                <Table
                  stickyHeader
                  size="small"
                  aria-label="Change Reviews"
                  sx={{
                    minWidth:
                      1320,
                  }}
                >
                  <TableHead>
                    <TableRow>
                      {organizationTarget && (
                        <TableCell
                          padding="checkbox"
                        >
                          <Checkbox
                            slotProps={{
                              input: {
                                'aria-label':
                                  'Select all bulk-approvable Change Reviews on this page',
                              },
                            }}
                            checked={
                              allVisibleSelected
                            }
                            indeterminate={
                              someVisibleSelected &&
                              !allVisibleSelected
                            }
                            disabled={
                              selectableRows.length ===
                              0
                            }
                            onChange={
                              toggleAllVisible
                            }
                          />
                        </TableCell>
                      )}

                      <TableCell>
                        <TableSortLabel
                          active={
                            queryState.sort ===
                            'friendlynumber'
                          }
                          direction={
                            queryState.sort ===
                            'friendlynumber'
                              ? queryState.direction
                              : 'asc'
                          }
                          onClick={() =>
                            sortBy(
                              'friendlynumber',
                            )
                          }
                        >
                          Review
                        </TableSortLabel>
                      </TableCell>

                      <TableCell>
                        Title
                      </TableCell>

                      <TableCell>
                        <TableSortLabel
                          active={
                            queryState.sort ===
                            'category'
                          }
                          direction={
                            queryState.sort ===
                            'category'
                              ? queryState.direction
                              : 'asc'
                          }
                          onClick={() =>
                            sortBy(
                              'category',
                            )
                          }
                        >
                          Category
                        </TableSortLabel>
                      </TableCell>

                      <TableCell>
                        <TableSortLabel
                          active={
                            queryState.sort ===
                            'status'
                          }
                          direction={
                            queryState.sort ===
                            'status'
                              ? queryState.direction
                              : 'asc'
                          }
                          onClick={() =>
                            sortBy(
                              'status',
                            )
                          }
                        >
                          Status
                        </TableSortLabel>
                      </TableCell>

                      <TableCell>
                        Reviewer
                      </TableCell>

                      <TableCell>
                        <TableSortLabel
                          active={
                            queryState.sort ===
                            'due'
                          }
                          direction={
                            queryState.sort ===
                            'due'
                              ? queryState.direction
                              : 'asc'
                          }
                          onClick={() =>
                            sortBy(
                              'due',
                            )
                          }
                        >
                          Due
                        </TableSortLabel>
                      </TableCell>

                      <TableCell>
                        <TableSortLabel
                          active={
                            queryState.sort ===
                            'detected'
                          }
                          direction={
                            queryState.sort ===
                            'detected'
                              ? queryState.direction
                              : 'asc'
                          }
                          onClick={() =>
                            sortBy(
                              'detected',
                            )
                          }
                        >
                          Detected
                        </TableSortLabel>
                      </TableCell>

                      <TableCell
                        align="right"
                      >
                        Actions
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {response.items.length ===
                      0 && (
                      <TableRow>
                        <TableCell
                          colSpan={
                            organizationTarget
                              ? 9
                              : 8
                          }
                        >
                          <Typography
                            color="text.secondary"
                          >
                            No authorized Change Reviews match the current filters.
                          </Typography>
                        </TableCell>
                      </TableRow>
                    )}

                    {response.items.map(
                      item => {
                        const selectable =
                          organizationTarget &&
                          item.status ===
                            'Pending' &&
                          item.capabilities
                            .canBulkApprove

                        return (
                          <TableRow
                            key={
                              item.id
                            }
                            hover
                            tabIndex={0}
                            role="link"
                            aria-label={`Open Change Review ${item.friendlyNumber}`}
                            onClick={() =>
                              openReview(
                                item,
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
                                  event
                                    .preventDefault()
                                  openReview(
                                    item,
                                  )
                                }
                              }
                            }
                            sx={{
                              cursor:
                                'pointer',
                            }}
                          >
                            {organizationTarget && (
                              <TableCell
                                padding="checkbox"
                                onClick={
                                  event =>
                                    event
                                      .stopPropagation()
                                }
                              >
                                <Checkbox
                                  checked={
                                    selectedIds.has(
                                      item.id,
                                    )
                                  }
                                  disabled={
                                    !selectable
                                  }
                                  slotProps={{
                                    input: {
                                      'aria-label':
                                        `Select ${item.friendlyNumber} for bulk approval`,
                                    },
                                  }}
                                  onChange={() =>
                                    toggleSelected(
                                      item,
                                    )
                                  }
                                />
                              </TableCell>
                            )}

                            <TableCell>
                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    800,
                                }}
                              >
                                {
                                  item.friendlyNumber
                                }
                              </Typography>

                              {item.assignedToCurrentUser && (
                                <Chip
                                  size="small"
                                  label="Assigned to me"
                                  variant="outlined"
                                  sx={{
                                    mt:
                                      0.5,
                                  }}
                                />
                              )}
                            </TableCell>

                            <TableCell>
                              <Typography
                                variant="body2"
                                sx={{
                                  maxWidth:
                                    420,
                                  fontWeight:
                                    700,
                                }}
                              >
                                {
                                  complianceChangeReviewChangeTypeLabel(
                                    item.changeType,
                                  )
                                }
                              </Typography>
                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {
                                  complianceChangeReviewSubjectLabel(
                                    item.subjectObjectKind,
                                  )
                                }
                              </Typography>
                            </TableCell>

                            <TableCell>
                              {
                                complianceChangeReviewCategoryLabel(
                                  item.categoryKey,
                                )
                              }
                            </TableCell>

                            <TableCell>
                              <Chip
                                size="small"
                                label={
                                  item.status
                                }
                                color={
                                  statusColor(
                                    item.status,
                                  )
                                }
                                variant="outlined"
                              />
                            </TableCell>

                            <TableCell>
                              {
                                reviewerLabel(
                                  item,
                                )
                              }
                            </TableCell>

                            <TableCell>
                              {
                                displayDate(
                                  item.dueAtUtc,
                                )
                              }
                            </TableCell>

                            <TableCell>
                              {
                                displayDate(
                                  item.detectedAtUtc,
                                )
                              }
                            </TableCell>

                            <TableCell
                              align="right"
                              onClick={
                                event =>
                                  event.stopPropagation()
                              }
                              onKeyDown={
                                event =>
                                  event.stopPropagation()
                              }
                            >
                              {/* STEP240OBR34D_INLINE_ROW_ACTIONS */}
                              <Stack
                                direction="row"
                                spacing={0.75}
                                useFlexGap
                                sx={{
                                  justifyContent:
                                    'flex-end',
                                  flexWrap:
                                    'wrap',
                                  minWidth:
                                    150,
                                }}
                              >
                                {organizationTarget &&
                                  item.status ===
                                    'Pending' &&
                                  item.capabilities
                                    .canApprove && (
                                  <Button
                                    size="small"
                                    variant="outlined"
                                    disabled={
                                      actionBusy
                                    }
                                    aria-label={`Approve ${item.friendlyNumber}`}
                                    onClick={() =>
                                      setInlineAction({
                                        kind:
                                          'approve',
                                        item,
                                      })
                                    }
                                  >
                                    Approve
                                  </Button>
                                )}

                                {organizationTarget &&
                                  item.status ===
                                    'Pending' &&
                                  item.capabilities
                                    .canDecline && (
                                  <Button
                                    size="small"
                                    variant="outlined"
                                    color="error"
                                    disabled={
                                      actionBusy
                                    }
                                    aria-label={`Decline ${item.friendlyNumber}`}
                                    onClick={() =>
                                      setInlineAction({
                                        kind:
                                          'decline',
                                        item,
                                      })
                                    }
                                  >
                                    Decline
                                  </Button>
                                )}

                                {(
                                  !organizationTarget ||
                                  item.status !==
                                    'Pending' ||
                                  (
                                    !item.capabilities
                                      .canApprove &&
                                    !item.capabilities
                                      .canDecline
                                  )
                                ) && (
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    View only
                                  </Typography>
                                )}
                              </Stack>
                            </TableCell>
                          </TableRow>
                        )
                      },
                    )}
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
                    setQuery(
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
                    setQuery({
                      pageSize:
                        Number.parseInt(
                          event
                            .target
                            .value,
                          10,
                        ) as
                          | 25
                          | 50
                          | 100
                          | 200,
                    })
                }
              />
            </Paper>
          </>
        )}
      </Stack>

      {activeScopeKey && (
        <ComplianceOperationsChangeReviewInlineActionDialog
          key={
            inlineAction
              ? `${inlineAction.kind}:${inlineAction.item.id}`
              : 'closed'
          }

          readScope={
            readScope
          }
          scopeKey={
            activeScopeKey
          }
          action={
            inlineAction
          }
          onClose={() =>
            setInlineAction(
              null,
            )
          }
          onCompleted={
            completeInlineAction
          }
        />
      )}

      <Dialog
        open={
          bulkDialogOpen
        }
        onClose={
          actionBusy
            ? undefined
            : () =>
                setBulkDialogOpen(
                  false,
                )
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Approve selected Change Reviews
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            <Alert
              severity="info"
              variant="outlined"
            >
              Each selected Change Review is authorized and concurrency-checked independently. A stale or denied item can fail without changing the other records.
            </Alert>

            <Typography>
              {selectedRows.length} Change Review{
                selectedRows.length ===
                  1
                  ? ''
                  : 's'
              } selected.
            </Typography>

            <TextField
              label="Reason (optional)"
              value={
                bulkReason
              }
              multiline
              minRows={3}
              slotProps={{
                htmlInput: {
                  maxLength:
                    4000,
                },
              }}
              onChange={
                event =>
                  setBulkReason(
                    event
                      .target
                      .value,
                  )
              }
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            onClick={() =>
              setBulkDialogOpen(
                false,
              )
            }
            disabled={
              actionBusy
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            onClick={() =>
              void runBulkApproval()
            }
            disabled={
              actionBusy ||
              selectedRows.length ===
                0
            }
          >
            Approve selected
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}
