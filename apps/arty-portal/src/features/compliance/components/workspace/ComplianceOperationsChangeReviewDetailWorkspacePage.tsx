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

import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'

import {
  complianceScopeKey,
} from '../../security/complianceOperationsAccess'

import {
  complianceOperationsRequestScope,
} from '../../security/complianceOperationsSessionScope'

import {
  buildComplianceChangeReviewSubjectPath,
  complianceChangeReviewReturnPath,
} from '../../models/complianceOperationsChangeReviewWorkspaceModel'

import {
  complianceChangeReviewAccessContextLabel,
  complianceChangeReviewCategoryLabel,
  complianceChangeReviewChangeTypeLabel,
  complianceChangeReviewEventLabel,
  complianceChangeReviewFieldLabel,
  complianceChangeReviewRecipientKindLabel,
  complianceChangeReviewRecipientResolutionLabel,
  complianceChangeReviewSourceAuthorityLabel,
  complianceChangeReviewSourceLabel,
  complianceChangeReviewSubjectLabel,
} from '../../models/complianceOperationsChangeReviewPresentationModel'

import {
  complianceChangeReviewActorOrganizationLabel,
  complianceChangeReviewDecisionEvent,
  complianceChangeReviewDecisionLabel,
  complianceChangeReviewEventSummary,
  complianceChangeReviewEventTransitionLabel,
} from '../../models/complianceOperationsChangeReviewHistoryPresentationModel'

import ComplianceOperationsChangeReviewRemediationPicker
  from './ComplianceOperationsChangeReviewRemediationPicker'

import {
  isComplianceOperationsRemediationSelectionComplete,
  type ComplianceOperationsRemediationSelection,
} from './ComplianceOperationsChangeReviewRemediationSelection'

import {
  approveComplianceChangeReview,
  complianceChangeReviewErrorMessage,
  createComplianceChangeReviewRemediationAndDecline,
  declineComplianceChangeReview,
  getComplianceOperationsChangeReviewDetail,
  manageComplianceChangeReviewSupportCase,
  recordComplianceChangeReviewViewed,
  resolveComplianceChangeReview,
  type ComplianceOperationsChangeReviewDetailResponse,
  type ComplianceOperationsChangeReviewEventDetail,
  type ComplianceOperationsChangeReviewSourceEvidence,
  type ComplianceOperationsReviewUserReference,
} from '../../../../services/api/complianceOperationsChangeReviews'

type ActionKind =
  | 'approve'
  | 'decline'
  | 'resolve'
  | 'support'
  | null

type SnapshotRow =
  Readonly<{
    key: string
    value: string
  }>

const guid =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const emptyGuid =
  '00000000-0000-0000-0000-000000000000'

function validId(
  value: string | undefined,
) {
  return Boolean(
    value &&
    guid.test(
      value,
    ) &&
    value.toLowerCase() !==
      emptyGuid,
  )
}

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

function displayUser(
  value:
    ComplianceOperationsReviewUserReference,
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

function safeSupportUrl(
  value: string | null,
) {
  if (!value) {
    return null
  }

  try {
    const parsed =
      new URL(
        value,
      )

    return (
      parsed.protocol ===
        'https:' ||
      parsed.protocol ===
        'http:'
    )
      ? value
      : null
  }
  catch {
    return null
  }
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
      600
      ? `${serialized.slice(
          0,
          597,
        )}...`
      : serialized
  }
  catch {
    return 'Unrenderable value'
  }
}

