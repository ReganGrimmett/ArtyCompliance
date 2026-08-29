import {
  Alert,
  Autocomplete,
  Box,
  Button,
  Chip,
  CircularProgress,
  Divider,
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
  useState,
} from 'react'

import type {
  AssessmentExecutionNode,
  AssessmentExecutionNodeHistory,
  AssessmentObjectiveAssessorNotes,
  AssessmentObjectivePrivateNoteRevision,
  AssessmentObjectiveProviderInternalNotes,
  AssessmentObjectiveWorkspace as AssessmentObjectiveWorkspaceModel,
} from '../../../../services/api/assessmentExecution'

import {
  getAssessmentExecutionNodeHistory,
  getAssessmentObjectiveAssessorNoteHistory,
  getAssessmentObjectiveAssessorNotes,
  getAssessmentObjectiveProviderInternalNoteHistory,
  getAssessmentObjectiveProviderInternalNotes,
  getAssessmentObjectiveWorkspace,
  updateAssessmentObjectiveAssessorNotes,
  updateAssessmentObjectiveProviderInternalNotes,
  updateAssessmentObjectiveWorkspace,
} from '../../../../services/api/assessmentExecution'

import type {
  AssessmentAssessor,
} from '../../../../services/api/assessmentConfiguration'

import {
  getAssessmentConfiguration,
} from '../../../../services/api/assessmentConfiguration'

import {
  assessmentObjectiveContentTabs,
} from '../../requirements/models/assessmentRequirementFiltersModel'

import type {
  AssessmentObjectiveContentTab,
} from '../../requirements/models/assessmentRequirementFiltersModel'

import {
  useAssessmentWorkspace,
} from './useAssessmentWorkspace'


interface Props {
  organizationId: string
  assessmentId: string
  node: AssessmentExecutionNode
  domainNode?: AssessmentExecutionNode | null
  controlNode?: AssessmentExecutionNode | null
  siblingObjectives?: AssessmentExecutionNode[]
  onSelectObjective?: (
    objective:
      AssessmentExecutionNode,
  ) => void
}


type ObjectiveSaveState =
  | 'idle'
  | 'saving'
  | 'saved'
  | 'error'
  | 'conflict'


type PrivateSaveState =
  | 'idle'
  | 'saving'
  | 'saved'
  | 'error'
  | 'conflict'


type ObjectiveDraft = {
  assessmentMethodsText: string
  trendingDetermination: string
  assignedAssessorUserId: string
  dueDate: string
  implementationStatement: string
  organizationFacingNotes: string
}


function formatState(
  value:
    | string
    | null
    | undefined,
) {
  if (!value) {
    return 'Not set'
  }

  return value
    .replace(
      /([a-z])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[_-]+/g,
      ' ',
    )
}


function formatDateTime(
  value:
    | string
    | null
    | undefined,
) {
  if (!value) {
    return 'Not recorded'
  }

  const parsed =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return value
  }

  return parsed.toLocaleString()
}


function dateInputValue(
  value:
    | string
    | null
    | undefined,
) {
  if (!value) {
    return ''
  }

  return value.slice(
    0,
    10,
  )
}


function dateToUtc(
  value: string,
) {
  return value
    ? `${value}T00:00:00.000Z`
    : null
}


function normalizeMethods(
  value: string,
) {
  const seen =
    new Set<string>()

  const result:
    string[] =
    []

  for (
    const candidate
    of value.split(
      /[\n,;]+/,
    )
  ) {
    const trimmed =
      candidate.trim()

    if (!trimmed) {
      continue
    }

    const key =
      trimmed.toLocaleLowerCase()

    if (
      seen.has(
        key,
      )
    ) {
      continue
    }

    seen.add(
      key,
    )

    result.push(
      trimmed,
    )
  }

  return result
}


function draftFromWorkspace(
  workspace:
    AssessmentObjectiveWorkspaceModel,
): ObjectiveDraft {
  return {
    assessmentMethodsText:
      workspace.assessmentMethods.join(
        '\n',
      ),

    trendingDetermination:
      workspace.trendingDetermination ??
      '',

    assignedAssessorUserId:
      workspace.assignedAssessorUserId ??
      '',

    dueDate:
      dateInputValue(
        workspace.dueDateUtc,
      ),

    implementationStatement:
      workspace.implementationStatement ??
      '',

    organizationFacingNotes:
      workspace.organizationFacingNotes ??
      '',
  }
}


function draftFingerprint(
  draft: ObjectiveDraft,
) {
  return JSON.stringify({
    assessmentMethods:
      normalizeMethods(
        draft.assessmentMethodsText,
      ),

    trendingDetermination:
      draft.trendingDetermination,

    assignedAssessorUserId:
      draft.assignedAssessorUserId,

    dueDate:
      draft.dueDate,

    implementationStatement:
      draft.implementationStatement,

    organizationFacingNotes:
      draft.organizationFacingNotes,
  })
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
    error.response?.status ??
    null
  )
}


function isRestrictedError(
  error: unknown,
) {
  const status =
    responseStatus(
      error,
    )

  return (
    status === 403 ||
    status === 404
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
      error.response?.data

    if (
      data &&
      typeof data === 'object'
    ) {
      const record =
        data as {
          error?: unknown
          message?: unknown
        }

      if (
        typeof record.error ===
          'string' &&
        record.error.trim()
      ) {
        return record.error
      }

      if (
        typeof record.message ===
          'string' &&
        record.message.trim()
      ) {
        return record.message
      }
    }
  }

  if (
    error instanceof Error &&
    error.message.trim()
  ) {
    return error.message
  }

  return fallback
}


function MetadataRow({
  label,
  value,
}: {
  label: string
  value: string
}) {
  return (
    <Box
      sx={{
        display:
          'grid',
        gridTemplateColumns:
          'minmax(0, 0.9fr) minmax(0, 1.1fr)',
        gap:
          1,
        py:
          0.85,
        borderBottom:
          '1px solid',
        borderColor:
          'divider',
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          fontWeight:
            650,
        }}
      >
        {label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          textAlign:
            'right',
          overflowWrap:
            'anywhere',
        }}
      >
        {value}
      </Typography>
    </Box>
  )
}


function SummaryTile({
  label,
  value,
}: {
  label: string
  value: string
}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          1.5,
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
            650,
          mb:
            0.45,
        }}
      >
        {label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          fontWeight:
            700,
          overflowWrap:
            'anywhere',
        }}
      >
        {value}
      </Typography>
    </Paper>
  )
}


