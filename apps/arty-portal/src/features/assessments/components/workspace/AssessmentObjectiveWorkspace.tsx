import {
  Alert,
  Autocomplete,
  Box,
  Button,
  Checkbox,
  Chip,
  CircularProgress,
  FormControlLabel,
  MenuItem,
  Paper,
  Stack,
  Tab,
  Tabs,
  TextField,
  Typography,
} from '@mui/material'

import {
  isAxiosError,
} from 'axios'

import {
  useCallback,
  useEffect,
  useLayoutEffect,
  useMemo,
  useRef,
  useState,
} from 'react'

import type {
  AssessmentExecutionNode,
  AssessmentObjectiveProviderInternalNotes,
} from '../../../../services/api/assessmentExecution'

import {
  getAssessmentObjectiveProviderInternalNotes,
  updateAssessmentObjectiveProviderInternalNotes,
} from '../../../../services/api/assessmentExecution'

import type {
  AssessmentObjectiveFinalDetermination,
  AssessmentObjectiveOperationalWorkspace,
  AssessmentObjectiveRichTextDocument,
  AssessmentObjectiveStatus,
  AssessmentObjectiveTrendingDetermination,
} from '../../../../services/api/assessmentObjective'

import {
  getAssessmentObjectiveOperationalWorkspace,
  updateAssessmentObjectiveC3PaoAssessmentNotes,
  updateAssessmentObjectiveC3PaoEvidenceStatuses,
  updateAssessmentObjectiveFinalDetermination,
  updateAssessmentObjectiveImplementationStatement,
  updateAssessmentObjectivePreparationStatuses,
  updateAssessmentObjectiveSummaryNotes,
  updateAssessmentObjectiveTrending,
} from '../../../../services/api/assessmentObjective'

import {
  assessmentObjectiveWorkspaceTabs,
  normalizeObjectiveStatusSelection,
  objectiveFinalLabel,
  objectiveFinalOptions,
  objectiveStatusOptions,
  objectiveStatusSummary,
  objectiveTrendingLabel,
  objectiveTrendingOptions,
  toggleObjectiveStatus,
} from '../../requirements/models/assessmentObjectiveWorkspaceModel'

import type {
  AssessmentObjectiveWorkspaceTab,
} from '../../requirements/models/assessmentObjectiveWorkspaceModel'

import AssessmentObjectiveConnectedPanels, {
  type AssessmentObjectiveConnectedDisplayCounts,
} from './AssessmentObjectiveConnectedPanels'

import AssessmentObjectiveRichTextEditor
  from './AssessmentObjectiveRichTextEditor'

import useGovernedRichTextEditLease
  from '../../../../components/richtext/useGovernedRichTextEditLease'

import {
  clearGovernedRichTextDraftRecovery,
  readGovernedRichTextDraftRecovery,
  writeGovernedRichTextDraftRecovery,
} from '../../../../components/richtext/GovernedRichTextDraftRecovery'

import type {
  GovernedRichTextDraftRecoveryResult,
} from '../../../../components/richtext/GovernedRichTextDraftRecovery'

import {
  publishAssessmentProjectionChanged,
} from '../../models/assessmentProjectionInvalidation'

import {
  useAssessmentWorkspace,
} from './useAssessmentWorkspace'

import { useAssessmentControlMapBridge } from '../../controlMap/AssessmentControlMapBridgeContext'
import { canLeaveAssessmentObjectiveForControlMap } from '../../controlMap/assessmentControlMapNavigation'

interface Props {
  organizationId: string
  assessmentId: string
  frameworkSource: string
  node: AssessmentExecutionNode
  domainNode?: AssessmentExecutionNode | null
  controlNode?: AssessmentExecutionNode | null
  siblingObjectives?: AssessmentExecutionNode[]
  onSelectObjective?: (
    objective:
      AssessmentExecutionNode,
  ) => void
}

type SaveState =
  | 'idle'
  | 'saving'
  | 'syncing'
  | 'offline'
  | 'saved'
  | 'error'
  | 'conflict'

type ObjectiveMutation =
  (
    current:
      AssessmentObjectiveOperationalWorkspace,
  ) =>
    Promise<
      AssessmentObjectiveOperationalWorkspace
    >

type ObjectiveNarrativeRecoveryBundle = {
  implementationStatement:
    AssessmentObjectiveRichTextDocument | null
  summaryNotes:
    AssessmentObjectiveRichTextDocument | null
  c3PaoAssessmentNotes:
    AssessmentObjectiveRichTextDocument | null
}

function responseStatus(
  error: unknown,
) {
  if (
    !isAxiosError(
      error,
    )
  ) {
    return null
  }

  return (
    error.response
      ?.status ??
    null
  )
}

function errorMessage(
  error: unknown,
  fallback: string,
) {
  if (
    isAxiosError(
      error,
    )
  ) {
    const data =
      error.response
        ?.data

    if (
      data &&
      typeof data ===
        'object'
    ) {
      const candidate =
        'error' in data
          ? data.error
          : null

      if (
        typeof candidate ===
          'string' &&
        candidate.trim()
      ) {
        return candidate
      }
    }
  }

  if (
    error instanceof
      Error &&
    error.message
  ) {
    return error.message
  }

  return fallback
}

function saveStateLabel(
  state:
    SaveState,
) {
  switch (
    state
  ) {
    case 'saving':
      return 'Saving...'

    case 'syncing':
      return 'Syncing…'

    case 'offline':
      return 'Offline'

    case 'error':
      return 'Save Failed'

    case 'conflict':
      return 'Conflict Detected'

    default:
      return 'Saved'
  }
}

function saveStateColor(
  state:
    SaveState,
):
  | 'default'
  | 'success'
  | 'error'
  | 'warning'
  | 'info' {
  switch (
    state
  ) {
    case 'saving':
    case 'syncing':
      return 'default'

    case 'offline':
      return 'info'

    case 'error':
      return 'error'

    case 'conflict':
      return 'warning'

    default:
      return 'success'
  }
}

function formatDateTime(
  value:
    string | null,
) {
  if (!value) {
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

  return date.toLocaleString()
}

function richFingerprint(
  value:
    AssessmentObjectiveRichTextDocument | null,
) {
  if (!value) {
    return ''
  }

  return `${value.schemaVersion}:${value.contentJson}`
}

function objectiveNarrativeFingerprint(
  value:
    ObjectiveNarrativeRecoveryBundle,
) {
  return JSON.stringify([
    richFingerprint(
      value.implementationStatement,
    ),
    richFingerprint(
      value.summaryNotes,
    ),
    richFingerprint(
      value.c3PaoAssessmentNotes,
    ),
  ])
}

function objectiveNarrativeFromWorkspace(
  value:
    AssessmentObjectiveOperationalWorkspace,
): ObjectiveNarrativeRecoveryBundle {
  return {
    implementationStatement:
      value.implementationStatement,

    summaryNotes:
      value.summaryNotes,

    c3PaoAssessmentNotes:
      value.c3PaoAssessmentNotes,
  }
}

function isAssessmentObjectiveRichTextDocument(
  value: unknown,
): value is
  AssessmentObjectiveRichTextDocument | null {
  if (value === null) {
    return true
  }

  if (
    !value ||
    typeof value !==
      'object'
  ) {
    return false
  }

  const candidate =
    value as
      Record<string, unknown>

  return (
    typeof candidate.schemaVersion ===
      'number' &&
    Number.isInteger(
      candidate.schemaVersion,
    ) &&
    candidate.schemaVersion >
      0 &&
    typeof candidate.contentJson ===
      'string'
  )
}

function isObjectiveNarrativeRecoveryBundle(
  value: unknown,
): value is
  ObjectiveNarrativeRecoveryBundle {
  if (
    !value ||
    typeof value !==
      'object'
  ) {
    return false
  }

  const candidate =
    value as
      Record<string, unknown>

  return (
    isAssessmentObjectiveRichTextDocument(
      candidate.implementationStatement,
    ) &&
    isAssessmentObjectiveRichTextDocument(
      candidate.summaryNotes,
    ) &&
    isAssessmentObjectiveRichTextDocument(
      candidate.c3PaoAssessmentNotes,
    )
  )
}

function recoveryBundleAllowedForWorkspace(
  recovered:
    ObjectiveNarrativeRecoveryBundle,
  current:
    AssessmentObjectiveOperationalWorkspace,
) {
  if (
    !current.capabilities
      .canEditImplementationStatement &&
    richFingerprint(
      recovered.implementationStatement,
    ) !==
      richFingerprint(
        current.implementationStatement,
      )
  ) {
    return false
  }

  if (
    !current.capabilities
      .canEditSummaryNotes &&
    richFingerprint(
      recovered.summaryNotes,
    ) !==
      richFingerprint(
        current.summaryNotes,
      )
  ) {
    return false
  }

  if (
    !current.capabilities
      .canEditC3PaoAssessmentNotes &&
    richFingerprint(
      recovered.c3PaoAssessmentNotes,
    ) !==
      richFingerprint(
        current.c3PaoAssessmentNotes,
      )
  ) {
    return false
  }

  return true
}

function MetadataItem({
  label,
  value,
}: {
  label: string
  value: string
}) {
  return (
    <Box>
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          fontWeight:
            700,
          textTransform:
            'uppercase',
          letterSpacing:
            0.4,
        }}
      >
        {label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          mt:
            0.3,
          fontWeight:
            600,
          overflowWrap:
            'anywhere',
        }}
      >
        {value ||
          '—'}
      </Typography>
    </Box>
  )
}

