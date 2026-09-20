import type {
  ReactNode,
} from 'react'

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
  Divider,
  Paper,
  Skeleton,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useParams,
  useSearchParams,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import ComplianceOperationsScheduledReviewRemediationPicker, {
  type ComplianceOperationsScheduledReviewRemediationSelection,
} from './ComplianceOperationsScheduledReviewRemediationPicker'

import {
  complianceScopeKey,
} from '../../security/complianceOperationsAccess'

import {
  complianceOperationsRequestScope,
} from '../../security/complianceOperationsSessionScope'

import {
  buildComplianceScheduledReviewSubjectPath,
  complianceScheduledReviewReturnPath,
} from '../../models/complianceOperationsScheduledReviewWorkspaceModel'

import {
  attestComplianceScheduledReview,
  bulkApproveComplianceScheduledReviewItems,
  complianceScheduledReviewErrorMessage,
  dispositionComplianceScheduledReviewItem,
  getComplianceOperationsScheduledReviewDetail,
  type ComplianceOperationsScheduledReviewDetailResponse,
  type ComplianceOperationsScheduledReviewItem,
  type ComplianceOperationsScheduledReviewUserReference,
} from '../../../../services/api/complianceOperationsScheduledReviews'

type ActionKind =
  | 'approve'
  | 'exception'
  | 'bulk'
  | 'attest'
  | null

type SnapshotRow =
  Readonly<{
    key: string
    value: string
  }>

const guid =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i

function validId(
  value:
    string
    | undefined,
) {
  return Boolean(
    value &&
    guid.test(
      value,
    ),
  )
}

function displayDate(
  value:
    string
    | null,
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

function displayUser(
  value:
    ComplianceOperationsScheduledReviewUserReference,
) {
  if (!value.visible) {
    return 'Restricted'
  }

  return (
    value.displayName ??
    value.userPrincipalName ??
    (
      value.userId
        ? 'Authorized user'
        : 'Not assigned'
    )
  )
}

function scalarDisplay(
  value: unknown,
) {
  if (
    value ===
      null ||
    value ===
      undefined
  ) {
    return 'null'
  }

  if (
    typeof value ===
      'string' ||
    typeof value ===
      'number' ||
    typeof value ===
      'boolean'
  ) {
    return String(
      value,
    )
  }

  try {
    const serialized =
      JSON.stringify(
        value,
      )

    return serialized.length >
      800
      ? `${serialized.slice(
          0,
          797,
        )}...`
      : serialized
  }
  catch {
    return 'Unrenderable value'
  }
}

function snapshotRows(
  value:
    string
    | null,
): readonly SnapshotRow[] {
  if (!value) {
    return []
  }

  try {
    const parsed: unknown =
      JSON.parse(
        value,
      )

    if (
      parsed !==
        null &&
      typeof parsed ===
        'object' &&
      !Array.isArray(
        parsed,
      )
    ) {
      return Object.entries(
        parsed as
          Record<
            string,
            unknown
          >,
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
              key,
              item,
            ],
          ) => ({
            key,

            value:
              scalarDisplay(
                item,
              ),
          }),
        )
    }

    return [
      {
        key:
          'value',

        value:
          scalarDisplay(
            parsed,
          ),
      },
    ]
  }
  catch {
    return [
      {
        key:
          'value',

        value:
          'Snapshot content is not valid structured JSON.',
      },
    ]
  }
}

function reminderText(
  value: string,
) {
  try {
    const parsed: unknown =
      JSON.parse(
        value,
      )

    if (
      Array.isArray(
        parsed,
      ) &&
      parsed.every(
        item =>
          typeof item ===
            'number',
      )
    ) {
      return parsed.length ===
        0
        ? 'No reminders'
        : parsed
            .map(
              item =>
                `${item} day${
                  item ===
                    1
                    ? ''
                    : 's'
                }`,
            )
            .join(
              ', ',
            )
    }
  }
  catch {
    // Fall through to unavailable text.
  }

  return 'Reminder plan unavailable'
}

function Field(
  props: {
    label: string
    value: string
  },
) {
  return (
    <Box
      sx={{
        minWidth:
          0,
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',

          fontWeight:
            700,
        }}
      >
        {props.label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          overflowWrap:
            'anywhere',
        }}
      >
        {props.value}
      </Typography>
    </Box>
  )
}

function FieldGrid(
  props: {
    children:
      ReactNode
  },
) {
  return (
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
            'repeat(3,minmax(0,1fr))',
        },

        gap:
          2,
      }}
    >
      {props.children}
    </Box>
  )
}