function CanonicalHandoff({
  title,
  description,
  countLabel,
  actionLabel,
  onOpen,
}: {
  title: string
  description: string
  countLabel: string
  actionLabel: string
  onOpen: () => void
}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          2.25,
      }}
    >
      <Stack
        spacing={1.5}
      >
        <Box>
          <Typography
            variant="subtitle1"
            sx={{
              fontWeight:
                750,
            }}
          >
            {title}
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt:
                0.5,
            }}
          >
            {description}
          </Typography>
        </Box>

        <Divider />

        <Box
          sx={{
            display:
              'flex',
            gap:
              1,
            flexWrap:
              'wrap',
            alignItems:
              'center',
            justifyContent:
              'space-between',
          }}
        >
          <Chip
            size="small"
            label={countLabel}
          />

          <Button
            variant="outlined"
            onClick={onOpen}
          >
            {actionLabel}
          </Button>
        </Box>
      </Stack>
    </Paper>
  )
}


function HistoryRevision({
  title,
  actor,
  occurredAt,
  detail,
}: {
  title: string
  actor?: string | null
  occurredAt: string
  detail?: string | null
}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          1.75,
      }}
    >
      <Typography
        variant="body2"
        sx={{
          fontWeight:
            700,
        }}
      >
        {title}
      </Typography>

      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          mt:
            0.4,
        }}
      >
        {actor
          ? `Actor: ${actor} · `
          : ''}
        {formatDateTime(
          occurredAt,
        )}
      </Typography>

      {detail ? (
        <Typography
          variant="body2"
          sx={{
            mt:
              1,
            whiteSpace:
              'pre-wrap',
            overflowWrap:
              'anywhere',
          }}
        >
          {detail}
        </Typography>
      ) : null}
    </Paper>
  )
}