function ContextMetric({
  label,
  value,
  onClick,
}: {
  label: string
  value: string
  onClick?:
    () => void
}) {
  return (
    <Button
      variant="text"
      disabled={
        !onClick
      }
      onClick={
        onClick
      }
      sx={{
        justifyContent:
          'space-between',
        minHeight:
          38,
        px:
          0.5,
        color:
          'text.primary',
        textTransform:
          'none',
      }}
    >
      <Typography
        variant="body2"
        color="text.secondary"
      >
        {label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          fontWeight:
            700,
        }}
      >
        {value}
      </Typography>
    </Button>
  )
}

export default function AssessmentObjectiveWorkspace({
  organizationId,
  assessmentId,
  frameworkSource,
  node,
  domainNode,
  controlNode,
  siblingObjectives = [],
  onSelectObjective,
}: Props) {
  const controlMapBridge = useAssessmentControlMapBridge()
  const {
    openSection,
    refreshWorkspace,
  } =
    useAssessmentWorkspace()

  const [
    activeTab,
    setActiveTab,
  ] =
    useState<
      AssessmentObjectiveWorkspaceTab
    >(
      'content',
    )

  const [
    connectedCounts,
    setConnectedCounts,
  ] =
    useState<
      AssessmentObjectiveConnectedDisplayCounts | null
    >(
      null,
    )

  const [
    workspace,
    setWorkspace,
  ] =
    useState<
      AssessmentObjectiveOperationalWorkspace | null
    >(
      null,
    )

  const workspaceRef =
    useRef<
      AssessmentObjectiveOperationalWorkspace | null
    >(
      null,
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      true,
    )

  const [
    loadError,
    setLoadError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    saveState,
    setSaveState,
  ] =
    useState<SaveState>(
      'idle',
    )

  const [
    saveRetryRevision,
    setSaveRetryRevision,
  ] =
    useState(
      0,
    )

  const mutationQueueRef =
    useRef<
      Promise<void>
    >(
      Promise.resolve(),
    )

  const pendingMutationsRef =
    useRef(
      0,
    )

  const mutationFailedRef =
    useRef(
      false,
    )

  const conflictFailedRef =
    useRef(
      false,
    )

    const [
    preparationStatuses,
    setPreparationStatuses,
  ] =
    useState<
      AssessmentObjectiveStatus[]
    >(
      [
        'NotSet',
      ],
    )

  const [
    trendingDetermination,
    setTrendingDetermination,
  ] =
    useState<
      AssessmentObjectiveTrendingDetermination | null
    >(
      'NotSet',
    )

    const [
    c3PaoEvidenceStatuses,
    setC3PaoEvidenceStatuses,
  ] =
    useState<
      AssessmentObjectiveStatus[]
    >(
      [
        'NotSet',
      ],
    )

  const [
    finalDetermination,
    setFinalDetermination,
  ] =
    useState<
      AssessmentObjectiveFinalDetermination
    >(
      'NotSet',
    )

  const [
    implementationDraft,
    setImplementationDraft,
  ] =
    useState<
      AssessmentObjectiveRichTextDocument | null
    >(
      null,
    )

  const implementationDraftRef =
    useRef<
      AssessmentObjectiveRichTextDocument | null
    >(
      null,
    )

  const implementationQueuedRef =
    useRef<
      string | null
    >(
      null,
    )
  const [
    summaryNotesDraft,
    setSummaryNotesDraft,
  ] =
    useState<
      AssessmentObjectiveRichTextDocument | null
    >(
      null,
    )

  const summaryNotesDraftRef =
    useRef<
      AssessmentObjectiveRichTextDocument | null
    >(
      null,
    )

  const summaryQueuedRef =
    useRef<
      string | null
    >(
      null,
    )

  const [
    c3PaoNotesDraft,
    setC3PaoNotesDraft,
  ] =
    useState<
      AssessmentObjectiveRichTextDocument | null
    >(
      null,
    )

  const c3PaoNotesDraftRef =
    useRef<
      AssessmentObjectiveRichTextDocument | null
    >(
      null,
    )

  const c3PaoNotesQueuedRef =
    useRef<
      string | null
    >(
      null,
    )

  const [
    providerNotesAvailable,
    setProviderNotesAvailable,
  ] =
    useState<
      boolean | null
    >(
      null,
    )

  const [
    providerNotes,
    setProviderNotes,
  ] =
    useState<
      AssessmentObjectiveProviderInternalNotes | null
    >(
      null,
    )

  const [
    providerNotesDraft,
    setProviderNotesDraft,
  ] =
    useState(
      '',
    )

  const providerNotesDraftRef =
    useRef(
      '',
    )

  const providerQueuedRef =
    useRef<
      string | null
    >(
      null,
    )

  const [
    providerSaveState,
    setProviderSaveState,
  ] =
    useState<SaveState>(
      'idle',
    )

  const [
    providerError,
    setProviderError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const narrativeLeaseEnabled =
    Boolean(
      workspace &&
      (
        workspace.capabilities
          .canEditImplementationStatement ||
        workspace.capabilities
          .canEditSummaryNotes ||
        workspace.capabilities
          .canEditC3PaoAssessmentNotes
      ),
    )

  const narrativeLease =
    useGovernedRichTextEditLease({
      organizationId,
      resourceType:
        'AssessmentObjectiveNarrative',
      resourceId:
        node.assessmentFrameworkNodeId,
      assessmentId,
      enabled:
        narrativeLeaseEnabled,
    })

  const narrativeLeaseCanEdit =
    narrativeLease.canEdit

  const narrativeLeaseState =
    narrativeLease.state

  const narrativeLeaseToken =
    narrativeLease.lease
      ?.leaseToken ??
    null

  const narrativeLeaseClientInstanceId =
    narrativeLease.clientInstanceId

  const narrativeRecoveryIdentity =
    useMemo(
      () => ({
        organizationId,
        resourceType:
          'AssessmentObjectiveNarrative',
        resourceId:
          node.assessmentFrameworkNodeId,
        assessmentId,
      }),
      [
        assessmentId,
        node.assessmentFrameworkNodeId,
        organizationId,
      ],
    )

  const [
    narrativeRecoveryConflict,
    setNarrativeRecoveryConflict,
  ] =
    useState<
      GovernedRichTextDraftRecoveryResult<
        ObjectiveNarrativeRecoveryBundle
      > |
      null
    >(
      null,
    )

  const [
    narrativeRecoveryRestored,
    setNarrativeRecoveryRestored,
  ] =
    useState(
      false,
    )

  const narrativeFlushRef =
    useRef<
      (
        () =>
          Promise<void>
      ) |
      null
    >(
      null,
    )

  const narrativeWasOfflineRef =
    useRef(
      narrativeLeaseState ===
        'offline',
    )

  const objectiveNavigationInFlightRef =
    useRef(
      false,
    )

  const currentNarrativeDraft =
    useCallback(
      (): ObjectiveNarrativeRecoveryBundle => ({
        implementationStatement:
          implementationDraftRef.current,

        summaryNotes:
          summaryNotesDraftRef.current,

        c3PaoAssessmentNotes:
          c3PaoNotesDraftRef.current,
      }),
      [],
    )

  const applyNarrativeDraftBundle =
    useCallback(
      (
        next:
          ObjectiveNarrativeRecoveryBundle,
      ) => {
        implementationDraftRef.current =
          next.implementationStatement

        summaryNotesDraftRef.current =
          next.summaryNotes

        c3PaoNotesDraftRef.current =
          next.c3PaoAssessmentNotes

        setImplementationDraft(
          next.implementationStatement,
        )

        setSummaryNotesDraft(
          next.summaryNotes,
        )

        setC3PaoNotesDraft(
          next.c3PaoAssessmentNotes,
        )
      },
      [],
    )

  const persistNarrativeRecoverySnapshot =
    useCallback(
      (
        baseWorkspace:
          AssessmentObjectiveOperationalWorkspace | null =
            workspaceRef.current,
      ) => {
        if (!baseWorkspace) {
          return
        }

        const draft =
          currentNarrativeDraft()

        writeGovernedRichTextDraftRecovery(
          narrativeRecoveryIdentity,
          objectiveNarrativeFingerprint(
            objectiveNarrativeFromWorkspace(
              baseWorkspace,
            ),
          ),
          objectiveNarrativeFingerprint(
            draft,
          ),
          draft,
        )
      },
      [
        currentNarrativeDraft,
        narrativeRecoveryIdentity,
      ],
    )

  const restoreNarrativeRecovery =
    useCallback(
      (
        current:
          AssessmentObjectiveOperationalWorkspace,
      ) => {
        const recovered =
          readGovernedRichTextDraftRecovery<
            ObjectiveNarrativeRecoveryBundle
          >(
            narrativeRecoveryIdentity,
            objectiveNarrativeFingerprint(
              objectiveNarrativeFromWorkspace(
                current,
              ),
            ),
          )

        if (!recovered) {
          return
        }

        if (
          !isObjectiveNarrativeRecoveryBundle(
            recovered.draft,
          ) ||
          !recoveryBundleAllowedForWorkspace(
            recovered.draft,
            current,
          )
        ) {
          clearGovernedRichTextDraftRecovery(
            narrativeRecoveryIdentity,
          )

          return
        }

        if (
          recovered.kind ===
            'conflict'
        ) {
          setNarrativeRecoveryConflict(
            recovered,
          )

          return
        }

        applyNarrativeDraftBundle(
          recovered.draft,
        )

        setNarrativeRecoveryRestored(
          true,
        )
      },
      [
        applyNarrativeDraftBundle,
        narrativeRecoveryIdentity,
      ],
    )

  const hasNarrativeDraftChanges =
    useCallback(
      () => {
        const current =
          workspaceRef.current

        if (!current) {
          return false
        }

        return (
          objectiveNarrativeFingerprint(
            currentNarrativeDraft(),
          ) !==
          objectiveNarrativeFingerprint(
            objectiveNarrativeFromWorkspace(
              current,
            ),
          )
        )
      },
      [
        currentNarrativeDraft,
      ],
    )

  const orderedObjectives =
    useMemo(
      () =>
        [
          ...siblingObjectives,
        ].sort(
          (
            left,
            right,
          ) =>
            left.sortOrder -
              right.sortOrder ||
            left.code.localeCompare(
              right.code,
            ),
        ),
      [
        siblingObjectives,
      ],
    )

  const currentObjectiveIndex =
    orderedObjectives.findIndex(
      objective =>
        objective.assessmentFrameworkNodeId ===
        node.assessmentFrameworkNodeId,
    )

  const previousObjective =
    currentObjectiveIndex >
      0
      ? orderedObjectives[
          currentObjectiveIndex -
            1
        ]
      : null

  const nextObjective =
    currentObjectiveIndex >=
        0 &&
    currentObjectiveIndex <
        orderedObjectives.length -
          1
      ? orderedObjectives[
          currentObjectiveIndex +
            1
        ]
      : null

  const applyInitialWorkspace =
    useCallback(
      (
        next:
          AssessmentObjectiveOperationalWorkspace,
      ) => {
        workspaceRef.current =
          next

        setWorkspace(
          next,
        )

        setPreparationStatuses(
          normalizeObjectiveStatusSelection(
            next.preparationStatuses,
          ),
        )

        setTrendingDetermination(
          next.trendingDetermination ??
            'NotSet',
        )

        setC3PaoEvidenceStatuses(
          normalizeObjectiveStatusSelection(
            next.c3PaoEvidenceStatuses,
          ),
        )

        setFinalDetermination(
          next.finalDetermination,
        )

        implementationDraftRef.current =
          next.implementationStatement

        setImplementationDraft(
          next.implementationStatement,
        )
        summaryNotesDraftRef.current =
          next.summaryNotes

        setSummaryNotesDraft(
          next.summaryNotes,
        )

        c3PaoNotesDraftRef.current =
          next.c3PaoAssessmentNotes

        setC3PaoNotesDraft(
          next.c3PaoAssessmentNotes,
        )

        implementationQueuedRef.current =
          null

        summaryQueuedRef.current =
          null

        c3PaoNotesQueuedRef.current =
          null
      },
      [],
    )

  const loadProviderNotes =
    useCallback(
      async () => {
        setProviderError(
          null,
        )

        try {
          const next =
            await getAssessmentObjectiveProviderInternalNotes(
              organizationId,
              assessmentId,
              node.assessmentFrameworkNodeId,
            )

          setProviderNotesAvailable(
            true,
          )

          setProviderNotes(
            next,
          )

          const text =
            next.notes ??
            ''

          providerNotesDraftRef.current =
            text

          setProviderNotesDraft(
            text,
          )

          providerQueuedRef.current =
            null

          setProviderSaveState(
            'saved',
          )
        } catch (
          error
        ) {
          const status =
            responseStatus(
              error,
            )

          if (
            status ===
              403 ||
            status ===
              404
          ) {
            setProviderNotesAvailable(
              false,
            )

            setProviderNotes(
              null,
            )

            providerNotesDraftRef.current =
              ''

            setProviderNotesDraft(
              '',
            )

            return
          }

          setProviderNotesAvailable(
            null,
          )

          setProviderError(
            errorMessage(
              error,
              'Provider Internal Notes could not be loaded.',
            ),
          )
        }
      },
      [
        assessmentId,
        node.assessmentFrameworkNodeId,
        organizationId,
      ],
    )

  const loadObjective =
    useCallback(
      async () => {
        setLoading(
          true,
        )

        setLoadError(
          null,
        )

        setNarrativeRecoveryConflict(
          null,
        )

        setNarrativeRecoveryRestored(
          false,
        )

        try {
          const next =
            await getAssessmentObjectiveOperationalWorkspace(
              organizationId,
              assessmentId,
              node.assessmentFrameworkNodeId,
            )

          applyInitialWorkspace(
            next,
          )

          restoreNarrativeRecovery(
            next,
          )

          setSaveState(
            'saved',
          )
        } catch (
          error
        ) {
          setLoadError(
            errorMessage(
              error,
              'Objective operational state could not be loaded.',
            ),
          )
        } finally {
          setLoading(
            false,
          )
        }

        void loadProviderNotes()
      },
      [
        applyInitialWorkspace,
        assessmentId,
        loadProviderNotes,
        node.assessmentFrameworkNodeId,
        organizationId,
        restoreNarrativeRecovery,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void loadObjective()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      loadObjective,
    ],
  )

  const acceptMutationWorkspace =
    useCallback(
      (
        next:
          AssessmentObjectiveOperationalWorkspace,
      ) => {
        workspaceRef.current =
          next

        setWorkspace(
          next,
        )
      },
      [],
    )

  const enqueueMutation =
    useCallback(
      (
        mutation:
          ObjectiveMutation,
        onSuccess?:
          (
            next:
              AssessmentObjectiveOperationalWorkspace,
          ) => void,
        onError?:
          () => void,
      ) => {
        if (
          pendingMutationsRef.current ===
          0
        ) {
          mutationFailedRef.current =
            false

          conflictFailedRef.current =
            false
        }

        pendingMutationsRef.current +=
          1

        setSaveState(
          'saving',
        )

        const run =
          async () => {
            const current =
              workspaceRef.current

            if (!current) {
              pendingMutationsRef.current =
                Math.max(
                  0,
                  pendingMutationsRef.current -
                    1,
                )

              return
            }

            try {
              const next =
                await mutation(
                  current,
                )

              acceptMutationWorkspace(
                next,
              )

              onSuccess?.(
                next,
              )

              /*
               * Refresh the active workspace immediately and notify
               * every other mounted Assessment projection that its
               * cached server projection is stale.
               */
              void refreshWorkspace()

              publishAssessmentProjectionChanged(
                {
                  organizationId,
                  assessmentId,
                },
              )
            } catch (
              error
            ) {
              mutationFailedRef.current =
                true

              if (
                responseStatus(
                  error,
                ) ===
                409
              ) {
                conflictFailedRef.current =
                  true
              }

              onError?.()
            } finally {
              pendingMutationsRef.current =
                Math.max(
                  0,
                  pendingMutationsRef.current -
                    1,
                )

              if (
                pendingMutationsRef.current ===
                0
              ) {
                if (
                  mutationFailedRef.current
                ) {
                  setSaveState(
                    conflictFailedRef.current
                      ? 'conflict'
                      : 'error',
                  )
                }
                else {
                  setSaveState(
                    'saved',
                  )
                }
              }
            }
          }

        mutationQueueRef.current =
          mutationQueueRef.current.then(
            run,
            run,
          )

        return mutationQueueRef.current
      },
      [
        acceptMutationWorkspace,
        refreshWorkspace,
        organizationId,
        assessmentId,
      ],
    )

  function savePreparationStatuses(
    next:
      AssessmentObjectiveStatus[],
  ) {
    setPreparationStatuses(
      next,
    )

    enqueueMutation(
      current =>
        updateAssessmentObjectivePreparationStatuses(
          organizationId,
          assessmentId,
          node.assessmentFrameworkNodeId,
          {
            expectedOperationalConcurrencyToken:
              current.operationalConcurrencyToken,
            preparationStatuses:
              next,
          },
        ),
      result =>
        setPreparationStatuses(
          result.preparationStatuses,
        ),
    )
  }

  function changePreparationStatuses(
    nextValues:
      AssessmentObjectiveStatus[],
  ) {
    const added =
      nextValues.find(
        value =>
          !preparationStatuses.includes(
            value,
          ),
      )

    const normalized =
      normalizeObjectiveStatusSelection(
        nextValues,
        added,
      )

    savePreparationStatuses(
      normalized,
    )
  }

  function changePreparationQuickFlag(
    value:
      'NeedsDocumentation'
      | 'NeedsTechnicalUpdate',
    checked: boolean,
  ) {
    savePreparationStatuses(
      toggleObjectiveStatus(
        preparationStatuses,
        value,
        checked,
      ),
    )
  }

  function saveTrending(
    next:
      AssessmentObjectiveTrendingDetermination | null,
  ) {
    setTrendingDetermination(
      next,
    )

    enqueueMutation(
      current =>
        updateAssessmentObjectiveTrending(
          organizationId,
          assessmentId,
          node.assessmentFrameworkNodeId,
          {
            expectedOperationalConcurrencyToken:
              current.operationalConcurrencyToken,
            trendingDetermination:
              next,
          },
        ),
      result =>
        setTrendingDetermination(
          result.trendingDetermination,
        ),
    )
  }

  function saveC3PaoStatuses(
    next:
      AssessmentObjectiveStatus[],
  ) {
    setC3PaoEvidenceStatuses(
      next,
    )

    enqueueMutation(
      current =>
        updateAssessmentObjectiveC3PaoEvidenceStatuses(
          organizationId,
          assessmentId,
          node.assessmentFrameworkNodeId,
          {
            expectedOperationalConcurrencyToken:
              current.operationalConcurrencyToken,
            c3PaoEvidenceStatuses:
              next,
          },
        ),
      result =>
        setC3PaoEvidenceStatuses(
          result.c3PaoEvidenceStatuses,
        ),
    )
  }

  function changeC3PaoStatuses(
    nextValues:
      AssessmentObjectiveStatus[],
  ) {
    const added =
      nextValues.find(
        value =>
          !c3PaoEvidenceStatuses.includes(
            value,
          ),
      )

    const normalized =
      normalizeObjectiveStatusSelection(
        nextValues,
        added,
      )

    saveC3PaoStatuses(
      normalized,
    )
  }

  function saveFinalDetermination(
    next:
      AssessmentObjectiveFinalDetermination,
  ) {
    setFinalDetermination(
      next,
    )

    enqueueMutation(
      current =>
        updateAssessmentObjectiveFinalDetermination(
          organizationId,
          assessmentId,
          node.assessmentFrameworkNodeId,
          {
            expectedAssessmentConcurrencyToken:
              current.assessmentConcurrencyToken,
            expectedExecutionConcurrencyToken:
              current.executionConcurrencyToken,
            expectedOperationalConcurrencyToken:
              current.operationalConcurrencyToken,
            finalDetermination:
              next,
          },
        ),
      result =>
        setFinalDetermination(
          result.finalDetermination,
        ),
    )
  }

  const queueImplementationStatementSave =
    useCallback(
      () => {
        const currentWorkspace =
          workspaceRef.current

        if (
          !currentWorkspace ||
          !currentWorkspace.capabilities
            .canEditImplementationStatement ||
          !narrativeLeaseCanEdit ||
          narrativeLeaseState ===
            'offline' ||
          !narrativeLeaseToken
        ) {
          return
        }

        const queuedValue =
          implementationDraftRef.current

        const queuedFingerprint =
          richFingerprint(
            queuedValue,
          )

        const persistedFingerprint =
          richFingerprint(
            currentWorkspace
              .implementationStatement,
          )

        if (
          queuedFingerprint ===
            persistedFingerprint ||
          implementationQueuedRef.current ===
            queuedFingerprint
        ) {
          return
        }

        implementationQueuedRef.current =
          queuedFingerprint

        persistNarrativeRecoverySnapshot(
          currentWorkspace,
        )

        enqueueMutation(
          current =>
            updateAssessmentObjectiveImplementationStatement(
              organizationId,
              assessmentId,
              node.assessmentFrameworkNodeId,
              {
                expectedOperationalConcurrencyToken:
                  current.operationalConcurrencyToken,

                editLeaseToken:
                  narrativeLeaseToken,

                editLeaseClientInstanceId:
                  narrativeLeaseClientInstanceId,

                implementationStatement:
                  queuedValue,
              },
            ),
          result => {
            const currentDraftMatchesQueued =
              richFingerprint(
                implementationDraftRef.current,
              ) ===
              queuedFingerprint

            if (
              currentDraftMatchesQueued
            ) {
              implementationDraftRef.current =
                result.implementationStatement

              setImplementationDraft(
                result.implementationStatement,
              )
            }

            if (
              implementationQueuedRef.current ===
                queuedFingerprint
            ) {
              implementationQueuedRef.current =
                null
            }

            persistNarrativeRecoverySnapshot(
              result,
            )
          },
          () => {
            if (
              implementationQueuedRef.current ===
                queuedFingerprint
            ) {
              implementationQueuedRef.current =
                null
            }

            persistNarrativeRecoverySnapshot()
          },
        )
      },
      [
        assessmentId,
        enqueueMutation,
        narrativeLeaseCanEdit,
        narrativeLeaseClientInstanceId,
        narrativeLeaseState,
        narrativeLeaseToken,
        node.assessmentFrameworkNodeId,
        organizationId,
        persistNarrativeRecoverySnapshot,
      ],
    )

  const queueSummaryNotesSave =
    useCallback(
      () => {
        const currentWorkspace =
          workspaceRef.current

        if (
          !currentWorkspace ||
          !currentWorkspace.capabilities
            .canEditSummaryNotes ||
          !narrativeLeaseCanEdit ||
          narrativeLeaseState ===
            'offline' ||
          !narrativeLeaseToken
        ) {
          return
        }

        const queuedValue =
          summaryNotesDraftRef.current

        const queuedFingerprint =
          richFingerprint(
            queuedValue,
          )

        const persistedFingerprint =
          richFingerprint(
            currentWorkspace.summaryNotes,
          )

        if (
          queuedFingerprint ===
            persistedFingerprint ||
          summaryQueuedRef.current ===
            queuedFingerprint
        ) {
          return
        }

        summaryQueuedRef.current =
          queuedFingerprint

        persistNarrativeRecoverySnapshot(
          currentWorkspace,
        )

        enqueueMutation(
          current =>
            updateAssessmentObjectiveSummaryNotes(
              organizationId,
              assessmentId,
              node.assessmentFrameworkNodeId,
              {
                expectedOperationalConcurrencyToken:
                  current.operationalConcurrencyToken,

                editLeaseToken:
                  narrativeLeaseToken,

                editLeaseClientInstanceId:
                  narrativeLeaseClientInstanceId,

                summaryNotes:
                  queuedValue,
              },
            ),
          result => {
            const currentDraftMatchesQueued =
              richFingerprint(
                summaryNotesDraftRef.current,
              ) ===
              queuedFingerprint

            if (
              currentDraftMatchesQueued
            ) {
              summaryNotesDraftRef.current =
                result.summaryNotes

              setSummaryNotesDraft(
                result.summaryNotes,
              )
            }

            if (
              summaryQueuedRef.current ===
                queuedFingerprint
            ) {
              summaryQueuedRef.current =
                null
            }

            persistNarrativeRecoverySnapshot(
              result,
            )
          },
          () => {
            if (
              summaryQueuedRef.current ===
                queuedFingerprint
            ) {
              summaryQueuedRef.current =
                null
            }

            persistNarrativeRecoverySnapshot()
          },
        )
      },
      [
        assessmentId,
        enqueueMutation,
        narrativeLeaseCanEdit,
        narrativeLeaseClientInstanceId,
        narrativeLeaseState,
        narrativeLeaseToken,
        node.assessmentFrameworkNodeId,
        organizationId,
        persistNarrativeRecoverySnapshot,
      ],
    )

  const queueC3PaoAssessmentNotesSave =
    useCallback(
      () => {
        const currentWorkspace =
          workspaceRef.current

        if (
          !currentWorkspace ||
          !currentWorkspace.capabilities
            .canEditC3PaoAssessmentNotes ||
          !narrativeLeaseCanEdit ||
          narrativeLeaseState ===
            'offline' ||
          !narrativeLeaseToken
        ) {
          return
        }

        const queuedValue =
          c3PaoNotesDraftRef.current

        const queuedFingerprint =
          richFingerprint(
            queuedValue,
          )

        const persistedFingerprint =
          richFingerprint(
            currentWorkspace
              .c3PaoAssessmentNotes,
          )

        if (
          queuedFingerprint ===
            persistedFingerprint ||
          c3PaoNotesQueuedRef.current ===
            queuedFingerprint
        ) {
          return
        }

        c3PaoNotesQueuedRef.current =
          queuedFingerprint

        persistNarrativeRecoverySnapshot(
          currentWorkspace,
        )

        enqueueMutation(
          current =>
            updateAssessmentObjectiveC3PaoAssessmentNotes(
              organizationId,
              assessmentId,
              node.assessmentFrameworkNodeId,
              {
                expectedOperationalConcurrencyToken:
                  current.operationalConcurrencyToken,

                editLeaseToken:
                  narrativeLeaseToken,

                editLeaseClientInstanceId:
                  narrativeLeaseClientInstanceId,

                c3PaoAssessmentNotes:
                  queuedValue,
              },
            ),
          result => {
            const currentDraftMatchesQueued =
              richFingerprint(
                c3PaoNotesDraftRef.current,
              ) ===
              queuedFingerprint

            if (
              currentDraftMatchesQueued
            ) {
              c3PaoNotesDraftRef.current =
                result.c3PaoAssessmentNotes

              setC3PaoNotesDraft(
                result.c3PaoAssessmentNotes,
              )
            }

            if (
              c3PaoNotesQueuedRef.current ===
                queuedFingerprint
            ) {
              c3PaoNotesQueuedRef.current =
                null
            }

            persistNarrativeRecoverySnapshot(
              result,
            )
          },
          () => {
            if (
              c3PaoNotesQueuedRef.current ===
                queuedFingerprint
            ) {
              c3PaoNotesQueuedRef.current =
                null
            }

            persistNarrativeRecoverySnapshot()
          },
        )
      },
      [
        assessmentId,
        enqueueMutation,
        narrativeLeaseCanEdit,
        narrativeLeaseClientInstanceId,
        narrativeLeaseState,
        narrativeLeaseToken,
        node.assessmentFrameworkNodeId,
        organizationId,
        persistNarrativeRecoverySnapshot,
      ],
    )

  const flushNarrative =
    useCallback(
      async () => {
        persistNarrativeRecoverySnapshot()

        queueImplementationStatementSave()
        queueSummaryNotesSave()
        queueC3PaoAssessmentNotesSave()

        await mutationQueueRef.current

        persistNarrativeRecoverySnapshot()
      },
      [
        persistNarrativeRecoverySnapshot,
        queueC3PaoAssessmentNotesSave,
        queueImplementationStatementSave,
        queueSummaryNotesSave,
      ],
    )

  useEffect(
    () => {
      narrativeFlushRef.current =
        flushNarrative

      return () => {
        narrativeFlushRef.current =
          null
      }
    },
    [
      flushNarrative,
    ],
  )

  useEffect(
    () => {
      if (
        !workspace ||
        !workspace.capabilities
          .canEditImplementationStatement ||
        !narrativeLeaseCanEdit ||
        narrativeLeaseState ===
          'offline' ||
        !narrativeLeaseToken
      ) {
        return
      }

      const draftFingerprint =
        richFingerprint(
          implementationDraft,
        )

      const persistedFingerprint =
        richFingerprint(
          workspace.implementationStatement,
        )

      if (
        draftFingerprint ===
          persistedFingerprint ||
        implementationQueuedRef.current ===
          draftFingerprint
      ) {
        return
      }

      const timer =
        window.setTimeout(
          () => {
            queueImplementationStatementSave()
          },
          700,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      implementationDraft,
      narrativeLeaseCanEdit,
      narrativeLeaseState,
      narrativeLeaseToken,
      queueImplementationStatementSave,
      saveRetryRevision,
      workspace,
    ],
  )

  useEffect(
    () => {
      if (
        !workspace ||
        !workspace.capabilities
          .canEditSummaryNotes ||
        !narrativeLeaseCanEdit ||
        narrativeLeaseState ===
          'offline' ||
        !narrativeLeaseToken
      ) {
        return
      }

      const draftFingerprint =
        richFingerprint(
          summaryNotesDraft,
        )

      const persistedFingerprint =
        richFingerprint(
          workspace.summaryNotes,
        )

      if (
        draftFingerprint ===
          persistedFingerprint ||
        summaryQueuedRef.current ===
          draftFingerprint
      ) {
        return
      }

      const timer =
        window.setTimeout(
          () => {
            queueSummaryNotesSave()
          },
          700,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      narrativeLeaseCanEdit,
      narrativeLeaseState,
      narrativeLeaseToken,
      queueSummaryNotesSave,
      saveRetryRevision,
      summaryNotesDraft,
      workspace,
    ],
  )

  useEffect(
    () => {
      if (
        !workspace ||
        !workspace.capabilities
          .canEditC3PaoAssessmentNotes ||
        !narrativeLeaseCanEdit ||
        narrativeLeaseState ===
          'offline' ||
        !narrativeLeaseToken
      ) {
        return
      }

      const draftFingerprint =
        richFingerprint(
          c3PaoNotesDraft,
        )

      const persistedFingerprint =
        richFingerprint(
          workspace.c3PaoAssessmentNotes,
        )

      if (
        draftFingerprint ===
          persistedFingerprint ||
        c3PaoNotesQueuedRef.current ===
          draftFingerprint
      ) {
        return
      }

      const timer =
        window.setTimeout(
          () => {
            queueC3PaoAssessmentNotesSave()
          },
          700,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      c3PaoNotesDraft,
      narrativeLeaseCanEdit,
      narrativeLeaseState,
      narrativeLeaseToken,
      queueC3PaoAssessmentNotesSave,
      saveRetryRevision,
      workspace,
    ],
  )

  useEffect(
    () => {
      if (
        narrativeLeaseState ===
          'offline'
      ) {
        narrativeWasOfflineRef.current =
          true

        return
      }

      if (
        narrativeLeaseState !==
          'owned' ||
        !narrativeWasOfflineRef.current
      ) {
        return
      }

      narrativeWasOfflineRef.current =
        false

      if (
        !hasNarrativeDraftChanges()
      ) {
        return
      }

      const timer =
        window.setTimeout(
          () => {
            setSaveState(
              'syncing',
            )

            void narrativeFlushRef.current?.()
          },
          0,
        )

      return () => {
        window.clearTimeout(
          timer,
        )
      }
    },
    [
      hasNarrativeDraftChanges,
      narrativeLeaseState,
    ],
  )

  useEffect(
    () => {
      const flushForNavigation =
        () => {
          persistNarrativeRecoverySnapshot()

          void narrativeFlushRef.current?.()
        }

      const handlePageHide =
        () => {
          if (
            hasNarrativeDraftChanges()
          ) {
            flushForNavigation()
          }
        }

      const handleBeforeUnload =
        (
          event:
            BeforeUnloadEvent,
        ) => {
          if (
            !hasNarrativeDraftChanges()
          ) {
            return
          }

          flushForNavigation()

          event.preventDefault()

          event.returnValue =
            ''
        }

      window.addEventListener(
        'pagehide',
        handlePageHide,
      )

      window.addEventListener(
        'beforeunload',
        handleBeforeUnload,
      )

      return () => {
        window.removeEventListener(
          'pagehide',
          handlePageHide,
        )

        window.removeEventListener(
          'beforeunload',
          handleBeforeUnload,
        )

        if (
          hasNarrativeDraftChanges()
        ) {
          persistNarrativeRecoverySnapshot()
        }
      }
    },
    [
      hasNarrativeDraftChanges,
      persistNarrativeRecoverySnapshot,
    ],
  )

  const prepareToLeaveForControlMap = useCallback(async () => {
    if (objectiveNavigationInFlightRef.current || !workspaceRef.current) return false
    objectiveNavigationInFlightRef.current = true
    try {
      persistNarrativeRecoverySnapshot()
      await flushNarrative()
      await mutationQueueRef.current
      const providerNotesSettled = !providerNotesAvailable || (
        providerNotes !== null &&
        providerQueuedRef.current === null &&
        providerNotesDraftRef.current === (providerNotes.notes ?? '') &&
        providerSaveState !== 'saving' &&
        providerSaveState !== 'error' &&
        providerSaveState !== 'conflict'
      )
      return canLeaveAssessmentObjectiveForControlMap({
        loaded: workspaceRef.current !== null,
        pendingMutations: pendingMutationsRef.current,
        mutationFailed: mutationFailedRef.current,
        conflictFailed: conflictFailedRef.current,
        narrativeDirty: hasNarrativeDraftChanges(),
        recoveryConflict: narrativeRecoveryConflict !== null,
        providerNotesSettled,
      })
    } finally {
      objectiveNavigationInFlightRef.current = false
    }
  }, [
    flushNarrative, hasNarrativeDraftChanges, narrativeRecoveryConflict,
    persistNarrativeRecoverySnapshot, providerNotes, providerNotesAvailable, providerSaveState,
  ])

  useLayoutEffect(
    () => controlMapBridge?.registerLeaveGuard(node.assessmentFrameworkNodeId, prepareToLeaveForControlMap),
    [controlMapBridge, node.assessmentFrameworkNodeId, prepareToLeaveForControlMap],
  )

  const selectObjectiveWithFlush =
    useCallback(
      async (
        target:
          AssessmentExecutionNode,
      ) => {
        if (
          !onSelectObjective ||
          objectiveNavigationInFlightRef.current
        ) {
          return
        }

        objectiveNavigationInFlightRef.current =
          true

        try {
          persistNarrativeRecoverySnapshot()

          await flushNarrative()

          await mutationQueueRef.current

          onSelectObjective(
            target,
          )
        } finally {
          objectiveNavigationInFlightRef.current =
            false
        }
      },
      [
        flushNarrative,
        onSelectObjective,
        persistNarrativeRecoverySnapshot,
      ],
    )
  useEffect(
    () => {
      if (
        !providerNotesAvailable ||
        !providerNotes
      ) {
        return
      }

      const persisted =
        providerNotes.notes ??
        ''

      if (
        providerNotesDraft ===
          persisted ||
        providerQueuedRef.current ===
          providerNotesDraft
      ) {
        return
      }

      const timer =
        window.setTimeout(
          () => {
            const queuedValue =
              providerNotesDraft

            providerQueuedRef.current =
              queuedValue

            setProviderSaveState(
              'saving',
            )

            void updateAssessmentObjectiveProviderInternalNotes(
              organizationId,
              assessmentId,
              node.assessmentFrameworkNodeId,
              {
                expectedAssessmentConcurrencyToken:
                  providerNotes.assessmentConcurrencyToken,
                expectedProviderNoteConcurrencyToken:
                  providerNotes.providerNoteConcurrencyToken,
                notes:
                  queuedValue.trim()
                    ? queuedValue
                    : null,
              },
            )
              .then(
                result => {
                  setProviderNotes(
                    result,
                  )

                  if (
                    providerNotesDraftRef.current ===
                    queuedValue
                  ) {
                    const canonical =
                      result.notes ??
                      ''

                    providerNotesDraftRef.current =
                      canonical

                    setProviderNotesDraft(
                      canonical,
                    )
                  }

                  providerQueuedRef.current =
                    null

                  setProviderSaveState(
                    'saved',
                  )
                },
              )
              .catch(
                error => {
                  providerQueuedRef.current =
                    null

                  setProviderSaveState(
                    responseStatus(
                      error,
                    ) ===
                      409
                      ? 'conflict'
                      : 'error',
                  )
                },
              )
          },
          700,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      assessmentId,
      node.assessmentFrameworkNodeId,
      organizationId,
      providerNotes,
      providerNotesAvailable,
      providerNotesDraft,
    ],
  )

  const narrativeDirty =
    workspace
      ? objectiveNarrativeFingerprint({
          implementationStatement:
            implementationDraft,

          summaryNotes:
            summaryNotesDraft,

          c3PaoAssessmentNotes:
            c3PaoNotesDraft,
        }) !==
        objectiveNarrativeFingerprint(
          objectiveNarrativeFromWorkspace(
            workspace,
          ),
        )
      : false

  const effectiveSaveState:
    SaveState =
      narrativeLeaseEnabled &&
      narrativeLeaseState ===
        'offline' &&
      narrativeDirty
        ? 'offline'
        : narrativeLeaseEnabled &&
            narrativeLeaseState ===
              'acquiring' &&
            narrativeDirty
          ? 'syncing'
          : narrativeDirty &&
              narrativeLeaseState ===
                'owned' &&
              saveState ===
                'saved'
            ? 'saving'
            : saveState
  if (
    loading &&
    !workspace
  ) {
    return (
      <Box
        sx={{
          display:
            'flex',
          justifyContent:
            'center',
          py:
            8,
        }}
      >
        <CircularProgress />
      </Box>
    )
  }

  if (
    !workspace
  ) {
    return (
      <Alert
        severity="error"
        action={
          <Button
            color="inherit"
            onClick={() =>
              void loadObjective()
            }
          >
            Retry
          </Button>
        }
      >
        {loadError ??
          'Objective operational state is unavailable.'}
      </Alert>
    )
  }

  const capabilities =
    workspace.capabilities


  return (
    <Stack
      spacing={2}
      data-testid="assessment-objective-workspace"
    >
      {loadError && (
        <Alert
          severity="error"
        >
          {loadError}
        </Alert>
      )}

      {narrativeRecoveryRestored && (
        <Alert
          severity="info"
          variant="outlined"
        >
          Recovered unsaved Objective Narrative changes from this browser session. Autosave will continue when the current editing lease permits it.
        </Alert>
      )}

      {narrativeRecoveryConflict && (
        <Alert
          severity="warning"
          action={
            <Stack
              direction="row"
              spacing={1}
            >
              <Button
                color="inherit"
                onClick={() => {
                  clearGovernedRichTextDraftRecovery(
                    narrativeRecoveryIdentity,
                  )

                  setNarrativeRecoveryConflict(
                    null,
                  )

                  setNarrativeRecoveryRestored(
                    false,
                  )
                }}
              >
                Discard Local Draft
              </Button>

              <Button
                color="inherit"
                onClick={() => {
                  const current =
                    workspaceRef.current

                  if (
                    !current ||
                    !isObjectiveNarrativeRecoveryBundle(
                      narrativeRecoveryConflict.draft,
                    ) ||
                    !recoveryBundleAllowedForWorkspace(
                      narrativeRecoveryConflict.draft,
                      current,
                    )
                  ) {
                    clearGovernedRichTextDraftRecovery(
                      narrativeRecoveryIdentity,
                    )

                    setNarrativeRecoveryConflict(
                      null,
                    )

                    setNarrativeRecoveryRestored(
                      false,
                    )

                    return
                  }

                  applyNarrativeDraftBundle(
                    narrativeRecoveryConflict.draft,
                  )

                  setNarrativeRecoveryConflict(
                    null,
                  )

                  setNarrativeRecoveryRestored(
                    true,
                  )

                  persistNarrativeRecoverySnapshot(
                    current,
                  )

                  void flushNarrative()
                }}
              >
                Use Local Draft
              </Button>
            </Stack>
          }
        >
          A local Objective Narrative recovery draft exists, but the authoritative server narrative changed after that draft was created. Arty has not applied the local draft automatically.
        </Alert>
      )}
      {narrativeLeaseEnabled &&
        narrativeLeaseState ===
          'held' && (
          <Alert
            severity="warning"
            action={
              <Button
                color="inherit"
                onClick={() =>
                  void narrativeLease.acquire()
                }
              >
                Retry
              </Button>
            }
          >
            Another editing session currently owns this Objective Narrative. Implementation Statement, Summary Notes, and C3PAO Assessment Notes are view-only until that lease is released or expires.
          </Alert>
        )}

      {narrativeLeaseEnabled &&
        narrativeLeaseState ===
          'expired' && (
          <Alert
            severity="warning"
            action={
              <Button
                color="inherit"
                onClick={() =>
                  void narrativeLease.acquire()
                }
              >
                Reacquire
              </Button>
            }
          >
            The Objective Narrative editing lease expired. Current drafts remain in this workspace, but autosave is blocked until the lease is reacquired.
          </Alert>
        )}

      {narrativeLeaseEnabled &&
        narrativeLeaseState ===
          'offline' && (
          <Alert
            severity="info"
            variant="outlined"
          >
            Arty is offline. Current Objective Narrative drafts remain in browser memory. Server autosave resumes only while this editing session still owns a valid lease.
          </Alert>
        )}

      {narrativeLeaseEnabled &&
        narrativeLeaseState ===
          'error' &&
        narrativeLease.error && (
          <Alert
            severity="error"
            action={
              <Button
                color="inherit"
                onClick={() =>
                  void narrativeLease.acquire()
                }
              >
                Retry Lease
              </Button>
            }
          >
            {narrativeLease.error}
          </Alert>
        )}
      {saveState ===
        'error' && (
        <Alert
          severity="error"
          action={
            <Button
              color="inherit"
              onClick={() =>
                setSaveRetryRevision(
                  current =>
                    current +
                    1,
                )
              }
            >
              Retry
            </Button>
          }
        >
          Save failed. The current draft remains in the workspace.
        </Alert>
      )}

      {saveState ===
        'conflict' && (
        <Alert
          severity="warning"
          action={
            <Button
              color="inherit"
              onClick={() => {
                persistNarrativeRecoverySnapshot()

                void loadObjective()
              }}
            >
              Reload
            </Button>
          }
        >
          Conflict detected. Reload the Objective before retrying the change.
        </Alert>
      )}

      <Paper
        variant="outlined"
        sx={{
          p: {
            xs:
              2,
            md:
              2.5,
          },
        }}
      >
        <Stack
          spacing={1.5}
        >
          <Stack
            direction={{
              xs:
                'column',
              lg:
                'row',
            }}
            spacing={2}
            sx={{
              justifyContent:
                'space-between',
              alignItems: {
                lg:
                  'flex-start',
              },
            }}
          >
            <Box
              sx={{
                minWidth:
                  0,
              }}
            >
              <Typography
                variant="h5"
                sx={{
                  fontWeight:
                    800,
                  overflowWrap:
                    'anywhere',
                }}
              >
                {workspace?.objectiveCode ??
                node.code}
              </Typography>

              <Typography
                variant="body1"
                color="text.secondary"
                sx={{
                  mt:
                    0.6,
                  maxWidth:
                    900,
                  lineHeight:
                    1.6,
                }}
              >
                {workspace?.objectiveStatement ??
                  'Objective statement is unavailable.'}
              </Typography>
            </Box>

            <Stack
              direction="row"
              spacing={0.75}
              sx={{
                flexWrap:
                  'wrap',
                gap:
                  0.75,
                justifyContent: {
                  lg:
                    'flex-end',
                },
              }}
            >
              <Chip
                size="small"
                label={`Prep: ${objectiveStatusSummary(
                  preparationStatuses,
                )}`}
              />

              <Chip
                size="small"
                label={`Trend: ${objectiveTrendingLabel(
                  trendingDetermination,
                )}`}
              />

              <Chip
                size="small"
                label={`Final: ${objectiveFinalLabel(
                  finalDetermination,
                )}`}
              />

              <Chip
                size="small"
                color={
                  saveStateColor(
                    effectiveSaveState,
                  )
                }
                label={
                  saveStateLabel(
                    effectiveSaveState,
                  )
                }
              />
            </Stack>
          </Stack>

          {onSelectObjective && (
            <Stack
              direction="row"
              spacing={1}
              sx={{
                justifyContent:
                  'space-between',
              }}
            >
              <Button
                size="small"
                variant="text"
                disabled={
                  !previousObjective
                }
                onClick={() => {
                  if (
                    previousObjective
                  ) {
                    void selectObjectiveWithFlush(
                      previousObjective,
                    )
                  }
                }}
              >
                Previous Objective
              </Button>

              <Button
                size="small"
                variant="text"
                disabled={
                  !nextObjective
                }
                onClick={() => {
                  if (
                    nextObjective
                  ) {
                    void selectObjectiveWithFlush(
                      nextObjective,
                    )
                  }
                }}
              >
                Next Objective
              </Button>
            </Stack>
          )}
        </Stack>
      </Paper>

      <Paper
        variant="outlined"
        sx={{
          overflow:
            'hidden',
        }}
      >
        <Tabs
          value={
            activeTab
          }
          onChange={(
            _,
            value:
              AssessmentObjectiveWorkspaceTab,
          ) =>
            setActiveTab(
              value,
            )
          }
          variant="scrollable"
          scrollButtons="auto"
          allowScrollButtonsMobile
          aria-label="Assessment Objective workspace"
          sx={{
            px:
              1,
            minHeight:
              52,
            '& .MuiTab-root': {
              minHeight:
                52,
              minWidth:
                'max-content',
              px:
                1.75,
              fontSize:
                '0.875rem',
              textTransform:
                'none',
              fontWeight:
                650,
            },
          }}
        >
          {assessmentObjectiveWorkspaceTabs.map(
            tab => (
              <Tab
                key={
                  tab.value
                }
                value={
                  tab.value
                }
                label={
                  tab.label
                }
              />
            ),
          )}
        </Tabs>
      </Paper>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              'minmax(0, 1fr)',
            lg:
              'minmax(0, 1fr) 280px',
          },
          gap:
            2,
          alignItems:
            'start',
        }}
      >
        <Stack
          spacing={2}
          sx={{
            minWidth:
              0,
          }}
        >
          {activeTab ===
            'content' && (
            <>
              <Paper
                variant="outlined"
                sx={{
                  p: {
                    xs:
                      2,
                    md:
                      2.5,
                  },
                }}
              >
                <Stack
                  spacing={2}
                >
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        750,
                    }}
                  >
                    Framework Content
                  </Typography>

                  <Box
                    sx={{
                      display:
                        'grid',
                      gridTemplateColumns: {
                        xs:
                          '1fr',
                        sm:
                          'repeat(3, minmax(0, 1fr))',
                      },
                      gap:
                        2,
                    }}
                  >
                  <MetadataItem
                    label="Objective ID"
                    value={
                      workspace?.objectiveCode ??
                      node.code
                    }
                  />

                  <MetadataItem
                    label="Control"
                    value={
                      workspace?.controlCode ??
                      controlNode?.code ??
                      '—'
                    }
                  />

                  <MetadataItem
                    label="Framework Source"
                    value={
                      workspace?.frameworkSource ??
                      frameworkSource
                    }
                  />
                  </Box>
                </Stack>
              </Paper>

              <Paper
                variant="outlined"
                sx={{
                  p: {
                    xs:
                      2,
                    md:
                      2.5,
                  },
                  borderColor:
                    'primary.main',
                }}
              >
                <Typography
                  variant="overline"
                  color="primary.main"
                  sx={{
                    fontWeight:
                      800,
                    letterSpacing:
                      0.8,
                  }}
                >
                  CONTROL STATEMENT
                </Typography>

                <Typography
                  variant="body1"
                  sx={{
                    mt:
                      0.75,
                    fontSize:
                      '1rem',
                    lineHeight:
                      1.7,
                    fontWeight:
                      550,
                    whiteSpace:
                      'pre-wrap',
                  }}
                >
                  {workspace?.controlStatement ??
                    'Control statement is unavailable.'}
                </Typography>
              </Paper>

              <Paper
                variant="outlined"
                sx={{
                  p: {
                    xs:
                      2,
                    md:
                      2.5,
                  },
                }}
              >
                <Stack
                  spacing={2.25}
                >
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        750,
                    }}
                  >
                    Preparation
                  </Typography>

                  <Autocomplete
                    multiple
                    disableCloseOnSelect
                    options={
                      objectiveStatusOptions
                    }
                    value={
                      objectiveStatusOptions.filter(
                        option =>
                          preparationStatuses.includes(
                            option.value,
                          ),
                      )
                    }
                    getOptionLabel={
                      option =>
                        option.label
                    }
                    isOptionEqualToValue={(
                      option,
                      value,
                    ) =>
                      option.value ===
                      value.value
                    }
                    disabled={
                      !capabilities
                        .canEditPreparationStatus
                    }
                    onChange={(
                      _,
                      next,
                    ) =>
                      changePreparationStatuses(
                        next.map(
                          option =>
                            option.value,
                        ),
                      )
                    }
                    renderInput={
                      params => (
                        <TextField
                          {...params}
                          label="Preparation Status"
                          helperText="Complete is mutually exclusive with outstanding preparation needs."
                        />
                      )
                    }
                  />

                  <Box>
                    <Typography
                      variant="subtitle2"
                      sx={{
                        mb:
                          0.5,
                        fontWeight:
                          700,
                      }}
                    >
                      Quick Flags
                    </Typography>

                    <Stack
                      direction={{
                        xs:
                          'column',
                        sm:
                          'row',
                      }}
                      spacing={{
                        sm:
                          2,
                      }}
                    >
                      <FormControlLabel
                        control={
                          <Checkbox
                            checked={
                              preparationStatuses.includes(
                                'NeedsDocumentation',
                              )
                            }
                            disabled={
                              !capabilities
                                .canEditPreparationStatus
                            }
                            onChange={
                              event =>
                                changePreparationQuickFlag(
                                  'NeedsDocumentation',
                                  event.target.checked,
                                )
                            }
                          />
                        }
                        label="Needs Documentation"
                      />

                      <FormControlLabel
                        control={
                          <Checkbox
                            checked={
                              preparationStatuses.includes(
                                'NeedsTechnicalUpdate',
                              )
                            }
                            disabled={
                              !capabilities
                                .canEditPreparationStatus
                            }
                            onChange={
                              event =>
                                changePreparationQuickFlag(
                                  'NeedsTechnicalUpdate',
                                  event.target.checked,
                                )
                            }
                          />
                        }
                        label="Needs Technical Update"
                      />
                    </Stack>
                  </Box>

                  <TextField
                    select
                    fullWidth
                    label="Trending Determination"
                    value={
                      trendingDetermination ??
                      ''
                    }
                    disabled={
                      !capabilities
                        .canEditTrendingDetermination
                    }
                    onChange={
                      event => {
                        const raw =
                          event.target.value

                        saveTrending(
                          raw
                            ? raw as
                                AssessmentObjectiveTrendingDetermination
                            : null,
                        )
                      }
                    }
                  >
                    <MenuItem
                      value=""
                    >
                      Not set
                    </MenuItem>

                    {objectiveTrendingOptions.map(
                      option => (
                        <MenuItem
                          key={
                            option.value
                          }
                          value={
                            option.value
                          }
                        >
                          {option.label}
                        </MenuItem>
                      ),
                    )}
                  </TextField>
                </Stack>
              </Paper>

              <AssessmentObjectiveRichTextEditor
                organizationId={
                  organizationId
                }
                assessmentId={
                  assessmentId
                }
                assessmentNodeId={
                  node.assessmentFrameworkNodeId
                }
                fieldKey="ImplementationStatement"
                canCollaborate={
                  capabilities
                    .canEditImplementationStatement &&
                  narrativeLeaseState !==
                    'offline'
                }
                canAnchor={
                  capabilities
                    .canEditImplementationStatement &&
                  narrativeLeaseCanEdit &&
                  narrativeLeaseState !==
                    'offline'
                }
                label="Implementation Statement"
                value={
                  implementationDraft
                }
                disabled={
                  !capabilities
                    .canEditImplementationStatement ||
                  !narrativeLeaseCanEdit
                }
                minHeight={
                  300
                }
                onRequestFlush={
                  flushNarrative
                }
                onChange={
                  next => {
                    implementationDraftRef.current =
                      next

                    setImplementationDraft(
                      next,
                    )


                    persistNarrativeRecoverySnapshot()
                  }
                }
              />

              <AssessmentObjectiveRichTextEditor
                organizationId={
                  organizationId
                }
                assessmentId={
                  assessmentId
                }
                assessmentNodeId={
                  node.assessmentFrameworkNodeId
                }
                fieldKey="SummaryNotes"
                canCollaborate={
                  capabilities
                    .canEditSummaryNotes &&
                  narrativeLeaseState !==
                    'offline'
                }
                canAnchor={
                  capabilities
                    .canEditSummaryNotes &&
                  narrativeLeaseCanEdit &&
                  narrativeLeaseState !==
                    'offline'
                }
                label="Summary Notes"
                value={
                  summaryNotesDraft
                }
                disabled={
                  !capabilities
                    .canEditSummaryNotes ||
                  !narrativeLeaseCanEdit
                }
                minHeight={
                  300
                }
                onRequestFlush={
                  flushNarrative
                }
                onChange={
                  next => {
                    summaryNotesDraftRef.current =
                      next

                    setSummaryNotesDraft(
                      next,
                    )


                    persistNarrativeRecoverySnapshot()
                  }
                }
              />
            </>
          )}

          {activeTab ===
            'c3pao' && (
            <>
              <Paper
                variant="outlined"
                sx={{
                  p: {
                    xs:
                      2,
                    md:
                      2.5,
                  },
                }}
              >
                <Stack
                  spacing={2.25}
                >
                  <Box>
                    <Typography
                      variant="overline"
                      color="primary.main"
                      sx={{
                        fontWeight:
                          800,
                        letterSpacing:
                          0.8,
                      }}
                    >
                      C3PAO STATUS
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{
                        mt:
                          0.4,
                      }}
                    >
                      Formal evaluator state is maintained independently from preparation state.
                    </Typography>
                  </Box>

                  <Autocomplete
                    multiple
                    disableCloseOnSelect
                    options={
                      objectiveStatusOptions
                    }
                    value={
                      objectiveStatusOptions.filter(
                        option =>
                          c3PaoEvidenceStatuses.includes(
                            option.value,
                          ),
                      )
                    }
                    getOptionLabel={
                      option =>
                        option.label
                    }
                    isOptionEqualToValue={(
                      option,
                      value,
                    ) =>
                      option.value ===
                      value.value
                    }
                    disabled={
                      !capabilities
                        .canEditC3PaoEvidenceStatus
                    }
                    onChange={(
                      _,
                      next,
                    ) =>
                      changeC3PaoStatuses(
                        next.map(
                          option =>
                            option.value,
                        ),
                      )
                    }
                    renderInput={
                      params => (
                        <TextField
                          {...params}
                          label="C3PAO Evidence Status"
                          helperText="Formal C3PAO evidence status is separate from Preparation Status."
                        />
                      )
                    }
                  />

                  <TextField
                    select
                    fullWidth
                    label="Final Determination"
                    value={
                      finalDetermination
                    }
                    disabled={
                      !capabilities
                        .canSetFinalDetermination
                    }
                    onChange={
                      event =>
                        saveFinalDetermination(
                          event.target.value as
                            AssessmentObjectiveFinalDetermination,
                        )
                    }
                  >
                    {objectiveFinalOptions.map(
                      option => (
                        <MenuItem
                          key={
                            option.value
                          }
                          value={
                            option.value
                          }
                        >
                          {option.label}
                        </MenuItem>
                      ),
                    )}
                  </TextField>
                </Stack>
              </Paper>

              {capabilities
                .canEditC3PaoAssessmentNotes ||
              c3PaoNotesDraft ? (
                <AssessmentObjectiveRichTextEditor
                  organizationId={
                    organizationId
                  }
                  assessmentId={
                    assessmentId
                  }
                  assessmentNodeId={
                    node.assessmentFrameworkNodeId
                  }
                  fieldKey="C3PaoAssessmentNotes"
                  canCollaborate={
                    capabilities
                      .canEditC3PaoAssessmentNotes &&
                    narrativeLeaseState !==
                      'offline'
                  }
                  canAnchor={
                    capabilities
                      .canEditC3PaoAssessmentNotes &&
                    narrativeLeaseCanEdit &&
                    narrativeLeaseState !==
                      'offline'
                  }
                  label="C3PAO Assessment Notes"
                  value={
                    c3PaoNotesDraft
                  }
                  disabled={
                  !capabilities
                    .canEditC3PaoAssessmentNotes ||
                  !narrativeLeaseCanEdit
                }
                  minHeight={
                    320
                  }
                  onRequestFlush={
                    flushNarrative
                  }
                  onChange={
                    next => {
                      c3PaoNotesDraftRef.current =
                        next
                    setC3PaoNotesDraft(
                      next,
                    )

                    persistNarrativeRecoverySnapshot()
                    }
                  }
                />
              ) : (
                <Alert
                  severity="info"
                >
                  C3PAO Assessment Notes are not available in the current access context.
                </Alert>
              )}
            </>
          )}

          <AssessmentObjectiveConnectedPanels
            organizationId={
              organizationId
            }
            assessmentId={
              assessmentId
            }
            assessmentNodeId={
              node.assessmentFrameworkNodeId
            }
            requirementNodeId={
              node.parentAssessmentNodeId
            }
            objectiveCode={
              node.code
            }
            activeTab={
              activeTab
            }
            onCountsChange={
              setConnectedCounts
            }
            onOpenSection={
                (
                  section,
                  recordId,
                ) =>
                  openSection(
                    section,
                    recordId,
                  )
              }
          />

          {activeTab ===
            'notes' && (
            <Stack
              spacing={2}
            >
              <AssessmentObjectiveRichTextEditor
                organizationId={
                  organizationId
                }
                assessmentId={
                  assessmentId
                }
                assessmentNodeId={
                  node.assessmentFrameworkNodeId
                }
                fieldKey="SummaryNotes"
                canCollaborate={
                  capabilities
                    .canEditSummaryNotes &&
                  narrativeLeaseState !==
                    'offline'
                }
                canAnchor={
                  capabilities
                    .canEditSummaryNotes &&
                  narrativeLeaseCanEdit &&
                  narrativeLeaseState !==
                    'offline'
                }
                label="Summary Notes"
                value={
                  summaryNotesDraft
                }
                disabled={
                  !capabilities
                    .canEditSummaryNotes ||
                  !narrativeLeaseCanEdit
                }
                minHeight={
                  340
                }
                onRequestFlush={
                  flushNarrative
                }
                onChange={
                  next => {
                    summaryNotesDraftRef.current =
                      next

                    setSummaryNotesDraft(
                      next,
                    )


                    persistNarrativeRecoverySnapshot()
                  }
                }
              />

              {providerNotesAvailable ===
                true &&
                providerNotes && (
                  <Paper
                    variant="outlined"
                    sx={{
                      p: {
                        xs:
                          2,
                        md:
                          2.5,
                      },
                    }}
                  >
                    <Stack
                      spacing={1.5}
                    >
                      <Stack
                        direction="row"
                        spacing={1}
                        sx={{
                          justifyContent:
                            'space-between',
                          alignItems:
                            'center',
                          flexWrap:
                            'wrap',
                          gap:
                            1,
                        }}
                      >
                        <Box>
                          <Typography
                            variant="h6"
                            sx={{
                              fontWeight:
                                750,
                            }}
                          >
                            Provider Internal Notes
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            Restricted Provider-delegated assessment context.
                          </Typography>
                        </Box>

                        <Chip
                          size="small"
                          color={
                            saveStateColor(
                              providerSaveState,
                            )
                          }
                          label={
                            saveStateLabel(
                              providerSaveState,
                            )
                          }
                        />
                      </Stack>

                      <TextField
                        fullWidth
                        multiline
                        minRows={7}
                        value={
                          providerNotesDraft
                        }
                        onChange={
                          event => {
                            const next =
                              event.target.value

                            providerNotesDraftRef.current =
                              next

                            setProviderNotesDraft(
                              next,
                            )
                          }
                        }
                        helperText="Provider-private content remains inaccessible to Organization users."
                      />
                    </Stack>
                  </Paper>
                )}

              {providerError && (
                <Alert
                  severity="warning"
                >
                  {providerError}
                </Alert>
              )}
            </Stack>
          )}

        </Stack>

        <Paper
          variant="outlined"
          sx={{
            p:
              2,
            position: {
              lg:
                'sticky',
            },
            top: {
              lg:
                16,
            },
          }}
        >
          <Stack
            spacing={1.25}
          >
            <Typography
              variant="subtitle1"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Objective Context
            </Typography>

            <MetadataItem
              label="Domain"
              value={
                domainNode
                  ?.code ??
                '—'
              }
            />

            <MetadataItem
              label="Control"
              value={
                controlNode
                  ?.code ??
                '—'
              }
            />

            <MetadataItem
              label="Preparation"
              value={
                objectiveStatusSummary(
                  preparationStatuses,
                )
              }
            />

            <MetadataItem
              label="Trending"
              value={
                objectiveTrendingLabel(
                  trendingDetermination,
                )
              }
            />

            <MetadataItem
              label="C3PAO Evidence"
              value={
                objectiveStatusSummary(
                  c3PaoEvidenceStatuses,
                )
              }
            />

            <MetadataItem
              label="Final"
              value={
                objectiveFinalLabel(
                  finalDetermination,
                )
              }
            />

            <Box
              sx={{
                pt:
                  0.5,
              }}
            >
              <Stack
                spacing={0.25}
              >
                <ContextMetric
                  label="Artifacts"
                  value={
                    connectedCounts
                      ? `${connectedCounts.artifactCount}`
                      : '—'
                  }
                  onClick={() =>
                    setActiveTab(
                      'artifacts',
                    )
                  }
                />

                <ContextMetric
                  label="Documents"
                  value={
                    connectedCounts
                      ? `${connectedCounts.documentCount}`
                      : '—'
                  }
                  onClick={() =>
                    setActiveTab(
                      'documentation',
                    )
                  }
                />

                <ContextMetric
                  label="Findings / POA&M"
                  value={
                    connectedCounts
                      ? `${
                          connectedCounts.findingCount +
                          connectedCounts.poamCount
                        }`
                      : '—'
                  }
                  onClick={() =>
                    setActiveTab(
                      'findings',
                    )
                  }
                />

                <ContextMetric
                  label="Tasks"
                  value={
                    connectedCounts
                      ? `${connectedCounts.taskCount}`
                      : '—'
                  }
                  onClick={() =>
                    setActiveTab(
                      'tasks',
                    )
                  }
                />
              </Stack>
            </Box>

            <MetadataItem
              label="Last Updated"
              value={
                formatDateTime(
                  workspace.updatedAtUtc,
                )
              }
            />

            <MetadataItem
              label="Updated By"
              value={
                workspace.updatedByUserId ??
                '—'
              }
            />
          </Stack>
        </Paper>
      </Box>
    </Stack>
  )
}