function snapshotRows(
  value: string | null,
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
      parsed !== null &&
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

function SnapshotEvidence(
  props: {
    evidence:
      ComplianceOperationsChangeReviewSourceEvidence
  },
) {
  const before =
    snapshotRows(
      props.evidence
        .beforeSnapshotJson,
    )

  const after =
    snapshotRows(
      props.evidence
        .afterSnapshotJson,
    )

  const beforeMap =
    new Map(
      before.map(
        row => [
          row.key,
          row.value,
        ],
      ),
    )

  const afterMap =
    new Map(
      after.map(
        row => [
          row.key,
          row.value,
        ],
      ),
    )

  const keys =
    Array.from(
      new Set([
        ...beforeMap.keys(),
        ...afterMap.keys(),
      ]),
    ).sort()

  return (
    <Stack
      spacing={2}
    >
      <FieldGrid>
        <Field
          label="Source"
          value={
            complianceChangeReviewSourceLabel(
              props.evidence
                .sourceKey,
            )
          }
        />
        <Field
          label="Source Authority"
          value={
            complianceChangeReviewSourceAuthorityLabel(
              props.evidence
                .sourceKey,
              props.evidence
                .sourceAuthorityKey,
            )
          }
        />
        <Field
          label="Lineage"
          value={
            props.evidence
              .sourceBindingId
              ? 'Source observation'
              : (
                  props.evidence
                    .automationConditionId
                    ? 'Automation'
                    : (
                        props.evidence
                          .softwareGovernanceHistoryId
                          ? 'Software governance'
                          : (
                              props.evidence
                                .serviceAccountGovernanceHistoryId
                                ? 'Service Account governance'
                                : 'Governed lineage'
                            )
                      )
                )
          }
        />
      </FieldGrid>

      {keys.length ===
        0 ? (
        <Alert
          severity="info"
          variant="outlined"
        >
          This Change Review has authorized source lineage but no before/after snapshot fields to display.
        </Alert>
        ) : (
        <TableContainer
          component={Paper}
          variant="outlined"
          role="region"
          tabIndex={0}
          aria-label="Change Review source evidence table scroll region"
          sx={{
            maxWidth:
              '100%',
            overflowX:
              'auto',
          }}
        >
          <Table
            size="small"
            aria-label="Change Review before and after evidence"
            sx={{
              minWidth:
                780,
            }}
          >
            <TableHead>
              <TableRow>
                <TableCell>
                  Field
                </TableCell>
                <TableCell>
                  Before
                </TableCell>
                <TableCell>
                  After
                </TableCell>
              </TableRow>
            </TableHead>

            <TableBody>
              {keys.map(
                key => {
                  const beforeValue =
                    beforeMap.get(
                      key,
                    ) ??
                    'Not present'
                  const afterValue =
                    afterMap.get(
                      key,
                    ) ??
                    'Not present'
                  const changed =
                    beforeValue !==
                    afterValue

                  return (
                    <TableRow
                      key={
                        key
                      }
                    >
                      <TableCell
                        sx={{
                          fontWeight:
                            700,
                        }}
                      >
                        {
                          complianceChangeReviewFieldLabel(
                            key,
                          )
                        }
                      </TableCell>
                      <TableCell>
                        {
                          beforeValue
                        }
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
                          <Box>
                            {
                              afterValue
                            }
                          </Box>
                          {changed && (
                            <Chip
                              size="small"
                              label="Changed"
                              variant="outlined"
                              color="warning"
                            />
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
      )}
    </Stack>
  )
}

function EventDetails(
  props: {
    event:
      ComplianceOperationsChangeReviewEventDetail
  },
) {
  const rows =
    snapshotRows(
      props.event
        .detailsJson,
    )

  if (
    rows.length ===
    0
  ) {
    return null
  }

  return (
    <Stack
      spacing={0.5}
      sx={{
        mt:
          1,
      }}
    >
      {rows.map(
        row => (
          <Typography
            key={
              row.key
            }
            variant="caption"
            color="text.secondary"
            sx={{
              overflowWrap:
                'anywhere',
            }}
          >
            {
              complianceChangeReviewFieldLabel(
                row.key,
              )
            }: {row.value}
          </Typography>
        ),
      )}
    </Stack>
  )
}

function DetailLoading() {
  return (
    <Stack
      spacing={1.5}
      aria-label="Loading Change Review detail"
    >
      <Skeleton
        variant="rounded"
        height={130}
      />
      <Skeleton
        variant="rounded"
        height={360}
      />
    </Stack>
  )
}

export default function
  ComplianceOperationsChangeReviewDetailWorkspacePage() {
  const { refreshVersion: workspaceRefreshVersion } = useComplianceWorkspace()
  const navigate =
    useNavigate()

  const {
    changeReviewId,
  } =
    useParams<{
      changeReviewId:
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
      changeReviewId,
    )
      ? changeReviewId!
      : null

  const recordKey =
    (
      activeScopeKey &&
      validReviewId
    )
      ? `${activeScopeKey}:${validReviewId}`
      : null

  const [
    detailState,
    setDetailState,
  ] =
    useState<{
      key: string
      value: ComplianceOperationsChangeReviewDetailResponse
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
    viewedWarning,
    setViewedWarning,
  ] =
    useState<string | null>(
      null,
    )

  const viewedKeys =
    useRef(
      new Set<string>(),
    )

  const [
    actionKind,
    setActionKind,
  ] =
    useState<ActionKind>(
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
    supportReference,
    setSupportReference,
  ] =
    useState(
      '',
    )

  const [
    supportUrl,
    setSupportUrl,
  ] =
    useState(
      '',
    )

  const [
    selectedRemediation,
    setSelectedRemediation,
  ] =
    useState<
      ComplianceOperationsRemediationSelection
      | null
    >(
      null,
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
    useState<string | null>(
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
    complianceChangeReviewReturnPath(
      searchParams.get(
        'from',
      ),
    )

  useEffect(
    () => {
      if (!recordKey) {
        return
      }

      const controller =
        new AbortController()

      let active =
        true

      void getComplianceOperationsChangeReviewDetail(
        readScope,
        validReviewId!,
        controller.signal,
      )
        .then(
          async value => {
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
            setViewedWarning(
              null,
            )

            if (
              activeScope
                ?.target
                .kind ===
                'Organization' &&
              !viewedKeys
                .current
                .has(
                  recordKey,
                )
            ) {
              viewedKeys
                .current
                .add(
                  recordKey,
                )

              try {
                await recordComplianceChangeReviewViewed(
                  readScope,
                  value.overview.id,
                  value.overview.categoryKey,
                  controller.signal,
                )
              }
              catch (caught) {
                if (
                  active &&
                  !controller
                    .signal
                    .aborted
                ) {
                  setViewedWarning(
                    `The review loaded, but its viewed event could not be recorded: ${complianceChangeReviewErrorMessage(
                      caught,
                    )}`,
                  )
                }
              }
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
                  recordKey,
                message:
                  complianceChangeReviewErrorMessage(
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
      activeScope?.target.kind,
      readScope,
      recordKey,
      refreshVersion,
      workspaceRefreshVersion,
      validReviewId,
    ],
  )

  const openAction =
    (
      kind:
        Exclude<
          ActionKind,
          null
        >,
    ) => {
      if (!detail) {
        return
      }

      setReason(
        '',
      )
      setSupportReference(
        detail.overview
          .supportCaseReference ??
        '',
      )
      setSupportUrl(
        detail.overview
          .supportCaseUrl ??
        '',
      )
      setActionMessage(
        null,
      )
      setSelectedRemediation(
        null,
      )
      setActionKind(
        kind,
      )
    }

  const closeAction =
    () => {
      if (!actionBusy) {
        setActionKind(
          null,
        )
      }
    }

  const runAction =
    async () => {
      if (
        !detail ||
        !organizationTarget ||
        !actionKind
      ) {
        return
      }

      const overview =
        detail.overview

      setActionBusy(
        true,
      )
      setActionMessage(
        null,
      )

      try {
        switch (actionKind) {
          case 'approve':
            await approveComplianceChangeReview(
              readScope,
              {
                changeReviewId:
                  overview.id,
                categoryKey:
                  overview.categoryKey,
                expectedConcurrencyToken:
                  overview.concurrencyToken,
                reason,
              },
            )
            break

          case 'decline': {
            if (
              selectedRemediation
                ?.mode ===
                'create'
            ) {
              if (
                !isComplianceOperationsRemediationSelectionComplete(
                  selectedRemediation,
                )
              ) {
                throw new Error(
                  'Complete the required remediation creation fields before declining.',
                )
              }

              await createComplianceChangeReviewRemediationAndDecline(
                readScope,
                {
                  changeReviewId:
                    overview.id,
                  categoryKey:
                    overview.categoryKey,
                  expectedConcurrencyToken:
                    overview.concurrencyToken,
                  reason,
                  remediationKind:
                    selectedRemediation
                      .kind,
                  task:
                    selectedRemediation
                      .kind ===
                      'Task'
                      ? selectedRemediation
                          .task
                      : null,
                  finding:
                    selectedRemediation
                      .kind ===
                      'Finding'
                      ? selectedRemediation
                          .finding
                      : null,
                  poam:
                    selectedRemediation
                      .kind ===
                      'POAM'
                      ? selectedRemediation
                          .poam
                      : null,
                },
              )

              break
            }

            const remediation =
              selectedRemediation
                ?.mode ===
                'existing'
                ? selectedRemediation
                : overview.linkedWork

            if (!remediation) {
              throw new Error(
                'Select an existing remediation or create a new remediation before declining.',
              )
            }

            await declineComplianceChangeReview(
              readScope,
              {
                changeReviewId:
                  overview.id,
                categoryKey:
                  overview.categoryKey,
                expectedConcurrencyToken:
                  overview.concurrencyToken,
                reason,
                linkedWorkKind:
                  remediation.kind,
                linkedWorkId:
                  remediation.id,
              },
            )

            break
          }

          case 'resolve':
            await resolveComplianceChangeReview(
              readScope,
              {
                changeReviewId:
                  overview.id,
                categoryKey:
                  overview.categoryKey,
                expectedConcurrencyToken:
                  overview.concurrencyToken,
                reason,
              },
            )
            break

          case 'support':
            await manageComplianceChangeReviewSupportCase(
              readScope,
              {
                changeReviewId:
                  overview.id,
                categoryKey:
                  overview.categoryKey,
                expectedConcurrencyToken:
                  overview.concurrencyToken,
                supportCaseReference:
                  supportReference,
                supportCaseUrl:
                  supportUrl,
              },
            )
            break
        }

        setActionKind(
          null,
        )
        setActionMessage(
          'Change Review updated.',
        )
        setRefreshVersion(
          value =>
            value +
            1,
        )
      }
      catch (caught) {
        setActionMessage(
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

  if (
    changeReviewId &&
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
          The Change Review identifier is invalid.
        </Alert>
      </Box>
    )
  }

  const overview =
    detail?.overview ??
    null

  /*
   * STEP240OBR34C_CANONICAL_DECISION_EVENT
   *
   * Decision attribution remains anchored to the persisted approval
   * or decline event. Do not infer actor context from current session
   * state or from the current review status.
   */
  const decisionEvent =
    detail
      ? complianceChangeReviewDecisionEvent(
          detail.events,
        )
      : null
  const subjectPath =
    overview
      ? buildComplianceChangeReviewSubjectPath(
          overview.subjectObjectKind,
          overview.subjectObjectId,
        )
      : null

  const supportUrlValue =
    overview
      ? safeSupportUrl(
          overview.supportCaseUrl,
        )
      : null

  const canApprove =
    Boolean(
      organizationTarget &&
      overview?.status ===
        'Pending' &&
      overview
        .capabilities
        .canApprove,
    )

  const canDecline =
    Boolean(
      organizationTarget &&
      overview?.status ===
        'Pending' &&
      overview
        .capabilities
        .canDecline,
    )

  const canResolve =
    Boolean(
      organizationTarget &&
      overview?.status ===
        'Declined' &&
      !detail
        ?.resolvedAtUtc &&
      overview
        ?.linkedWork &&
      overview
        .capabilities
        .canDecline,
    )

  const canManageSupportCase =
    Boolean(
      organizationTarget &&
      overview
        ?.capabilities
        .canManageSupportCase,
    )

  return (
    <Box
      component="main"
      aria-label="Change Review detail"
      aria-busy={
        loading
      }
      sx={{
        width:
          '100%',
        maxWidth:
          1700,
        mx:
          'auto',
        px: {
          xs:
            1.5,
          sm:
            2,
          lg:
            3,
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
              Change Review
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
                'Change Review'
              }
            </Typography>

            {overview && (
              <Typography
                variant="body1"
                color="text.secondary"
              >
                {
                  overview.title
                }
              </Typography>
            )}
          </Stack>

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
              onClick={() =>
                navigate(
                  returnPath,
                )
              }
            >
              Back to Change Reviews
            </Button>

          </Stack>
        </Stack>

        {!activeScopeKey && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Change Review detail is unavailable for the current workspace access path.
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

        {viewedWarning && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            {viewedWarning}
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
              <Stack
                spacing={2}
              >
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
                      overview.status
                    }
                    color={
                      overview.status ===
                        'Approved'
                        ? 'success'
                        : (
                            overview.status ===
                              'Declined'
                              ? 'error'
                              : (
                                  overview.status ===
                                    'Resolved'
                                    ? 'info'
                                    : 'warning'
                                )
                          )
                    }
                    variant="outlined"
                  />

                  <Chip
                    label={
                      complianceChangeReviewCategoryLabel(
                        overview.categoryKey,
                      )
                    }
                    variant="outlined"
                  />

                  {overview.assignedToCurrentUser && (
                    <Chip
                      label="Assigned to me"
                      color="primary"
                      variant="outlined"
                    />
                  )}
                </Stack>

                <FieldGrid>
                  <Field
                    label="Change Type"
                    value={
                      complianceChangeReviewChangeTypeLabel(
                          overview.changeType,
                        )
                    }
                  />
                  <Field
                    label="Subject Type"
                    value={
                      complianceChangeReviewSubjectLabel(
                          overview.subjectObjectKind,
                        )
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
                    label="Detected"
                    value={
                      displayDate(
                        overview.detectedAtUtc,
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
                    label="Updated"
                    value={
                      displayDate(
                        overview.updatedAtUtc,
                      )
                    }
                  />
                </FieldGrid>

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
                    flexWrap:
                      'wrap',
                  }}
                >
                  {subjectPath && (
                    <Button
                      variant="outlined"
                      onClick={() =>
                        navigate(
                          subjectPath,
                        )
                      }
                    >
                      Open subject in Asset Inventory
                    </Button>
                  )}

                  {overview.linkedWork
                    ?.kind ===
                    'Finding' && (
                    <Button
                      variant="outlined"
                      onClick={() =>
                        navigate(
                          `/findings/${encodeURIComponent(
                            overview
                              .linkedWork!
                              .id,
                          )}`,
                        )
                      }
                    >
                      Open linked Finding
                    </Button>
                  )}

                  {overview.linkedWork &&
                    overview
                      .linkedWork
                      .kind !==
                      'Finding' && (
                    <Chip
                      label={`Linked ${overview.linkedWork.kind} remediation`}
                      variant="outlined"
                    />
                  )}

                  {supportUrlValue && (
                    <Button
                      component="a"
                      href={
                        supportUrlValue
                      }
                      target="_blank"
                      rel="noreferrer"
                      variant="outlined"
                    >
                      Open support case
                    </Button>
                  )}
                </Stack>
              </Stack>
            </Paper>

            {organizationTarget && (
              <Paper
                variant="outlined"
                sx={{
                  p:
                    2,
                }}
              >
                <Stack
                  spacing={1.5}
                >
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    Governed Actions
                  </Typography>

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
                      flexWrap:
                        'wrap',
                    }}
                    role="group"
                    aria-label="Change Review governed actions"
                  >
                    {canApprove && (
                      <Button
                        variant="contained"
                        onClick={() =>
                          openAction(
                            'approve',
                          )
                        }
                      >
                        Approve
                      </Button>
                    )}

                    {canDecline && (
                      <Button
                        color="error"
                        variant="outlined"
                        onClick={() =>
                          openAction(
                            'decline',
                          )
                        }
                      >
                        Decline
                      </Button>
                    )}

                    {canResolve && (
                      <Button
                        variant="contained"
                        onClick={() =>
                          openAction(
                            'resolve',
                          )
                        }
                      >
                        Resolve
                      </Button>
                    )}

                    {canManageSupportCase && (
                      <Button
                        variant="outlined"
                        onClick={() =>
                          openAction(
                            'support',
                          )
                        }
                      >
                        Manage Support Case
                      </Button>
                    )}
                  </Stack>

                  {canDecline &&
                    !overview
                      .linkedWork && (
                    <Alert
                      severity="info"
                      variant="outlined"
                    >
                      Decline requires a canonical remediation. Link an authorized open Task, Finding, or POA&amp;M item or create a new one in the governed decline dialog; raw identifier entry is not permitted.
                    </Alert>
                  )}
                </Stack>
              </Paper>
            )}

            <Card
              variant="outlined"
            >
              <CardContent>
                <Stack
                  spacing={2}
                >
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    Source Evidence
                  </Typography>

                  {!overview
                    .capabilities
                    .canViewSourceEvidence ? (
                    <Alert
                      severity="info"
                      variant="outlined"
                    >
                      Restricted. Source evidence requires the Change Review source-evidence permission and source-detail authority for this subject area.
                    </Alert>
                    ) : detail
                      .sourceEvidence ? (
                      <SnapshotEvidence
                        evidence={
                          detail.sourceEvidence
                        }
                      />
                      ) : (
                      <Alert
                        severity="info"
                        variant="outlined"
                      >
                        Source evidence is authorized but unavailable for this Change Review.
                      </Alert>
                      )}
                </Stack>
              </CardContent>
            </Card>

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
              <Card
                variant="outlined"
              >
                <CardContent>
                  <Stack
                    spacing={1.5}
                  >
                    <Typography
                      variant="h6"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      Decision
                    </Typography>

                    <Field
                      label="Decision"
                      value={
                        complianceChangeReviewDecisionLabel(
                          decisionEvent?.eventType ??
                            null,
                        )
                      }
                    />
                    <Field
                      label="Decision Actor"
                      value={
                        displayUser(
                          detail.decisionActor,
                        )
                      }
                    />
                    <Field
                      label="Actor Organization"
                      value={
                        decisionEvent
                          ? complianceChangeReviewActorOrganizationLabel(
                              decisionEvent.accessPath,
                            )
                          : 'Not recorded'
                      }
                    />
                    <Field
                      label="Access Context"
                      value={
                        decisionEvent
                          ? complianceChangeReviewAccessContextLabel(
                              decisionEvent.accessPath,
                              decisionEvent.designation,
                            )
                          : 'Not recorded'
                      }
                    />
                    <Field
                      label="Decision Time"
                      value={
                        displayDate(
                          detail.decidedAtUtc,
                        )
                      }
                    />
                    <Field
                      label="Resolved Time"
                      value={
                        displayDate(
                          detail.resolvedAtUtc,
                        )
                      }
                    />
                    <Field
                      label="Decision Reason"
                      value={
                        detail.decisionReason ??
                        'Not provided'
                      }
                    />
                    <Field
                      label="Support Case"
                      value={
                        overview.supportCaseReference ??
                        'Not associated'
                      }
                    />
                    <Field
                      label="Remediation"
                      value={
                        overview.linkedWork
                          ? `${overview.linkedWork.kind} record associated`
                          : 'Not associated'
                      }
                    />
                  </Stack>
                </CardContent>
              </Card>

              <Card
                variant="outlined"
              >
                <CardContent>
                  <Stack
                    spacing={1.5}
                  >
                    <Typography
                      variant="h6"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      Review Recipients
                    </Typography>

                    {detail
                      .recipients
                      .length ===
                      0 ? (
                      <Typography
                        color="text.secondary"
                      >
                        No configured recipient provenance is available.
                      </Typography>
                      ) : (
                      <TableContainer
                        role="region"
                        tabIndex={0}
                        aria-label="Change Review recipients table scroll region"
                        sx={{
                          maxWidth:
                            '100%',
                          overflowX:
                            'auto',
                        }}
                      >
                        <Table
                          size="small"
                          aria-label="Change Review recipients"
                          sx={{
                            minWidth:
                              640,
                          }}
                        >
                          <TableHead>
                            <TableRow>
                              <TableCell>
                                Principal
                              </TableCell>
                              <TableCell>
                                Resolution
                              </TableCell>
                              <TableCell>
                                Added
                              </TableCell>
                            </TableRow>
                          </TableHead>
                          <TableBody>
                            {detail.recipients.map(
                              recipient => (
                                <TableRow
                                  key={
                                    recipient.id
                                  }
                                >
                                  <TableCell>
                                    {
                                      complianceChangeReviewRecipientKindLabel(
                                        recipient.principalKind,
                                      )
                                    }
                                  </TableCell>
                                  <TableCell>
                                    {
                                      complianceChangeReviewRecipientResolutionLabel(
                                        recipient.resolutionSource,
                                      )
                                    }
                                  </TableCell>
                                  <TableCell>
                                    {
                                      displayDate(
                                        recipient.createdAtUtc,
                                      )
                                    }
                                  </TableCell>
                                </TableRow>
                              ),
                            )}
                          </TableBody>
                        </Table>
                      </TableContainer>
                      )}
                  </Stack>
                </CardContent>
              </Card>
            </Box>

            <Card
              variant="outlined"
            >
              <CardContent>
                <Stack
                  spacing={1.5}
                >
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    History
                  </Typography>

                  <Alert
                    severity="info"
                    variant="outlined"
                    aria-label="Canonical Change Review history"
                  >
                    Decision and lifecycle history is rendered from the persisted Change Review event stream. Actor identity remains permission-aware, while direct-member, provider-delegated, and system execution contexts remain distinct.
                  </Alert>

                  {detail
                    .events
                    .length ===
                    0 ? (
                    <Typography
                      color="text.secondary"
                    >
                      No Change Review events are available.
                    </Typography>
                    ) : detail.events.map(
                      event => (
                        <Paper
                          key={
                            event.id
                          }
                          variant="outlined"
                          sx={{
                            p:
                              1.5,
                          }}
                        >
                          <Stack
                            spacing={0.75}
                          >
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
                              <Typography
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                {
                                  complianceChangeReviewEventLabel(
                                    event.eventType,
                                  )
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
                              variant="body2"
                              color="text.secondary"
                            >
                              {
                                complianceChangeReviewEventSummary(
                                  event.eventType,
                                  event.detailsJson,
                                )
                              }
                            </Typography>

                            {
                              complianceChangeReviewEventTransitionLabel(
                                event.detailsJson,
                              ) && (
                                <Chip
                                  size="small"
                                  variant="outlined"
                                  label={
                                    complianceChangeReviewEventTransitionLabel(
                                      event.detailsJson,
                                    )!
                                  }
                                  sx={{
                                    alignSelf:
                                      'flex-start',
                                  }}
                                />
                              )
                            }

                            <Typography
                              variant="body2"
                            >
                              Actor: {
                                displayUser(
                                  event.actorUser,
                                )
                              }
                            </Typography>

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              Context: {
                                complianceChangeReviewAccessContextLabel(
                                  event.accessPath,
                                  event.designation,
                                )
                              }
                            </Typography>

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              Actor Organization: {
                                complianceChangeReviewActorOrganizationLabel(
                                  event.accessPath,
                                )
                              }
                            </Typography>

                            {event.reason && (
                              <Typography
                                variant="body2"
                              >
                                Reason: {
                                  event.reason
                                }
                              </Typography>
                            )}

                            <EventDetails
                              event={
                                event
                              }
                            />
                          </Stack>
                        </Paper>
                      ),
                    )}
                </Stack>
              </CardContent>
            </Card>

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
        maxWidth={
          actionKind ===
            'decline'
            ? 'md'
            : 'sm'
        }
      >
        <DialogTitle>
          {
            actionKind ===
              'approve'
              ? 'Approve Change Review'
              : (
                  actionKind ===
                    'decline'
                    ? 'Decline Change Review'
                    : (
                        actionKind ===
                          'resolve'
                          ? 'Resolve Change Review'
                          : 'Manage Support Case'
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
              'decline' &&
              overview &&
              recordKey && (
              <>
                <Alert
                  severity="warning"
                  variant="outlined"
                >
                  Decline requires a reason plus a canonical remediation. Link an authorized open record or create a new Task, Finding, or POA&M. The backend revalidates subject authority, creation or link authority, lifecycle state, archive state, assignment authority, and concurrency before committing.
                </Alert>

                {overview
                  .linkedWork && (
                  <Alert
                    severity="info"
                    variant="outlined"
                  >
                    This Change Review already has a linked {overview.linkedWork.kind} remediation. In Link Existing mode, leave the picker empty to retain it; otherwise select a replacement or create a new remediation.
                  </Alert>
                )}

                <ComplianceOperationsChangeReviewRemediationPicker
                  key={
                    `change-review-remediation:${recordKey}`
                  }
                  readScope={
                    readScope
                  }
                  scopeKey={
                    recordKey
                  }
                  changeReviewId={
                    overview.id
                  }
                  categoryKey={
                    overview.categoryKey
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
              </>
            )}

            {actionKind ===
              'resolve' && (
              <Alert
                severity="info"
                variant="outlined"
              >
                Resolve succeeds only after the linked Task is complete, Finding is closed, or POA&amp;M item is closed.
              </Alert>
            )}

            {actionKind ===
              'support' ? (
              <>
                <TextField
                  label="Support Case Reference"
                  value={
                    supportReference
                  }
                  slotProps={{
                    htmlInput: {
                      maxLength:
                        500,
                    },
                  }}
                  onChange={
                    event =>
                      setSupportReference(
                        event
                          .target
                          .value,
                      )
                  }
                />

                <TextField
                  label="Support Case URL"
                  value={
                    supportUrl
                  }
                  slotProps={{
                    htmlInput: {
                      maxLength:
                        2000,
                    },
                  }}
                  helperText="Absolute HTTP or HTTPS URL only."
                  onChange={
                    event =>
                      setSupportUrl(
                        event
                          .target
                          .value,
                      )
                  }
                />
              </>
              ) : (
              <TextField
                label={
                  actionKind ===
                    'decline'
                    ? 'Reason'
                    : 'Reason (optional)'
                }
                value={
                  reason
                }
                multiline
                minRows={3}
                required={
                  actionKind ===
                  'decline'
                }
                slotProps={{
                  htmlInput: {
                    maxLength:
                      4000,
                  },
                }}
                onChange={
                  event =>
                    setReason(
                      event
                        .target
                        .value,
                    )
                }
              />
              )}

            {actionMessage && (
              <Alert
                severity="error"
                variant="outlined"
              >
                {
                  actionMessage
                }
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
                'decline'
                ? 'error'
                : 'primary'
            }
            onClick={() =>
              void runAction()
            }
            disabled={
              actionBusy ||
              (
                actionKind ===
                  'decline' &&
                (
                  !reason.trim() ||
                  !(
                    selectedRemediation
                      ? isComplianceOperationsRemediationSelectionComplete(
                          selectedRemediation,
                        )
                      : Boolean(
                          overview
                            ?.linkedWork,
                        )
                  )
                )
              )
            }
          >
            {
              actionKind ===
                'support'
                ? 'Save Support Case'
                : (
                    actionKind ===
                      'resolve'
                      ? 'Resolve'
                      : (
                          actionKind ===
                            'decline'
                            ? 'Decline'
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