export default function AssessmentObjectiveWorkspace({
  organizationId,
  assessmentId,
  node,
  domainNode,
  controlNode,
  siblingObjectives,
  onSelectObjective,
}: Props) {
  const {
    setSection,
    refreshWorkspace,
  } =
    useAssessmentWorkspace()

  const [
    activeTab,
    setActiveTab,
  ] =
    useState<
      AssessmentObjectiveContentTab
    >(
      'content',
    )

  const [
    objective,
    setObjective,
  ] =
    useState<
      AssessmentObjectiveWorkspaceModel | null
    >(
      null,
    )

  const [
    draft,
    setDraft,
  ] =
    useState<ObjectiveDraft>({
      assessmentMethodsText:
        '',
      trendingDetermination:
        '',
      assignedAssessorUserId:
        '',
      dueDate:
        '',
      implementationStatement:
        '',
      organizationFacingNotes:
        '',
    })

  const [
    persistedFingerprint,
    setPersistedFingerprint,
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
    useState<ObjectiveSaveState>(
      'idle',
    )

  const [
    saveError,
    setSaveError,
  ] =
    useState<
      string | null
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
    assessors,
    setAssessors,
  ] =
    useState<
      AssessmentAssessor[]
    >(
      [],
    )

  const [
    assessorDirectoryError,
    setAssessorDirectoryError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    assessorNotesAvailable,
    setAssessorNotesAvailable,
  ] =
    useState<
      boolean | null
    >(
      null,
    )

  const [
    assessorNotes,
    setAssessorNotes,
  ] =
    useState<
      AssessmentObjectiveAssessorNotes | null
    >(
      null,
    )

  const [
    assessorNotesDraft,
    setAssessorNotesDraft,
  ] =
    useState(
      '',
    )

  const [
    assessorSaveState,
    setAssessorSaveState,
  ] =
    useState<PrivateSaveState>(
      'idle',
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

  const [
    providerSaveState,
    setProviderSaveState,
  ] =
    useState<PrivateSaveState>(
      'idle',
    )

  const [
    privateError,
    setPrivateError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    sharedHistory,
    setSharedHistory,
  ] =
    useState<
      AssessmentExecutionNodeHistory[]
    >(
      [],
    )

  const [
    assessorHistory,
    setAssessorHistory,
  ] =
    useState<
      AssessmentObjectivePrivateNoteRevision[]
    >(
      [],
    )

  const [
    providerHistory,
    setProviderHistory,
  ] =
    useState<
      AssessmentObjectivePrivateNoteRevision[]
    >(
      [],
    )

  const [
    historyLoading,
    setHistoryLoading,
  ] =
    useState(
      false,
    )

  const [
    historyError,
    setHistoryError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    historyRevision,
    setHistoryRevision,
  ] =
    useState(
      0,
    )


  const acceptSharedWorkspace =
    useCallback(
      (
        next:
          AssessmentObjectiveWorkspaceModel,
      ) => {
        const nextDraft =
          draftFromWorkspace(
            next,
          )

        setObjective(
          next,
        )

        setDraft(
          nextDraft,
        )

        setPersistedFingerprint(
          draftFingerprint(
            nextDraft,
          ),
        )
      },
      [],
    )


  const loadShared =
    useCallback(
      async () => {
        try {
          const next =
            await getAssessmentObjectiveWorkspace(
              organizationId,
              assessmentId,
              node.assessmentFrameworkNodeId,
            )

          acceptSharedWorkspace(
            next,
          )

          setSaveState(
            'idle',
          )

          setSaveError(
            null,
          )

          try {
            const configuration =
              await getAssessmentConfiguration(
                organizationId,
                assessmentId,
              )

            setAssessors(
              configuration.assessors,
            )

            setAssessorDirectoryError(
              null,
            )
          } catch (error) {
            setAssessors(
              [],
            )

            setAssessorDirectoryError(
              errorMessage(
                error,
                'The configured assessor list could not be loaded.',
              ),
            )
          }
        } catch (error) {
          setLoadError(
            errorMessage(
              error,
              'The Objective workspace could not be loaded.',
            ),
          )
        } finally {
          setLoading(
            false,
          )
        }
      },
      [
        acceptSharedWorkspace,
        assessmentId,
        node.assessmentFrameworkNodeId,
        organizationId,
      ],
    )


  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void loadShared()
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
      loadShared,
    ],
  )


  useEffect(
    () => {
      let active =
        true

      const loadAssessorNotes =
        async () => {
          try {
            const next =
              await getAssessmentObjectiveAssessorNotes(
                organizationId,
                assessmentId,
                node.assessmentFrameworkNodeId,
              )

            if (!active) {
              return
            }

            setAssessorNotes(
              next,
            )

            setAssessorNotesDraft(
              next.assessorNotes ??
              '',
            )

            setAssessorNotesAvailable(
              true,
            )
          } catch (error) {
            if (!active) {
              return
            }

            if (
              isRestrictedError(
                error,
              )
            ) {
              setAssessorNotesAvailable(
                false,
              )

              return
            }

            setAssessorNotesAvailable(
              false,
            )

            setPrivateError(
              errorMessage(
                error,
                'An authorized private note surface could not be loaded.',
              ),
            )
          }
        }

      const loadProviderNotes =
        async () => {
          try {
            const next =
              await getAssessmentObjectiveProviderInternalNotes(
                organizationId,
                assessmentId,
                node.assessmentFrameworkNodeId,
              )

            if (!active) {
              return
            }

            setProviderNotes(
              next,
            )

            setProviderNotesDraft(
              next.notes ??
              '',
            )

            setProviderNotesAvailable(
              true,
            )
          } catch (error) {
            if (!active) {
              return
            }

            if (
              isRestrictedError(
                error,
              )
            ) {
              setProviderNotesAvailable(
                false,
              )

              return
            }

            setProviderNotesAvailable(
              false,
            )

            setPrivateError(
              errorMessage(
                error,
                'An authorized private note surface could not be loaded.',
              ),
            )
          }
        }

      void loadAssessorNotes()
      void loadProviderNotes()

      return () => {
        active =
          false
      }
    },
    [
      assessmentId,
      node.assessmentFrameworkNodeId,
      organizationId,
    ],
  )


  const currentFingerprint =
    useMemo(
      () =>
        draftFingerprint(
          draft,
        ),
      [
        draft,
      ],
    )

  const sharedDirty =
    persistedFingerprint !==
      null &&
    currentFingerprint !==
      persistedFingerprint


  const changeDraft =
    useCallback(
      (
        patch:
          Partial<ObjectiveDraft>,
      ) => {
        setDraft(
          current => ({
            ...current,
            ...patch,
          }),
        )

        setSaveError(
          null,
        )

        setSaveState(
          current =>
            current ===
            'conflict'
              ? 'conflict'
              : 'idle',
        )
      },
      [],
    )


  useEffect(
    () => {
      if (
        !objective ||
        persistedFingerprint ===
          null ||
        !sharedDirty ||
        saveState ===
          'saving' ||
        saveState ===
          'conflict'
      ) {
        return
      }

      const snapshot =
        draft

      const snapshotFingerprint =
        draftFingerprint(
          snapshot,
        )

      const timer =
        window.setTimeout(
          async () => {
            setSaveState(
              'saving',
            )

            setSaveError(
              null,
            )

            try {
              const next =
                await updateAssessmentObjectiveWorkspace(
                  organizationId,
                  assessmentId,
                  node.assessmentFrameworkNodeId,
                  {
                    expectedAssessmentConcurrencyToken:
                      objective.assessmentConcurrencyToken,

                    expectedExecutionConcurrencyToken:
                      objective.executionConcurrencyToken,

                    assessmentMethods:
                      normalizeMethods(
                        snapshot.assessmentMethodsText,
                      ),

                    trendingDetermination:
                      snapshot.trendingDetermination ||
                      null,

                    assignedAssessorUserId:
                      snapshot.assignedAssessorUserId ||
                      null,

                    dueDateUtc:
                      dateToUtc(
                        snapshot.dueDate,
                      ),

                    implementationStatement:
                      snapshot.implementationStatement ||
                      null,

                    organizationFacingNotes:
                      snapshot.organizationFacingNotes ||
                      null,
                  },
                )

              const nextDraft =
                draftFromWorkspace(
                  next,
                )

              const nextFingerprint =
                draftFingerprint(
                  nextDraft,
                )

              setObjective(
                next,
              )

              setPersistedFingerprint(
                nextFingerprint,
              )

              setDraft(
                current =>
                  draftFingerprint(
                    current,
                  ) ===
                  snapshotFingerprint
                    ? nextDraft
                    : current,
              )

              setSaveState(
                'saved',
              )

              refreshWorkspace()
            } catch (error) {
              if (
                responseStatus(
                  error,
                ) ===
                409
              ) {
                setSaveState(
                  'conflict',
                )

                setSaveError(
                  'The Objective changed elsewhere. Reload the server version before continuing.',
                )

                return
              }

              setSaveState(
                'error',
              )

              setSaveError(
                errorMessage(
                  error,
                  'Objective changes could not be saved.',
                ),
              )
            }
          },
          700,
        )

      return () => {
        window.clearTimeout(
          timer,
        )
      }
    },
    [
      assessmentId,
      draft,
      node.assessmentFrameworkNodeId,
      objective,
      organizationId,
      persistedFingerprint,
      refreshWorkspace,
      saveState,
      sharedDirty,
    ],
  )


  const saveAssessorNotes =
    async () => {
      if (
        !objective ||
        !assessorNotes ||
        sharedDirty ||
        saveState ===
          'saving'
      ) {
        return
      }

      setAssessorSaveState(
        'saving',
      )

      setPrivateError(
        null,
      )

      try {
        const nextNotes =
          await updateAssessmentObjectiveAssessorNotes(
            organizationId,
            assessmentId,
            node.assessmentFrameworkNodeId,
            {
              expectedAssessmentConcurrencyToken:
                objective.assessmentConcurrencyToken,

              expectedExecutionConcurrencyToken:
                assessorNotes.executionConcurrencyToken,

              assessorNotes:
                assessorNotesDraft ||
                null,
            },
          )

        setAssessorNotes(
          nextNotes,
        )

        setAssessorNotesDraft(
          nextNotes.assessorNotes ??
          '',
        )

        const nextWorkspace =
          await getAssessmentObjectiveWorkspace(
            organizationId,
            assessmentId,
            node.assessmentFrameworkNodeId,
          )

        acceptSharedWorkspace(
          nextWorkspace,
        )

        setAssessorSaveState(
          'saved',
        )

        setHistoryRevision(
          current =>
            current + 1,
        )

        refreshWorkspace()
      } catch (error) {
        if (
          responseStatus(
            error,
          ) ===
          409
        ) {
          setAssessorSaveState(
            'conflict',
          )

          setPrivateError(
            'Assessor Notes changed concurrently. Reload before retrying.',
          )

          return
        }

        if (
          isRestrictedError(
            error,
          )
        ) {
          setAssessorNotesAvailable(
            false,
          )

          setAssessorNotes(
            null,
          )

          setAssessorNotesDraft(
            '',
          )

          return
        }

        setAssessorSaveState(
          'error',
        )

        setPrivateError(
          errorMessage(
            error,
            'Assessor Notes could not be saved.',
          ),
        )
      }
    }


  const saveProviderNotes =
    async () => {
      if (
        !objective ||
        !providerNotes ||
        sharedDirty ||
        saveState ===
          'saving'
      ) {
        return
      }

      setProviderSaveState(
        'saving',
      )

      setPrivateError(
        null,
      )

      try {
        const next =
          await updateAssessmentObjectiveProviderInternalNotes(
            organizationId,
            assessmentId,
            node.assessmentFrameworkNodeId,
            {
              expectedAssessmentConcurrencyToken:
                objective.assessmentConcurrencyToken,

              expectedProviderNoteConcurrencyToken:
                providerNotes.providerNoteConcurrencyToken,

              notes:
                providerNotesDraft ||
                null,
            },
          )

        setProviderNotes(
          next,
        )

        setProviderNotesDraft(
          next.notes ??
          '',
        )

        setProviderSaveState(
          'saved',
        )

        setHistoryRevision(
          current =>
            current + 1,
        )
      } catch (error) {
        if (
          responseStatus(
            error,
          ) ===
          409
        ) {
          setProviderSaveState(
            'conflict',
          )

          setPrivateError(
            'Provider Internal Notes changed concurrently. Reload before retrying.',
          )

          return
        }

        if (
          isRestrictedError(
            error,
          )
        ) {
          setProviderNotesAvailable(
            false,
          )

          setProviderNotes(
            null,
          )

          setProviderNotesDraft(
            '',
          )

          return
        }

        setProviderSaveState(
          'error',
        )

        setPrivateError(
          errorMessage(
            error,
            'Provider Internal Notes could not be saved.',
          ),
        )
      }
    }


  useEffect(
    () => {
      if (
        activeTab !==
        'history'
      ) {
        return
      }

      let active =
        true

      const loadHistory =
        async () => {
          setHistoryLoading(
            true,
          )

          setHistoryError(
            null,
          )

          try {
            const shared =
              await getAssessmentExecutionNodeHistory(
                organizationId,
                assessmentId,
                node.assessmentFrameworkNodeId,
              )

            if (!active) {
              return
            }

            setSharedHistory(
              shared,
            )

            if (
              assessorNotesAvailable ===
              true
            ) {
              try {
                const nextAssessorHistory =
                  await getAssessmentObjectiveAssessorNoteHistory(
                    organizationId,
                    assessmentId,
                    node.assessmentFrameworkNodeId,
                  )

                if (active) {
                  setAssessorHistory(
                    nextAssessorHistory,
                  )
                }
              } catch (error) {
                if (
                  isRestrictedError(
                    error,
                  )
                ) {
                  setAssessorNotesAvailable(
                    false,
                  )

                  setAssessorHistory(
                    [],
                  )
                } else {
                  throw error
                }
              }
            } else {
              setAssessorHistory(
                [],
              )
            }

            if (
              providerNotesAvailable ===
              true
            ) {
              try {
                const nextProviderHistory =
                  await getAssessmentObjectiveProviderInternalNoteHistory(
                    organizationId,
                    assessmentId,
                    node.assessmentFrameworkNodeId,
                  )

                if (active) {
                  setProviderHistory(
                    nextProviderHistory,
                  )
                }
              } catch (error) {
                if (
                  isRestrictedError(
                    error,
                  )
                ) {
                  setProviderNotesAvailable(
                    false,
                  )

                  setProviderHistory(
                    [],
                  )
                } else {
                  throw error
                }
              }
            } else {
              setProviderHistory(
                [],
              )
            }
          } catch (error) {
            if (!active) {
              return
            }

            setHistoryError(
              errorMessage(
                error,
                'Objective history could not be loaded.',
              ),
            )
          } finally {
            if (active) {
              setHistoryLoading(
                false,
              )
            }
          }
        }

      void loadHistory()

      return () => {
        active =
          false
      }
    },
    [
      activeTab,
      assessmentId,
      assessorNotesAvailable,
      historyRevision,
      node.assessmentFrameworkNodeId,
      organizationId,
      providerNotesAvailable,
    ],
  )


  const assignedAssessor =
    useMemo(
      () =>
        objective
          ?.assignedAssessorUserId
          ? assessors.find(
              assessor =>
                assessor.userId ===
                objective.assignedAssessorUserId,
            ) ??
            null
          : null,
      [
        assessors,
        objective,
      ],
    )


  const evidencePresentation =
    useMemo(
      () => {
        if (!objective) {
          return 'Not loaded'
        }

        if (
          objective.evidenceRequirementCount ===
          0
        ) {
          return 'No configured evidence requirements'
        }

        const percentage =
          Math.round(
            (
              objective.collectedEvidenceCount /
              objective.evidenceRequirementCount
            ) *
              100,
          )

        return `${objective.collectedEvidenceCount} / ${objective.evidenceRequirementCount} (${percentage}%)`
      },
      [
        objective,
      ],
    )


  const siblings =
    siblingObjectives ??
    []

  const siblingIndex =
    siblings.findIndex(
      sibling =>
        sibling.assessmentFrameworkNodeId ===
        node.assessmentFrameworkNodeId,
    )

  const previousSibling =
    siblingIndex >
      0
      ? siblings[
          siblingIndex -
          1
        ]
      : null

  const nextSibling =
    siblingIndex >=
        0 &&
    siblingIndex <
      siblings.length -
        1
      ? siblings[
          siblingIndex +
          1
        ]
      : null

  const siblingPosition =
    siblingIndex >=
        0 &&
    siblings.length >
        0
      ? `${siblingIndex + 1} of ${siblings.length}`
      : null

  if (
    loading &&
    !objective
  ) {
    return (
      <Paper
        variant="outlined"
        sx={{
          p:
            4,
          minHeight:
            220,
          display:
            'grid',
          placeItems:
            'center',
        }}
      >
        <Stack
          spacing={1.5}
          sx={{
            alignItems:
              'center',
          }}
        >
          <CircularProgress
            size={30}
          />

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Loading {node.code}…
          </Typography>
        </Stack>
      </Paper>
    )
  }


  if (
    loadError ||
    !objective
  ) {
    return (
      <Alert
        severity="error"
        action={
          <Button
            size="small"
            onClick={() => {
              setLoading(
                true,
              )

              setLoadError(
                null,
              )

              void loadShared()
            }}
          >
            Retry
          </Button>
        }
      >
        {loadError ??
          'The Objective workspace is unavailable.'}
      </Alert>
    )
  }


  const currentAssessorMissing =
    Boolean(
      draft.assignedAssessorUserId &&
      !assessors.some(
        assessor =>
          assessor.userId ===
          draft.assignedAssessorUserId,
      ),
    )


  return (
    <Stack
      spacing={2}
      data-testid="governed-assessment-objective-workspace"
    >
      <Paper
        variant="outlined"
        sx={{
          p:
            2.25,
        }}
      >
        <Box
          sx={{
            display:
              'flex',
            flexWrap:
              'wrap',
            gap:
              1.5,
            justifyContent:
              'space-between',
            alignItems:
              'flex-start',
          }}
        >
          <Box
            sx={{
              minWidth:
                0,
              flex:
                '1 1 540px',
            }}
          >
            <Typography
              variant="overline"
              color="text.secondary"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Objective
            </Typography>
             {domainNode ||
             controlNode ? (
               <Typography
                 variant="caption"
                 color="text.secondary"
                 sx={{
                   display:
                     'block',
                   mb:
                     0.5,
                   fontWeight:
                     650,
                 }}
               >
                 {[
                   domainNode?.title,
                   controlNode
                     ? `${controlNode.code} ${controlNode.title}`
                     : null,
                 ]
                   .filter(
                     Boolean,
                   )
                   .join(
                     ' / ',
                   )}
               </Typography>
             ) : null}

            <Typography
              variant="h5"
              sx={{
                fontWeight:
                  780,
                lineHeight:
                  1.18,
              }}
            >
              {objective.objectiveId}
            </Typography>

            <Typography
              variant="body1"
              sx={{
                mt:
                  0.85,
                maxWidth:
                  980,
                whiteSpace:
                  'pre-wrap',
              }}
            >
              {objective.objectiveStatement ||
                objective.objectiveTitle}
            </Typography>
          </Box>

          <Box
            sx={{
              display:
                'flex',
              gap:
                0.75,
              flexWrap:
                'wrap',
              justifyContent:
                'flex-end',
            }}
          >
            <Chip
              size="small"
              label={`Workflow: ${formatState(
                objective.workflowStatus,
              )}`}
            />

            <Chip
              size="small"
              label={`Trend: ${formatState(
                objective.trendingDetermination,
              )}`}
            />

            <Chip
              size="small"
              label={`Final: ${formatState(
                objective.finalDetermination,
              )}`}
            />

            <Chip
              size="small"
              variant="outlined"
              label={
                saveState ===
                'saving'
                  ? 'Saving…'
                  : saveState ===
                    'saved'
                  ? 'Saved'
                  : saveState ===
                    'conflict'
                  ? 'Conflict'
                  : saveState ===
                    'error'
                  ? 'Save failed'
                  : sharedDirty
                  ? 'Unsaved changes'
                  : 'Up to date'
              }
            />
          </Box>
        </Box>
      </Paper>


      {saveState ===
      'conflict' ? (
        <Alert
          severity="warning"
          action={
            <Button
              size="small"
              onClick={() =>
                void loadShared()
              }
            >
              Reload Server Version
            </Button>
          }
        >
          {saveError}
        </Alert>
      ) : saveState ===
          'error' &&
        saveError ? (
        <Alert
          severity="error"
        >
          {saveError}
        </Alert>
      ) : null}


      <Paper
        variant="outlined"
        sx={{
          px:
            1,
        }}
      >
        <Tabs
          value={activeTab}
          onChange={(
            _event,
            value,
          ) =>
            setActiveTab(
              value as
                AssessmentObjectiveContentTab,
            )
          }
          variant="scrollable"
          scrollButtons="auto"
          aria-label="Objective content sections"
        >
          {assessmentObjectiveContentTabs.map(
            tab => (
              <Tab
                key={tab.id}
                value={tab.id}
                label={tab.label}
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
            xl:
              'minmax(0, 1fr) 290px',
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
          'content' ? (
            <>
              <Paper
                variant="outlined"
                sx={{
                  p:
                    2.25,
                }}
              >
                <Typography
                  variant="subtitle1"
                  sx={{
                    fontWeight:
                      750,
                    mb:
                      1.5,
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
                        'minmax(0, 1fr)',
                      md:
                        'repeat(2, minmax(0, 1fr))',
                    },
                    gap:
                      1.5,
                  }}
                >
                  <SummaryTile
                    label="Objective ID"
                    value={
                      objective.objectiveId
                    }
                  />

                  <SummaryTile
                    label="Control"
                    value={
                      [
                        objective.controlId,
                        objective.controlTitle,
                      ]
                        .filter(
                          Boolean,
                        )
                        .join(
                          ' — ',
                        ) ||
                      'Not provided'
                    }
                  />

                  <SummaryTile
                    label="Framework Source"
                    value={
                      objective.frameworkSource ||
                      'Not provided'
                    }
                  />

                  <SummaryTile
                    label="Framework Version"
                    value={
                      [
                        objective.frameworkLevel,
                        objective.frameworkVersion,
                      ]
                        .filter(
                          Boolean,
                        )
                        .join(
                          ' · ',
                        ) ||
                      'Not provided'
                    }
                  />
                </Box>

                {objective.controlStatement ? (
                  <Box
                    sx={{
                      mt:
                        2,
                    }}
                  >
                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{
                        fontWeight:
                          700,
                      }}
                    >
                      Control Statement
                    </Typography>

                    <Typography
                      variant="body2"
                      sx={{
                        mt:
                          0.45,
                        whiteSpace:
                          'pre-wrap',
                      }}
                    >
                      {objective.controlStatement}
                    </Typography>
                  </Box>
                ) : null}

                {objective.assessmentProcedureGuidance ? (
                  <Box
                    sx={{
                      mt:
                        2,
                    }}
                  >
                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{
                        fontWeight:
                          700,
                      }}
                    >
                      Assessment Procedure / Guidance
                    </Typography>

                    <Typography
                      variant="body2"
                      sx={{
                        mt:
                          0.45,
                        whiteSpace:
                          'pre-wrap',
                      }}
                    >
                      {objective.assessmentProcedureGuidance}
                    </Typography>
                  </Box>
                ) : null}
              </Paper>


              <Paper
                variant="outlined"
                sx={{
                  p:
                    2.25,
                }}
              >
                <Typography
                  variant="subtitle1"
                  sx={{
                    fontWeight:
                      750,
                    mb:
                      1.5,
                  }}
                >
                  Assessment Execution
                </Typography>

                <Box
                  sx={{
                    display:
                      'grid',
                    gridTemplateColumns: {
                      xs:
                        'minmax(0, 1fr)',
                      md:
                        'repeat(2, minmax(0, 1fr))',
                    },
                    gap:
                      1.5,
                  }}
                >
                  <SummaryTile
                    label="Workflow Status"
                    value={formatState(
                      objective.workflowStatus,
                    )}
                  />

                  <SummaryTile
                    label="Evaluation State"
                    value={formatState(
                      objective.evaluationState,
                    )}
                  />

                  <Autocomplete
                        multiple
                        freeSolo
                        options={
                          objective.assessmentMethods
                        }
                        value={
                          normalizeMethods(
                            draft.assessmentMethodsText,
                          )
                        }
                        onChange={(
                          _,
                          values,
                        ) =>
                          changeDraft({
                            assessmentMethodsText:
                              values.join(
                                '\n',
                              ),
                          })
                        }
                        renderInput={
                          parameters => (
                            <TextField
                              {...parameters}
                              fullWidth
                              label="Assessment Methods"
                              helperText="Add the framework-appropriate methods used for this Objective. Up to 12 methods; each method may contain up to 100 characters."
                            />
                          )
                        }
                      />

                  <TextField
                    select
                    fullWidth
                    label="Trending Determination"
                    value={
                      draft.trendingDetermination
                    }
                    onChange={
                      event =>
                        changeDraft({
                          trendingDetermination:
                            event.target.value,
                        })
                    }
                  >
                    <MenuItem
                      value=""
                    >
                      Not set
                    </MenuItem>

                    <MenuItem
                      value="NeedsEvidence"
                    >
                      Needs Evidence
                    </MenuItem>

                    <MenuItem
                      value="TrendingMet"
                    >
                      Trending Met
                    </MenuItem>

                    <MenuItem
                      value="TrendingNotMet"
                    >
                      Trending Not Met
                    </MenuItem>
                  </TextField>

                  <TextField
                    select
                    fullWidth
                    label="Assigned Assessor"
                    value={
                      draft.assignedAssessorUserId
                    }
                    disabled={
                      Boolean(
                        assessorDirectoryError,
                      )
                    }
                    onChange={
                      event =>
                        changeDraft({
                          assignedAssessorUserId:
                            event.target.value,
                        })
                    }
                    helperText={
                      assessorDirectoryError ??
                      'Only active Assessment assessor assignments are available.'
                    }
                  >
                    <MenuItem
                      value=""
                    >
                      Unassigned
                    </MenuItem>

                    {currentAssessorMissing ? (
                      <MenuItem
                        value={
                          draft.assignedAssessorUserId
                        }
                      >
                        Current assigned assessor
                      </MenuItem>
                    ) : null}

                    {assessors.map(
                      assessor => (
                        <MenuItem
                          key={
                            assessor.assignmentId
                          }
                          value={
                            assessor.userId
                          }
                        >
                          {assessor.displayName}
                          {assessor.isLead
                            ? ' — Lead'
                            : ''}
                        </MenuItem>
                      ),
                    )}
                  </TextField>

                  <TextField
                    fullWidth
                    type="date"
                    label="Due Date"
                    value={
                      draft.dueDate
                    }
                    onChange={
                      event =>
                        changeDraft({
                          dueDate:
                            event.target.value,
                        })
                    }
                    slotProps={{
                      inputLabel: {
                        shrink:
                          true,
                      },
                    }}
                  />
                </Box>

                <Box
                  sx={{
                    mt:
                      1.5,
                  }}
                >
                  <SummaryTile
                    label="Final Determination"
                    value={`${formatState(
                      objective.finalDetermination,
                    )} — read-only here; governed by the Assessment determination workflow`}
                  />
                </Box>
              </Paper>


              <Paper
                variant="outlined"
                sx={{
                  p:
                    2.25,
                }}
              >
                <Typography
                  variant="subtitle1"
                  sx={{
                    fontWeight:
                      750,
                    mb:
                      1.25,
                  }}
                >
                  Implementation Statement
                </Typography>

                <TextField
                  fullWidth
                  multiline
                  minRows={7}
                  value={
                    draft.implementationStatement
                  }
                  onChange={
                    event =>
                      changeDraft({
                        implementationStatement:
                          event.target.value,
                      })
                  }
                  placeholder="Document the implementation or assessment-specific narrative for this Objective."
                />
              </Paper>
            </>
          ) : null}


          {activeTab ===
          'evidence' ? (
            <CanonicalHandoff
              title="Evidence"
              description="Evidence remains governed by the canonical Assessment Evidence and Artifact system. This Objective surface reports authoritative execution coverage without creating duplicate evidence records."
              countLabel={
                objective.evidenceRequirementCount ===
                0
                  ? 'No configured evidence requirements'
                  : `${objective.collectedEvidenceCount} of ${objective.evidenceRequirementCount} collected`
              }
              actionLabel="Open Assessment Evidence"
              onOpen={() =>
                setSection(
                  'evidence',
                )
              }
            />
          ) : null}


          {activeTab ===
          'documentation' ? (
            <CanonicalHandoff
              title="Documentation"
              description="Documents remain canonical governed Documents. Open the Assessment Documents workspace to view, version, approve, and manage authorized Objective or Requirement relationships without creating assessment-specific copies."
              countLabel="Canonical Documents"
              actionLabel="Open Assessment Documents"
              onOpen={() =>
                setSection(
                  'documents',
                )
              }
            />
          ) : null}


          {activeTab ===
          'notes' ? (
            <>
              <Paper
                variant="outlined"
                sx={{
                  p:
                    2.25,
                }}
              >
                <Typography
                  variant="subtitle1"
                  sx={{
                    fontWeight:
                      750,
                  }}
                >
                  Organization Facing Notes
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{
                    mt:
                      0.45,
                    mb:
                      1.5,
                  }}
                >
                  Shared Objective notes governed in the target Organization assessment record.
                </Typography>

                <TextField
                  fullWidth
                  multiline
                  minRows={6}
                  value={
                    draft.organizationFacingNotes
                  }
                  onChange={
                    event =>
                      changeDraft({
                        organizationFacingNotes:
                          event.target.value,
                      })
                  }
                />
              </Paper>


              {privateError ? (
                <Alert
                  severity="error"
                >
                  {privateError}
                </Alert>
              ) : null}


              {assessorNotesAvailable ===
              true &&
              assessorNotes ? (
                <Paper
                  variant="outlined"
                  sx={{
                    p:
                      2.25,
                  }}
                >
                  <Box
                    sx={{
                      display:
                        'flex',
                      gap:
                        1,
                      flexWrap:
                        'wrap',
                      justifyContent:
                        'space-between',
                      alignItems:
                        'center',
                      mb:
                        1.5,
                    }}
                  >
                    <Box>
                      <Typography
                        variant="subtitle1"
                        sx={{
                          fontWeight:
                            750,
                        }}
                      >
                        Assessor Notes
                      </Typography>

                      <Typography
                        variant="body2"
                        color="text.secondary"
                        sx={{
                          mt:
                            0.35,
                        }}
                      >
                        Restricted to authorized active Assessment assessors.
                      </Typography>
                    </Box>

                    <Chip
                      size="small"
                      variant="outlined"
                      label={
                        assessorSaveState ===
                        'saving'
                          ? 'Saving…'
                          : assessorSaveState ===
                            'saved'
                          ? 'Saved'
                          : assessorSaveState ===
                            'conflict'
                          ? 'Conflict'
                          : 'Restricted'
                      }
                    />
                  </Box>

                  <TextField
                    fullWidth
                    multiline
                    minRows={6}
                    value={
                      assessorNotesDraft
                    }
                    onChange={
                      event => {
                        setAssessorNotesDraft(
                          event.target.value,
                        )

                        setAssessorSaveState(
                          current =>
                            current ===
                            'conflict'
                              ? 'conflict'
                              : 'idle',
                        )
                      }
                    }
                  />

                  <Box
                    sx={{
                      display:
                        'flex',
                      justifyContent:
                        'flex-end',
                      mt:
                        1.5,
                    }}
                  >
                    <Button
                      variant="contained"
                      disabled={
                        sharedDirty ||
                        saveState ===
                          'saving' ||
                        assessorSaveState ===
                          'saving'
                      }
                      onClick={() =>
                        void saveAssessorNotes()
                      }
                    >
                      Save Assessor Notes
                    </Button>
                  </Box>
                </Paper>
              ) : null}


              {providerNotesAvailable ===
              true &&
              providerNotes ? (
                <Paper
                  variant="outlined"
                  sx={{
                    p:
                      2.25,
                  }}
                >
                  <Box
                    sx={{
                      display:
                        'flex',
                      gap:
                        1,
                      flexWrap:
                        'wrap',
                      justifyContent:
                        'space-between',
                      alignItems:
                        'center',
                      mb:
                        1.5,
                    }}
                  >
                    <Box>
                      <Typography
                        variant="subtitle1"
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
                        sx={{
                          mt:
                            0.35,
                        }}
                      >
                        Provider-private content stored in the authorized Provider actor tenant boundary.
                      </Typography>
                    </Box>

                    <Chip
                      size="small"
                      variant="outlined"
                      label={
                        providerSaveState ===
                        'saving'
                          ? 'Saving…'
                          : providerSaveState ===
                            'saved'
                          ? 'Saved'
                          : providerSaveState ===
                            'conflict'
                          ? 'Conflict'
                          : 'Provider private'
                      }
                    />
                  </Box>

                  <TextField
                    fullWidth
                    multiline
                    minRows={6}
                    value={
                      providerNotesDraft
                    }
                    onChange={
                      event => {
                        setProviderNotesDraft(
                          event.target.value,
                        )

                        setProviderSaveState(
                          current =>
                            current ===
                            'conflict'
                              ? 'conflict'
                              : 'idle',
                        )
                      }
                    }
                  />

                  <Box
                    sx={{
                      display:
                        'flex',
                      justifyContent:
                        'flex-end',
                      mt:
                        1.5,
                    }}
                  >
                    <Button
                      variant="contained"
                      disabled={
                        sharedDirty ||
                        saveState ===
                          'saving' ||
                        providerSaveState ===
                          'saving'
                      }
                      onClick={() =>
                        void saveProviderNotes()
                      }
                    >
                      Save Provider Internal Notes
                    </Button>
                  </Box>
                </Paper>
              ) : null}


              {assessorNotesAvailable ===
                null ||
              providerNotesAvailable ===
                null ? (
                <Box
                  sx={{
                    display:
                      'flex',
                    gap:
                      1,
                    alignItems:
                      'center',
                  }}
                >
                  <CircularProgress
                    size={18}
                  />

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Checking authorized private note surfaces…
                  </Typography>
                </Box>
              ) : null}
            </>
          ) : null}


          {activeTab ===
          'findings' ? (
            <CanonicalHandoff
              title="Findings"
              description="Findings remain canonical governed records. This Objective reports the authoritative linked count and hands off to the Assessment Findings / POA&M workspace for lifecycle management."
              countLabel={`${objective.findingCount} linked finding${
                objective.findingCount ===
                1
                  ? ''
                  : 's'
              }`}
              actionLabel="Open Assessment Findings"
              onOpen={() =>
                setSection(
                  'findings',
                )
              }
            />
          ) : null}


          {activeTab ===
          'tasks' ? (
            <CanonicalHandoff
              title="Tasks"
              description="Operational work remains owned by Arty's canonical work-management system. This Objective reports its authoritative linked work-item count and opens the canonical Assessment Tasks workspace for lifecycle management."
              countLabel={`${objective.workItemCount} linked work item${
                objective.workItemCount ===
                1
                  ? ''
                  : 's'
              }`}
              actionLabel="Open Assessment Tasks"
              onOpen={() =>
                setSection(
                  'tasks',
                )
              }
            />
          ) : null}


          {activeTab ===
          'history' ? (
            <Stack
              spacing={2}
            >
              {historyError ? (
                <Alert
                  severity="error"
                >
                  {historyError}
                </Alert>
              ) : null}

              {historyLoading ? (
                <Paper
                  variant="outlined"
                  sx={{
                    p:
                      3,
                    display:
                      'grid',
                    placeItems:
                      'center',
                  }}
                >
                  <CircularProgress
                    size={26}
                  />
                </Paper>
              ) : (
                <>
                  <Box>
                    <Typography
                      variant="subtitle1"
                      sx={{
                        fontWeight:
                          750,
                        mb:
                          1,
                      }}
                    >
                      Objective History
                    </Typography>

                    <Stack
                      spacing={1}
                    >
                      {sharedHistory.length >
                      0 ? (
                        sharedHistory.map(
                          entry => (
                            <HistoryRevision
                              key={
                                entry.id
                              }
                              title={formatState(
                                entry.action,
                              )}
                              actor={
                                entry.actorUserId ??
                                entry.userId
                              }
                              occurredAt={
                                entry.createdAtUtc
                              }
                            />
                          ),
                        )
                      ) : (
                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          No Objective execution history has been recorded.
                        </Typography>
                      )}
                    </Stack>
                  </Box>


                  {assessorNotesAvailable ===
                  true ? (
                    <Box>
                      <Typography
                        variant="subtitle1"
                        sx={{
                          fontWeight:
                            750,
                          mb:
                            1,
                        }}
                      >
                        Assessor Note History
                      </Typography>

                      <Stack
                        spacing={1}
                      >
                        {assessorHistory.length >
                        0 ? (
                          assessorHistory.map(
                            revision => (
                              <HistoryRevision
                                key={
                                  revision.revisionId
                                }
                                title="Assessor Notes"
                                actor={
                                  revision.actorUserId
                                }
                                occurredAt={
                                  revision.createdAtUtc
                                }
                                detail={
                                  revision.notes
                                }
                              />
                            ),
                          )
                        ) : (
                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            No Assessor Note revisions have been recorded.
                          </Typography>
                        )}
                      </Stack>
                    </Box>
                  ) : null}


                  {providerNotesAvailable ===
                  true ? (
                    <Box>
                      <Typography
                        variant="subtitle1"
                        sx={{
                          fontWeight:
                            750,
                          mb:
                            1,
                        }}
                      >
                        Provider Internal Note History
                      </Typography>

                      <Stack
                        spacing={1}
                      >
                        {providerHistory.length >
                        0 ? (
                          providerHistory.map(
                            revision => (
                              <HistoryRevision
                                key={
                                  revision.revisionId
                                }
                                title="Provider Internal Notes"
                                actor={
                                  revision.actorUserId
                                }
                                occurredAt={
                                  revision.createdAtUtc
                                }
                                detail={
                                  revision.notes
                                }
                              />
                            ),
                          )
                        ) : (
                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            No Provider Internal Note revisions have been recorded.
                          </Typography>
                        )}
                      </Stack>
                    </Box>
                  ) : null}
                </>
              )}
            </Stack>
          ) : null}
        </Stack>


        <Paper
          variant="outlined"
          sx={{
            p:
              2,
            position: {
              xl:
                'sticky',
            },
            top: {
              xl:
                16,
            },
          }}
        >
          <Typography
            variant="subtitle1"
            sx={{
              fontWeight:
                750,
              mb:
                0.75,
            }}
          >
            Objective Context
          </Typography>
           {onSelectObjective &&
           siblings.length >
             0 ? (
             <Box
               sx={{
                 mb:
                   1.5,
                 pb:
                   1.5,
                 borderBottom:
                   '1px solid',
                 borderColor:
                   'divider',
               }}
             >
               <Stack
                 direction="row"
                 spacing={0.75}
               >
                 <Button
                   size="small"
                   variant="outlined"
                   disabled={
                     !previousSibling
                   }
                   onClick={() => {
                     if (
                       previousSibling
                     ) {
                       onSelectObjective(
                         previousSibling,
                       )
                     }
                   }}
                   sx={{
                     flex:
                       1,
                     textTransform:
                       'none',
                   }}
                 >
                   Previous
                 </Button>

                 <Button
                   size="small"
                   variant="outlined"
                   disabled={
                     !nextSibling
                   }
                   onClick={() => {
                     if (
                       nextSibling
                     ) {
                       onSelectObjective(
                         nextSibling,
                       )
                     }
                   }}
                   sx={{
                     flex:
                       1,
                     textTransform:
                       'none',
                   }}
                 >
                   Next
                 </Button>
               </Stack>

               {siblingPosition ? (
                 <Typography
                   variant="caption"
                   color="text.secondary"
                   sx={{
                     display:
                       'block',
                     mt:
                       0.75,
                     textAlign:
                       'center',
                   }}
                 >
                   Objective {siblingPosition}
                 </Typography>
               ) : null}
             </Box>
           ) : null}

          <MetadataRow
            label="Workflow"
            value={formatState(
              objective.workflowStatus,
            )}
          />

          <MetadataRow
            label="Evaluation"
            value={formatState(
              objective.evaluationState,
            )}
          />

          <MetadataRow
            label="Trending"
            value={formatState(
              objective.trendingDetermination,
            )}
          />

          <MetadataRow
            label="Final"
            value={formatState(
              objective.finalDetermination,
            )}
          />

          <MetadataRow
            label="Evidence"
            value={
              evidencePresentation
            }
          />

          <MetadataRow
            label="Assessor"
            value={
              assignedAssessor
                ?.displayName ??
              objective.assignedAssessorUserId ??
              'Unassigned'
            }
          />

          <MetadataRow
            label="Due Date"
            value={
              objective.dueDateUtc
                ? new Date(
                    objective.dueDateUtc,
                  ).toLocaleDateString()
                : 'Not set'
            }
          />

          <MetadataRow
            label="Findings"
            value={String(
              objective.findingCount,
            )}
          />

          <MetadataRow
            label="Tasks"
            value={String(
              objective.workItemCount,
            )}
          />

          <MetadataRow
            label="Last Updated"
            value={formatDateTime(
              objective.updatedAtUtc,
            )}
          />

          <MetadataRow
            label="Updated By"
            value={
              objective.updatedByUserId ??
              'Not recorded'
            }
          />
        </Paper>
      </Box>
    </Stack>
  )
}