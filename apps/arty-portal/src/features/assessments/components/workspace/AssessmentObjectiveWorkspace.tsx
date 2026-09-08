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

import {
  publishAssessmentProjectionChanged,
} from '../../models/assessmentProjectionInvalidation'

import {
  useAssessmentWorkspace,
} from './useAssessmentWorkspace'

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
  | 'warning' {
  switch (
    state
  ) {
    case 'saving':
      return 'default'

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

  useEffect(
    () => {
      if (
        !workspace ||
        !workspace.capabilities
          .canEditImplementationStatement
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
            const queuedFingerprint =
              draftFingerprint

            const queuedValue =
              implementationDraftRef.current

            implementationQueuedRef.current =
              queuedFingerprint

            enqueueMutation(
              current =>
                updateAssessmentObjectiveImplementationStatement(
                  organizationId,
                  assessmentId,
                  node.assessmentFrameworkNodeId,
                  {
                    expectedOperationalConcurrencyToken:
                      current.operationalConcurrencyToken,
                    implementationStatement:
                      queuedValue,
                  },
                ),
              result => {
                if (
                  richFingerprint(
                    implementationDraftRef.current,
                  ) ===
                    queuedFingerprint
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
              },
              () => {
                if (
                  implementationQueuedRef.current ===
                    queuedFingerprint
                ) {
                  implementationQueuedRef.current =
                    null
                }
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
      enqueueMutation,
      implementationDraft,
      node.assessmentFrameworkNodeId,
      organizationId,
      saveRetryRevision,
      workspace,
    ],
  )
  useEffect(
    () => {
      if (
        !workspace ||
        !workspace.capabilities
          .canEditSummaryNotes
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
            const queuedFingerprint =
              draftFingerprint

            const queuedValue =
              summaryNotesDraftRef.current

            summaryQueuedRef.current =
              queuedFingerprint

            enqueueMutation(
              current =>
                updateAssessmentObjectiveSummaryNotes(
                  organizationId,
                  assessmentId,
                  node.assessmentFrameworkNodeId,
                  {
                    expectedOperationalConcurrencyToken:
                      current.operationalConcurrencyToken,
                    summaryNotes:
                      queuedValue,
                  },
                ),
              result => {
                if (
                  richFingerprint(
                    summaryNotesDraftRef.current,
                  ) ===
                  queuedFingerprint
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
              },
              () => {
                if (
                  summaryQueuedRef.current ===
                  queuedFingerprint
                ) {
                  summaryQueuedRef.current =
                    null
                }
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
      enqueueMutation,
      node.assessmentFrameworkNodeId,
      organizationId,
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
          .canEditC3PaoAssessmentNotes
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
            const queuedFingerprint =
              draftFingerprint

            const queuedValue =
              c3PaoNotesDraftRef.current

            c3PaoNotesQueuedRef.current =
              queuedFingerprint

            enqueueMutation(
              current =>
                updateAssessmentObjectiveC3PaoAssessmentNotes(
                  organizationId,
                  assessmentId,
                  node.assessmentFrameworkNodeId,
                  {
                    expectedOperationalConcurrencyToken:
                      current.operationalConcurrencyToken,
                    c3PaoAssessmentNotes:
                      queuedValue,
                  },
                ),
              result => {
                if (
                  richFingerprint(
                    c3PaoNotesDraftRef.current,
                  ) ===
                  queuedFingerprint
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
              },
              () => {
                if (
                  c3PaoNotesQueuedRef.current ===
                  queuedFingerprint
                ) {
                  c3PaoNotesQueuedRef.current =
                    null
                }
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
      c3PaoNotesDraft,
      enqueueMutation,
      node.assessmentFrameworkNodeId,
      organizationId,
      saveRetryRevision,
      workspace,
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
              onClick={() =>
                void loadObjective()
              }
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
                    saveState,
                  )
                }
                label={
                  saveStateLabel(
                    saveState,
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
                    onSelectObjective(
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
                    onSelectObjective(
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
                label="Implementation Statement"
                value={
                  implementationDraft
                }
                disabled={
                  !capabilities
                    .canEditImplementationStatement
                }
                minHeight={
                  300
                }
                onChange={
                  next => {
                    implementationDraftRef.current =
                      next

                    setImplementationDraft(
                      next,
                    )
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
                label="Summary Notes"
                value={
                  summaryNotesDraft
                }
                disabled={
                  !capabilities
                    .canEditSummaryNotes
                }
                minHeight={
                  300
                }
                onChange={
                  next => {
                    summaryNotesDraftRef.current =
                      next

                    setSummaryNotesDraft(
                      next,
                    )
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
                  label="C3PAO Assessment Notes"
                  value={
                    c3PaoNotesDraft
                  }
                  disabled={
                    !capabilities
                      .canEditC3PaoAssessmentNotes
                  }
                  minHeight={
                    320
                  }
                  onChange={
                    next => {
                      c3PaoNotesDraftRef.current =
                        next

                      setC3PaoNotesDraft(
                        next,
                      )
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
                label="Summary Notes"
                value={
                  summaryNotesDraft
                }
                disabled={
                  !capabilities
                    .canEditSummaryNotes
                }
                minHeight={
                  340
                }
                onChange={
                  next => {
                    summaryNotesDraftRef.current =
                      next

                    setSummaryNotesDraft(
                      next,
                    )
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