function DetailLoading() {
  return (
    <Stack
      spacing={1.5}
      aria-label="Loading Scheduled Review detail"
    >
      <Skeleton
        variant="rounded"
        height={150}
      />

      <Skeleton
        variant="rounded"
        height={460}
      />
    </Stack>
  )
}

export default function
  ComplianceOperationsScheduledReviewDetailWorkspacePage() {
  const navigate =
    useNavigate()

  const {
    scheduledReviewId,
  } =
    useParams<{
      scheduledReviewId:
        string
    }>()

  const [
    searchParams,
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

  const validReviewId =
    validId(
      scheduledReviewId,
    )
      ? scheduledReviewId!
      : null

  const recordKey =
    activeScopeKey &&
    validReviewId
      ? `${activeScopeKey}:${validReviewId}`
      : null

  const [
    detailState,
    setDetailState,
  ] =
    useState<{
      key: string
      value: ComplianceOperationsScheduledReviewDetailResponse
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

  const [
    actionKind,
    setActionKind,
  ] =
    useState<ActionKind>(
      null,
    )

  const [
    actionItem,
    setActionItem,
  ] =
    useState<
      ComplianceOperationsScheduledReviewItem
      | null
    >(
      null,
    )

  const [
    selectedRemediation,
    setSelectedRemediation,
  ] =
    useState<
      ComplianceOperationsScheduledReviewRemediationSelection
      | null
    >(
      null,
    )

  const [
    reason,
    setReason,
  ] =
    useState(
      '',
    )

  const [
    attestation,
    setAttestation,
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
    actionMessage,
    setActionMessage,
  ] =
    useState<
      string
      | null
    >(
      null,
    )

  const [
    selectedItemIds,
    setSelectedItemIds,
  ] =
    useState<
      ReadonlySet<string>
    >(
      new Set<string>(),
    )

  const [
    snapshotItemId,
    setSnapshotItemId,
  ] =
    useState<
      string
      | null
    >(
      null,
    )

  const detail =
    detailState?.key ===
      recordKey
      ? detailState.value
      : null

  const error =
    errorState?.key ===
      recordKey
      ? errorState.message
      : null

  const loading =
    Boolean(
      recordKey &&
      completedKey !==
        recordKey,
    )

  const organizationTarget =
    activeScope?.target.kind ===
    'Organization'

  const returnPath =
    complianceScheduledReviewReturnPath(
      searchParams.get(
        'from',
      ),
    )

  useEffect(
    () => {
      if (
        !recordKey ||
        !validReviewId
      ) {
        return
      }

      const controller =
        new AbortController()

      let active =
        true

      void getComplianceOperationsScheduledReviewDetail(
        readScope,
        validReviewId,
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

            setDetailState({
              key:
                recordKey,

              value,
            })

            setErrorState(
              null,
            )

            setCompletedKey(
              recordKey,
            )

            setSelectedItemIds(
              new Set<string>(),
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
                  recordKey,

                message:
                  complianceScheduledReviewErrorMessage(
                    caught,
                  ),
              })

              setCompletedKey(
                recordKey,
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
      readScope,
      recordKey,
      refreshVersion,
      validReviewId,
    ],
  )

  if (
    scheduledReviewId &&
    !validReviewId
  ) {
    return (
      <Box
        sx={{
          p:
            3,
        }}
      >
        <Alert
          severity="error"
          variant="outlined"
        >
          The Scheduled Review identifier is invalid.
        </Alert>
      </Box>
    )
  }

  const overview =
    detail?.overview ??
    null

  const mutableReview =
    Boolean(
      overview &&
      (
        overview.status ===
          'Pending' ||
        overview.status ===
          'InProgress'
      ),
    )

  const canExecute =
    Boolean(
      organizationTarget &&
      mutableReview &&
      overview?.capabilities
        .canExecute,
    )

  const canBulkApprove =
    Boolean(
      organizationTarget &&
      mutableReview &&
      overview?.capabilities
        .canBulkApprove,
    )

  const canAttest =
    Boolean(
      organizationTarget &&
      mutableReview &&
      overview?.capabilities
        .canAttest &&
      overview.pendingItemCount ===
        0,
    )

  const pendingItems =
    detail?.items.filter(
      item =>
        item.disposition ===
        'Pending',
    ) ??
    []

  const selectedPendingItems =
    pendingItems.filter(
      item =>
        selectedItemIds.has(
          item.id,
        ),
    )

  const snapshotItem =
    detail?.items.find(
      item =>
        item.id ===
        snapshotItemId,
    ) ??
    null

  const openItemAction =
    (
      kind:
        'approve'
        | 'exception',

      item:
        ComplianceOperationsScheduledReviewItem,
    ) => {
      setReason(
        '',
      )

      setSelectedRemediation(
        null,
      )

      setAttestation(
        '',
      )

      setActionMessage(
        null,
      )

      setActionItem(
        item,
      )

      setActionKind(
        kind,
      )
    }

  const openBulkAction =
    () => {
      setReason(
        '',
      )

      setAttestation(
        '',
      )

      setActionMessage(
        null,
      )

      setActionItem(
        null,
      )

      setActionKind(
        'bulk',
      )
    }

  const openAttestation =
    () => {
      setReason(
        '',
      )

      setAttestation(
        '',
      )

      setActionMessage(
        null,
      )

      setActionItem(
        null,
      )

      setActionKind(
        'attest',
      )
    }

  const closeAction =
    () => {
      if (!actionBusy) {
        setActionKind(
          null,
        )

        setActionItem(
          null,
        )

        setSelectedRemediation(
          null,
        )
      }
    }

  const runAction =
    async () => {
      if (
        !detail ||
        !overview ||
        !organizationTarget ||
        !actionKind
      ) {
        return
      }

      setActionBusy(
        true,
      )

      setActionMessage(
        null,
      )

      try {
        if (
          actionKind ===
            'approve' ||
          actionKind ===
            'exception'
        ) {
          if (!actionItem) {
            throw new Error(
              'A Scheduled Review item is required.',
            )
          }

          await dispositionComplianceScheduledReviewItem(
            readScope,
            {
              scheduledReviewId:
                overview.id,

              scheduledReviewItemId:
                actionItem.id,

              scopeKey:
                overview.scopeKey,

              expectedReviewConcurrencyToken:
                overview.concurrencyToken,

              expectedItemConcurrencyToken:
                actionItem.concurrencyToken,

              disposition:
                actionKind ===
                  'approve'
                  ? 'Approved'
                  : 'Exception',

              reason,

              linkedWorkKind:
                actionKind ===
                  'exception'
                  ? (
                      selectedRemediation
                        ?.kind ??
                      null
                    )
                  : null,

              linkedWorkId:
                actionKind ===
                  'exception'
                  ? (
                      selectedRemediation
                        ?.id ??
                      null
                    )
                  : null,
            },
          )
        }
        else if (
          actionKind ===
          'bulk'
        ) {
          if (
            selectedPendingItems.length <
              1 ||
            selectedPendingItems.length >
              100
          ) {
            throw new Error(
              'Select between 1 and 100 pending Scheduled Review items.',
            )
          }

          const result =
            await bulkApproveComplianceScheduledReviewItems(
              readScope,
              {
                scheduledReviewId:
                  overview.id,

                scopeKey:
                  overview.scopeKey,

                expectedReviewConcurrencyToken:
                  overview.concurrencyToken,

                items:
                  selectedPendingItems.map(
                    item => ({
                      scheduledReviewItemId:
                        item.id,

                      expectedItemConcurrencyToken:
                        item.concurrencyToken,

                      reason,
                    }),
                  ),
              },
            )

          if (
            result.failedCount >
            0
          ) {
            setActionMessage(
              `${result.succeededCount} item(s) approved; ${result.failedCount} item(s) require reload or individual review.`,
            )
          }
        }
        else {
          await attestComplianceScheduledReview(
            readScope,
            {
              scheduledReviewId:
                overview.id,

              scopeKey:
                overview.scopeKey,

              expectedReviewConcurrencyToken:
                overview.concurrencyToken,

              statement:
                attestation,
            },
          )
        }

        setActionKind(
          null,
        )

        setActionItem(
          null,
        )

        setSelectedRemediation(
          null,
        )

        setSelectedItemIds(
          new Set<string>(),
        )

        setActionMessage(
          'Scheduled Review updated.',
        )

        setRefreshVersion(
          value =>
            value +
            1,
        )
      }
      catch (caught) {
        setActionMessage(
          complianceScheduledReviewErrorMessage(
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

  const togglePendingItem =
    (
      itemId: string,
    ) => {
      setSelectedItemIds(
        current => {
          const next =
            new Set(
              current,
            )

          if (
            next.has(
              itemId,
            )
          ) {
            next.delete(
              itemId,
            )
          }
          else if (
            next.size <
            100
          ) {
            next.add(
              itemId,
            )
          }

          return next
        },
      )
    }

  const allSelectableSelected =
    pendingItems.length >
      0 &&
    pendingItems.length <=
      100 &&
    pendingItems.every(
      item =>
        selectedItemIds.has(
          item.id,
        ),
    )

  const toggleAllPending =
    () => {
      setSelectedItemIds(
        allSelectableSelected
          ? new Set<string>()
          : new Set(
              pendingItems
                .slice(
                  0,
                  100,
                )
                .map(
                  item =>
                    item.id,
                ),
            ),
      )
    }

  return (
    <Box
      component="main"
      aria-label="Scheduled Review detail"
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
              Scheduled Review
            </Typography>

            <Typography
              variant="h4"
              component="h1"
              sx={{
                fontWeight:
                  800,
              }}
            >
              {
                overview
                  ?.friendlyNumber ??
                'Scheduled Review'
              }
            </Typography>

            {overview && (
              <Typography
                variant="body1"
                color="text.secondary"
              >
                {overview.title}
              </Typography>
            )}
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
                  returnPath,
                )
              }
            >
              Back to Scheduled Reviews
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

        {!activeScopeKey && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Scheduled Review detail is unavailable for the current workspace access path.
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

        {actionMessage && (
          <Alert
            severity="info"
            variant="outlined"
            onClose={() =>
              setActionMessage(
                null,
              )
            }
          >
            {actionMessage}
          </Alert>
        )}

        {loading && (
          <DetailLoading />
        )}

        {detail &&
          overview && (
          <>
            <Paper
              variant="outlined"
              sx={{
                p:
                  2,
              }}
            >
              <Stack spacing={2}>
                <Stack
                  direction="row"
                  spacing={1}
                  useFlexGap
                  sx={{
                    flexWrap:
                      'wrap',
                  }}
                >
                  <Chip
                    label={
                      overview.status ===
                        'InProgress'
                        ? 'In progress'
                        : overview.status
                    }
                    color={
                      overview.status ===
                        'Completed'
                        ? 'success'
                        : (
                            overview.status ===
                              'Cancelled'
                              ? 'default'
                              : 'warning'
                          )
                    }
                    variant="outlined"
                  />

                  <Chip
                    label={
                      overview.scopeKey
                    }
                    variant="outlined"
                    color="primary"
                  />

                  {overview.assignedToCurrentUser && (
                    <Chip
                      label="Assigned to me"
                      variant="outlined"
                      color="primary"
                    />
                  )}
                </Stack>

                <FieldGrid>
                  <Field
                    label="Responsibility Area"
                    value={
                      overview.responsibilityArea
                    }
                  />

                  <Field
                    label="Assigned Reviewer"
                    value={
                      displayUser(
                        overview.assignedReviewer,
                      )
                    }
                  />

                  <Field
                    label="Occurrence"
                    value={
                      detail.occurrenceKey
                    }
                  />

                  <Field
                    label="Scheduled"
                    value={
                      displayDate(
                        overview.scheduledForUtc,
                      )
                    }
                  />

                  <Field
                    label="Due"
                    value={
                      displayDate(
                        overview.dueAtUtc,
                      )
                    }
                  />

                  <Field
                    label="Generated"
                    value={
                      displayDate(
                        overview.generatedAtUtc,
                      )
                    }
                  />

                  <Field
                    label="Started"
                    value={
                      displayDate(
                        detail.startedAtUtc,
                      )
                    }
                  />

                  <Field
                    label="Completed"
                    value={
                      displayDate(
                        detail.completedAtUtc,
                      )
                    }
                  />

                  <Field
                    label="Reminder Plan"
                    value={
                      reminderText(
                        detail.reminderOffsetsDaysJson,
                      )
                    }
                  />

                  <Field
                    label="Escalation"
                    value={
                      detail.escalateDaysPastDue ===
                        null
                        ? 'Not configured'
                        : `${detail.escalateDaysPastDue} day(s) past due`
                    }
                  />

                  <Field
                    label="Attested"
                    value={
                      displayDate(
                        detail.attestedAtUtc,
                      )
                    }
                  />

                  <Field
                    label="Attestation Actor"
                    value={
                      displayUser(
                        detail.attestationActor,
                      )
                    }
                  />
                </FieldGrid>

                {detail.attestationSnapshotFingerprint && (
                  <Alert
                    severity="success"
                    variant="outlined"
                  >
                    <Typography
                      variant="subtitle2"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      Immutable certification snapshot
                    </Typography>

                    <Typography
                      variant="body2"
                      sx={{
                        overflowWrap:
                          'anywhere',
                      }}
                    >
                      Schema v{
                        detail.attestationSnapshotSchemaVersion ??
                        'unknown'
                      } · SHA-256 {
                        detail.attestationSnapshotFingerprint
                      }
                    </Typography>
                  </Alert>
                )}
              </Stack>
            </Paper>

            {organizationTarget &&
              (
                canBulkApprove ||
                canAttest
              ) && (
              <Paper
                variant="outlined"
                sx={{
                  p:
                    2,
                }}
              >
                <Stack
                  direction={{
                    xs:
                      'column',

                    sm:
                      'row',
                  }}
                  spacing={1}
                  useFlexGap
                  sx={{
                    alignItems: {
                      xs:
                        'stretch',

                      sm:
                        'center',
                    },

                    flexWrap:
                      'wrap',
                  }}
                  role="group"
                  aria-label="Scheduled Review completion actions"
                >
                  {canBulkApprove && (
                    <Button
                      variant="contained"
                      disabled={
                        selectedPendingItems.length ===
                          0
                      }
                      onClick={
                        openBulkAction
                      }
                    >
                      Approve selected ({
                        selectedPendingItems.length
                      })
                    </Button>
                  )}

                  {canAttest && (
                    <Button
                      variant="contained"
                      color="success"
                      onClick={
                        openAttestation
                      }
                    >
                      Attest completed review
                    </Button>
                  )}

                  {overview.pendingItemCount >
                    0 && (
                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      {
                        overview.pendingItemCount
                      } item(s) must be dispositioned before attestation.
                    </Typography>
                  )}
                </Stack>
              </Paper>
            )}

            <Card variant="outlined">
              <CardContent>
                <Stack spacing={1.5}>
                  <Stack
                    direction={{
                      xs:
                        'column',

                      sm:
                        'row',
                    }}
                    spacing={1}
                    sx={{
                      justifyContent:
                        'space-between',

                      alignItems: {
                        xs:
                          'stretch',

                        sm:
                          'center',
                      },
                    }}
                  >
                    <Box>
                      <Typography
                        variant="h6"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        Certification Items
                      </Typography>

                      <Typography
                        variant="body2"
                        color="text.secondary"
                      >
                        Decisions apply to the immutable generated record snapshots. Live inventory navigation remains separate.
                      </Typography>
                    </Box>

                    {canBulkApprove &&
                      pendingItems.length >
                        0 && (
                      <Button
                        size="small"
                        onClick={
                          toggleAllPending
                        }
                      >
                        {
                          allSelectableSelected
                            ? 'Clear pending selection'
                            : 'Select pending (max 100)'
                        }
                      </Button>
                    )}
                  </Stack>

                  <TableContainer
                    component={Paper}
                    variant="outlined"
                    role="region"
                    tabIndex={0}
                    aria-label="Scheduled Review certification items table scroll region"
                    sx={{
                      maxWidth:
                        '100%',
                      overflowX:
                        'auto',
                    }}
                  >
                    <Table
                      size="small"
                      aria-label="Scheduled Review certification items"
                      sx={{
                        minWidth:
                          1180,
                      }}
                    >
                      <TableHead>
                        <TableRow>
                          {canBulkApprove && (
                            <TableCell padding="checkbox">
                              <Checkbox
                                checked={
                                  allSelectableSelected
                                }
                                indeterminate={
                                  selectedPendingItems.length >
                                    0 &&
                                  !allSelectableSelected
                                }
                                onChange={
                                  toggleAllPending
                                }
                                slotProps={{
                                  input: {
                                    'aria-label':
                                      'Select pending Scheduled Review items',
                                  },
                                }}
                              />
                            </TableCell>
                          )}

                          <TableCell>
                            Subject
                          </TableCell>

                          <TableCell>
                            Snapshot
                          </TableCell>

                          <TableCell>
                            Disposition
                          </TableCell>

                          <TableCell>
                            Decision
                          </TableCell>

                          <TableCell>
                            Linked work
                          </TableCell>

                          <TableCell>
                            Actions
                          </TableCell>
                        </TableRow>
                      </TableHead>

                      <TableBody>
                        {
                          detail.items.map(
                            item => {
                              const subjectPath =
                                buildComplianceScheduledReviewSubjectPath(
                                  item.subjectKind,
                                  item.subjectObjectId,
                                )

                              return (
                                <TableRow
                                  key={
                                    item.id
                                  }
                                  hover
                                >
                                  {canBulkApprove && (
                                    <TableCell padding="checkbox">
                                      <Checkbox
                                        checked={
                                          selectedItemIds.has(
                                            item.id,
                                          )
                                        }
                                        disabled={
                                          item.disposition !==
                                          'Pending'
                                        }
                                        onChange={() =>
                                          togglePendingItem(
                                            item.id,
                                          )
                                        }
                                        slotProps={{
                                          input: {
                                            'aria-label':
                                              `Select ${item.subjectKind} certification item`,
                                          },
                                        }}
                                      />
                                    </TableCell>
                                  )}

                                  <TableCell>
                                    <Stack spacing={0.5}>
                                      <Typography
                                        variant="body2"
                                        sx={{
                                          fontWeight:
                                            700,
                                        }}
                                      >
                                        {
                                          item.subjectKind
                                        }
                                      </Typography>

                                      {subjectPath && (
                                        <Button
                                          size="small"
                                          variant="text"
                                          sx={{
                                            alignSelf:
                                              'flex-start',

                                            p:
                                              0,

                                            minWidth:
                                              0,
                                          }}
                                          onClick={() =>
                                            navigate(
                                              subjectPath,
                                            )
                                          }
                                        >
                                          Open live inventory record
                                        </Button>
                                      )}
                                    </Stack>
                                  </TableCell>

                                  <TableCell>
                                    <Stack spacing={0.5}>
                                      <Typography
                                        variant="caption"
                                        color="text.secondary"
                                      >
                                        Source v{
                                          item.sourceVersion
                                        } · Schema v{
                                          item.snapshotSchemaVersion
                                        }
                                      </Typography>

                                      <Button
                                        size="small"
                                        onClick={() =>
                                          setSnapshotItemId(
                                            item.id,
                                          )
                                        }
                                      >
                                        View snapshot
                                      </Button>
                                    </Stack>
                                  </TableCell>

                                  <TableCell>
                                    <Chip
                                      size="small"
                                      label={
                                        item.disposition
                                      }
                                      color={
                                        item.disposition ===
                                          'Approved'
                                          ? 'success'
                                          : (
                                              item.disposition ===
                                                'Exception'
                                                ? 'error'
                                                : 'warning'
                                            )
                                      }
                                      variant="outlined"
                                    />
                                  </TableCell>

                                  <TableCell>
                                    <Stack spacing={0.25}>
                                      <Typography variant="body2">
                                        {
                                          item.dispositionActor
                                            .visible
                                            ? displayUser(
                                                item.dispositionActor,
                                              )
                                            : (
                                                item.dispositionAtUtc
                                                  ? 'Restricted actor'
                                                  : 'Not decided'
                                              )
                                        }
                                      </Typography>

                                      {item.dispositionReason && (
                                        <Typography
                                          variant="caption"
                                          color="text.secondary"
                                          sx={{
                                            maxWidth:
                                              280,

                                            overflowWrap:
                                              'anywhere',
                                          }}
                                        >
                                          {
                                            item.dispositionReason
                                          }
                                        </Typography>
                                      )}
                                    </Stack>
                                  </TableCell>

                                  <TableCell>
                                    {
                                      item.linkedWork
                                        ? (
                                            item.linkedWork.kind ===
                                              'Finding'
                                              ? (
                                                  <Button
                                                    size="small"
                                                    variant="outlined"
                                                    onClick={() =>
                                                      navigate(
                                                        `/findings/${encodeURIComponent(
                                                          item.linkedWork!
                                                            .id,
                                                        )}`,
                                                      )
                                                    }
                                                  >
                                                    Open Finding
                                                  </Button>
                                                )
                                              : (
                                                  <Chip
                                                    size="small"
                                                    label={`Linked ${item.linkedWork.kind}`}
                                                    variant="outlined"
                                                  />
                                                )
                                          )
                                        : 'None'
                                    }
                                  </TableCell>

                                  <TableCell>
                                    {canExecute &&
                                      item.disposition ===
                                        'Pending' ? (
                                      <Stack
                                        direction="row"
                                        spacing={0.75}
                                        useFlexGap
                                        role="group"
                                        aria-label="Scheduled Review certification item actions"
                                        sx={{
                                          flexWrap:
                                            'wrap',
                                        }}
                                      >
                                        <Button
                                          size="small"
                                          variant="contained"
                                          onClick={() =>
                                            openItemAction(
                                              'approve',
                                              item,
                                            )
                                          }
                                        >
                                          Approve
                                        </Button>

                                        <Button
                                          size="small"
                                          color="error"
                                          variant="outlined"
                                          onClick={() =>
                                            openItemAction(
                                              'exception',
                                              item,
                                            )
                                          }
                                        >
                                          Exception
                                        </Button>
                                      </Stack>
                                    ) : (
                                      <Typography
                                        variant="caption"
                                        color="text.secondary"
                                      >
                                        No action
                                      </Typography>
                                    )}
                                  </TableCell>
                                </TableRow>
                              )
                            },
                          )
                        }
                      </TableBody>
                    </Table>
                  </TableContainer>
                </Stack>
              </CardContent>
            </Card>

            {snapshotItem && (
              <Card variant="outlined">
                <CardContent>
                  <Stack spacing={1.5}>
                    <Stack
                      direction={{
                        xs:
                          'column',

                        sm:
                          'row',
                      }}
                      spacing={1}
                      sx={{
                        justifyContent:
                          'space-between',
                      }}
                    >
                      <Box>
                        <Typography
                          variant="h6"
                          sx={{
                            fontWeight:
                              800,
                          }}
                        >
                          Immutable Item Snapshot
                        </Typography>

                        <Typography
                          variant="caption"
                          color="text.secondary"
                          sx={{
                            overflowWrap:
                              'anywhere',
                          }}
                        >
                          SHA-256 {
                            snapshotItem.snapshotFingerprint
                          }
                        </Typography>
                      </Box>

                      <Button
                        onClick={() =>
                          setSnapshotItemId(
                            null,
                          )
                        }
                      >
                        Close snapshot
                      </Button>
                    </Stack>

                    <TableContainer
                      component={Paper}
                      variant="outlined"
                      role="region"
                      tabIndex={0}
                      aria-label="Scheduled Review immutable snapshot table scroll region"
                      sx={{
                        maxWidth:
                          '100%',
                        overflowX:
                          'auto',
                      }}
                    >
                      <Table
                        size="small"
                        aria-label="Scheduled Review immutable item snapshot"
                        sx={{
                          minWidth:
                            640,
                        }}
                      >
                        <TableHead>
                          <TableRow>
                            <TableCell>
                              Field
                            </TableCell>

                            <TableCell>
                              Frozen value
                            </TableCell>
                          </TableRow>
                        </TableHead>

                        <TableBody>
                          {
                            snapshotRows(
                              snapshotItem.snapshotJson,
                            ).map(
                              row => (
                                <TableRow
                                  key={
                                    row.key
                                  }
                                >
                                  <TableCell
                                    sx={{
                                      fontWeight:
                                        700,
                                    }}
                                  >
                                    {
                                      row.key
                                    }
                                  </TableCell>

                                  <TableCell
                                    sx={{
                                      overflowWrap:
                                        'anywhere',
                                    }}
                                  >
                                    {
                                      row.value
                                    }
                                  </TableCell>
                                </TableRow>
                              ),
                            )
                          }
                        </TableBody>
                      </Table>
                    </TableContainer>
                  </Stack>
                </CardContent>
              </Card>
            )}

            <Box
              sx={{
                display:
                  'grid',

                gridTemplateColumns: {
                  xs:
                    '1fr',

                  lg:
                    'repeat(2,minmax(0,1fr))',
                },

                gap:
                  2,
              }}
            >
              <Card variant="outlined">
                <CardContent>
                  <Stack spacing={1.5}>
                    <Typography
                      variant="h6"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      Review Recipients
                    </Typography>

                    {
                      detail.recipients.length ===
                        0 ? (
                        <Typography
                          color="text.secondary"
                        >
                          No configured recipient provenance is available.
                        </Typography>
                      ) : (
                        detail.recipients.map(
                          recipient => (
                            <Paper
                              key={
                                recipient.id
                              }
                              variant="outlined"
                              sx={{
                                p:
                                  1.25,
                              }}
                            >
                              <Stack spacing={0.25}>
                                <Typography
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      700,
                                  }}
                                >
                                  {
                                    recipient.principalKind
                                  }
                                </Typography>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {
                                    recipient.resolutionSource
                                  } · added {
                                    displayDate(
                                      recipient.createdAtUtc,
                                    )
                                  }
                                </Typography>
                              </Stack>
                            </Paper>
                          ),
                        )
                      )
                    }
                  </Stack>
                </CardContent>
              </Card>

              <Card variant="outlined">
                <CardContent>
                  <Stack spacing={1.5}>
                    <Typography
                      variant="h6"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      History
                    </Typography>

                    {
                      detail.events.length ===
                        0 ? (
                        <Typography
                          color="text.secondary"
                        >
                          No Scheduled Review events are available.
                        </Typography>
                      ) : (
                        detail.events.map(
                          event => (
                            <Paper
                              key={
                                event.id
                              }
                              variant="outlined"
                              sx={{
                                p:
                                  1.25,
                              }}
                            >
                              <Stack spacing={0.5}>
                                <Stack
                                  direction="row"
                                  spacing={1}
                                  sx={{
                                    justifyContent:
                                      'space-between',
                                  }}
                                >
                                  <Typography
                                    variant="body2"
                                    sx={{
                                      fontWeight:
                                        700,
                                    }}
                                  >
                                    {
                                      event.eventType
                                    }
                                  </Typography>

                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    {
                                      displayDate(
                                        event.occurredAtUtc,
                                      )
                                    }
                                  </Typography>
                                </Stack>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  Actor: {
                                    displayUser(
                                      event.actorUser,
                                    )
                                  }
                                </Typography>

                                {event.reason && (
                                  <Typography variant="body2">
                                    Reason: {
                                      event.reason
                                    }
                                  </Typography>
                                )}
                              </Stack>
                            </Paper>
                          ),
                        )
                      )
                    }
                  </Stack>
                </CardContent>
              </Card>
            </Box>

            <Divider />
          </>
        )}
      </Stack>

      <Dialog
        open={
          actionKind !==
          null
        }
        onClose={
          closeAction
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          {
            actionKind ===
              'approve'
              ? 'Approve Certification Item'
              : (
                  actionKind ===
                    'exception'
                    ? 'Record Certification Exception'
                    : (
                        actionKind ===
                          'bulk'
                          ? 'Approve Selected Items'
                          : 'Attest Scheduled Review'
                      )
                )
          }
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            {actionKind ===
              'exception' && (
              <Alert
                severity="warning"
                variant="outlined"
              >
                An Exception requires a reason. Existing governed remediation may be associated when available; raw Task, Finding, or POA&amp;M identifiers are never accepted from this interface.
              </Alert>
            )}

            {actionKind ===
              'exception' &&
              actionItem &&
              overview && (
              <ComplianceOperationsScheduledReviewRemediationPicker
                readScope={
                  readScope
                }
                scopeKey={
                  overview.scopeKey
                }
                scheduledReviewId={
                  overview.id
                }
                scheduledReviewItemId={
                  actionItem.id
                }
                value={
                  selectedRemediation
                }
                disabled={
                  actionBusy
                }
                onChange={
                  setSelectedRemediation
                }
              />
            )}

            {actionKind ===
              'attest' ? (
              <>
                <Alert
                  severity="warning"
                  variant="outlined"
                >
                  Attestation completes the review and freezes the exact schedule/template versions, item snapshots, final dispositions, routing provenance, and attesting actor context into the immutable certification snapshot.
                </Alert>

                <TextField
                  label="Attestation Statement"
                  required
                  value={
                    attestation
                  }
                  multiline
                  minRows={4}
                  onChange={
                    event =>
                      setAttestation(
                        event.target
                          .value,
                      )
                  }
                  slotProps={{
                    htmlInput: {
                      maxLength:
                        4000,
                    },
                  }}
                  helperText="Required. Maximum 4000 characters."
                />
              </>
            ) : (
              <TextField
                label={
                  actionKind ===
                    'exception'
                    ? 'Reason'
                    : 'Reason (optional)'
                }
                required={
                  actionKind ===
                  'exception'
                }
                value={
                  reason
                }
                multiline
                minRows={3}
                onChange={
                  event =>
                    setReason(
                      event.target
                        .value,
                    )
                }
                slotProps={{
                  htmlInput: {
                    maxLength:
                      4000,
                  },
                }}
                helperText={
                  actionKind ===
                    'bulk'
                    ? `${selectedPendingItems.length} pending item(s) selected; this optional reason is applied to each approved item.`
                    : 'Maximum 4000 characters.'
                }
              />
            )}

            {actionMessage && (
              <Alert
                severity="error"
                variant="outlined"
              >
                {actionMessage}
              </Alert>
            )}
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            onClick={
              closeAction
            }
            disabled={
              actionBusy
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            color={
              actionKind ===
                'exception'
                ? 'error'
                : (
                    actionKind ===
                      'attest'
                      ? 'success'
                      : 'primary'
                  )
            }
            onClick={() =>
              void runAction()
            }
            disabled={
              actionBusy ||
              (
                actionKind ===
                  'exception' &&
                !reason.trim()
              ) ||
              (
                actionKind ===
                  'bulk' &&
                selectedPendingItems.length ===
                  0
              ) ||
              (
                actionKind ===
                  'attest' &&
                !attestation.trim()
              )
            }
          >
            {
              actionKind ===
                'exception'
                ? 'Record Exception'
                : (
                    actionKind ===
                      'bulk'
                      ? 'Approve Selected'
                      : (
                          actionKind ===
                            'attest'
                            ? 'Attest and Complete'
                            : 'Approve'
                        )
                  )
            }
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}