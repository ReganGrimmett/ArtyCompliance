import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react'

import {
  useNavigate,
} from 'react-router-dom'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import GovernedRichTextEditor
  from '../../../../components/richtext/GovernedRichTextEditor'

import GovernedRichTextViewer
  from '../../../../components/richtext/GovernedRichTextViewer'

import {
  createGovernedRichTextReferenceContext,
} from '../../../../components/richtext/GovernedRichTextReferenceContext'

import {
  openGovernedRichTextReferenceTarget,
} from '../../../../components/richtext/GovernedRichTextReferenceNavigation'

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
  updateOrganizationArtifact,
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactDetail,
  OrganizationArtifactRichTextDocument,
  OrganizationArtifactRichTextInput,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  organizationId: string
  detail:
    OrganizationArtifactDetail
  canManage: boolean
  onSaved: (
    detail:
      OrganizationArtifactDetail,
  ) =>
    void |
    Promise<void>
}

type AutosaveState =
  | 'saved'
  | 'saving'
  | 'syncing'
  | 'offline'
  | 'error'
  | 'conflict'

function fingerprint(
  value:
    OrganizationArtifactRichTextDocument | null,
) {
  return value
    ? `${value.schemaVersion}:${value.contentJson}`
    : ''
}

function bundleFingerprint(
  value:
    OrganizationArtifactRichTextInput,
) {
  return [
    fingerprint(
      value.description,
    ),
    fingerprint(
      value.collectionInstructions,
    ),
    fingerprint(
      value.reviewerGuidance,
    ),
  ].join(
    '|',
  )
}

function normalizeBundle(
  detail:
    OrganizationArtifactDetail,
): OrganizationArtifactRichTextInput {
  return {
    description:
      detail.richText
        ?.description ??
      null,

    collectionInstructions:
      detail.richText
        ?.collectionInstructions ??
      null,

    reviewerGuidance:
      detail.richText
        ?.reviewerGuidance ??
      null,
  }
}

function responseStatus(
  caught: unknown,
) {
  if (
    !caught ||
    typeof caught !==
      'object' ||
    !('response' in caught)
  ) {
    return null
  }

  const response =
    (
      caught as {
        response?: {
          status?: number
        }
      }
    ).response

  return response
    ?.status ??
    null
}

function responseMessage(
  caught: unknown,
) {
  if (
    caught &&
    typeof caught ===
      'object' &&
    'response' in caught
  ) {
    const response =
      (
        caught as {
          response?: {
            data?: {
              error?: string
              detail?: string
              title?: string
            }
          }
        }
      ).response

    const message =
      response?.data?.error ??
      response?.data?.detail ??
      response?.data?.title

    if (
      typeof message ===
        'string' &&
      message.trim()
    ) {
      return message
    }
  }

  return caught instanceof Error
    ? caught.message
    : 'Unable to autosave Artifact narrative content.'
}

function autosaveLabel(
  state:
    AutosaveState,
) {
  switch (state) {
    case 'saving':
      return 'Saving…'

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

function autosaveColor(
  state:
    AutosaveState,
):
  | 'default'
  | 'success'
  | 'warning'
  | 'error'
  | 'info' {
  switch (state) {
    case 'saved':
      return 'success'

    case 'offline':
      return 'info'

    case 'conflict':
      return 'warning'

    case 'error':
      return 'error'

    default:
      return 'default'
  }
}

type SaveLatestOptions = {
  suppressUi?: boolean
}

function isRichTextDocument(
  value: unknown,
): value is
  OrganizationArtifactRichTextDocument | null {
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

function isArtifactNarrativeBundle(
  value: unknown,
): value is
  OrganizationArtifactRichTextInput {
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
    isRichTextDocument(
      candidate.description,
    ) &&
    isRichTextDocument(
      candidate.collectionInstructions,
    ) &&
    isRichTextDocument(
      candidate.reviewerGuidance,
    )
  )
}

export default function ArtifactDetailsRichTextWorkspace(
  props: Props,
) {
  const {
    organizationId,
    detail,
    canManage,
    onSaved,
  } =
    props

  const navigate =
    useNavigate()

  const referenceContext =
    useMemo(
      () =>
        createGovernedRichTextReferenceContext({
          organizationId:
            organizationId,
          currentAssessmentId:
            null,
          onOpenTarget:
            target =>
              openGovernedRichTextReferenceTarget(
                navigate,
                organizationId,
                target,
                null,
              ),
        }),
      [
        navigate,
        organizationId,
      ],
    )

  const artifact =
    detail.artifact

  const recoveryIdentity =
    useMemo(
      () => ({
        organizationId,
        resourceType:
          'ArtifactNarrative',
        resourceId:
          artifact.artifactId,
        assessmentId:
          null,
      }),
      [
        artifact.artifactId,
        organizationId,
      ],
    )

  const initialBundle =
    normalizeBundle(
      detail,
    )

  const [
    persisted,
    setPersisted,
  ] =
    useState<
      OrganizationArtifactRichTextInput
    >(
      initialBundle,
    )

  const persistedRef =
    useRef<
      OrganizationArtifactRichTextInput
    >(
      initialBundle,
    )

  const [
    description,
    setDescription,
  ] =
    useState<
      OrganizationArtifactRichTextDocument | null
    >(
      initialBundle.description,
    )

  const descriptionRef =
    useRef<
      OrganizationArtifactRichTextDocument | null
    >(
      initialBundle.description,
    )

  const [
    collectionInstructions,
    setCollectionInstructions,
  ] =
    useState<
      OrganizationArtifactRichTextDocument | null
    >(
      initialBundle.collectionInstructions,
    )

  const collectionInstructionsRef =
    useRef<
      OrganizationArtifactRichTextDocument | null
    >(
      initialBundle.collectionInstructions,
    )

  const [
    reviewerGuidance,
    setReviewerGuidance,
  ] =
    useState<
      OrganizationArtifactRichTextDocument | null
    >(
      initialBundle.reviewerGuidance,
    )

  const reviewerGuidanceRef =
    useRef<
      OrganizationArtifactRichTextDocument | null
    >(
      initialBundle.reviewerGuidance,
    )

  const detailRef =
    useRef<
      OrganizationArtifactDetail
    >(
      detail,
    )

  const saveInFlightRef =
    useRef(
      false,
    )

  const [
    saveState,
    setSaveState,
  ] =
    useState<
      AutosaveState
    >(
      'saved',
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
    retryRevision,
    setRetryRevision,
  ] =
    useState(
      0,
    )

  const [
    recoveryConflict,
    setRecoveryConflict,
  ] =
    useState<
      GovernedRichTextDraftRecoveryResult<
        OrganizationArtifactRichTextInput
      > |
      null
    >(
      null,
    )

  const [
    recoveryRestored,
    setRecoveryRestored,
  ] =
    useState(
      false,
    )

  const recoveryInitializedRef =
    useRef(
      false,
    )

  const componentMountedRef =
    useRef(
      false,
    )

  const saveLatestRef =
    useRef<
      (
        (
          options?:
            SaveLatestOptions,
        ) =>
          Promise<void>
      ) |
      null
    >(
      null,
    )

  const lease =
    useGovernedRichTextEditLease({
      organizationId:
        organizationId,
      resourceType:
        'ArtifactNarrative',
      resourceId:
        artifact.artifactId,
      assessmentId:
        null,
      enabled:
        canManage,
    })
  const artifactLeaseToken =
    lease.lease
      ?.leaseToken ??
    null

  const artifactLeaseClientInstanceId =
    lease.clientInstanceId

  const artifactLeaseCanEdit =
    lease.canEdit

  const artifactLeaseState =
    lease.state

  const wasOfflineRef =
    useRef(
      artifactLeaseState ===
        'offline',
    )

  useEffect(
    () => {
      detailRef.current =
        detail
    },
    [
      detail,
    ],
  )

  useEffect(
    () => {
      componentMountedRef.current =
        true

      return () => {
        componentMountedRef.current =
          false
      }
    },
    [],
  )

  const applyDraftBundle =
    useCallback(
      (
        next:
          OrganizationArtifactRichTextInput,
      ) => {
        descriptionRef.current =
          next.description

        collectionInstructionsRef.current =
          next.collectionInstructions

        reviewerGuidanceRef.current =
          next.reviewerGuidance

        setDescription(
          next.description,
        )

        setCollectionInstructions(
          next.collectionInstructions,
        )

        setReviewerGuidance(
          next.reviewerGuidance,
        )
      },
      [],
    )

  const persistRecoverySnapshot =
    useCallback(
      () => {
        const currentDraft:
          OrganizationArtifactRichTextInput = {
            description:
              descriptionRef.current,

            collectionInstructions:
              collectionInstructionsRef.current,

            reviewerGuidance:
              reviewerGuidanceRef.current,
          }

        return writeGovernedRichTextDraftRecovery(
          recoveryIdentity,
          bundleFingerprint(
            persistedRef.current,
          ),
          bundleFingerprint(
            currentDraft,
          ),
          currentDraft,
        )
      },
      [
        recoveryIdentity,
      ],
    )

  useEffect(
    () => {
      if (
        recoveryInitializedRef.current
      ) {
        return
      }

      recoveryInitializedRef.current =
        true

      const timer =
        window.setTimeout(
          () => {
            const currentPersistedFingerprint =
              bundleFingerprint(
                persistedRef.current,
              )

            const recovered =
              readGovernedRichTextDraftRecovery<
                OrganizationArtifactRichTextInput
              >(
                recoveryIdentity,
                currentPersistedFingerprint,
              )

            if (!recovered) {
              return
            }

            if (
              !isArtifactNarrativeBundle(
                recovered.draft,
              )
            ) {
              clearGovernedRichTextDraftRecovery(
                recoveryIdentity,
              )

              return
            }

            if (
              recovered.kind ===
                'conflict'
            ) {
              setRecoveryConflict(
                recovered,
              )

              return
            }

            applyDraftBundle(
              recovered.draft,
            )

            setRecoveryRestored(
              true,
            )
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
      applyDraftBundle,
      recoveryIdentity,
    ],
  )

  const draft =
    useMemo(
      () => ({
        description,
        collectionInstructions,
        reviewerGuidance,
      }),
      [
        collectionInstructions,
        description,
        reviewerGuidance,
      ],
    )

  const persistedFingerprint =
    useMemo(
      () =>
        bundleFingerprint(
          persisted,
        ),
      [
        persisted,
      ],
    )

  const draftFingerprint =
    useMemo(
      () =>
        bundleFingerprint(
          draft,
        ),
      [
        draft,
      ],
    )

  const dirty =
    draftFingerprint !==
    persistedFingerprint

  const effectiveSaveState:
    AutosaveState =
      lease.state ===
        'offline'
        ? 'offline'
        : lease.state ===
              'acquiring' &&
            dirty
          ? 'syncing'
          : dirty &&
              lease.state ===
                'owned' &&
              saveState ===
                'saved'
            ? 'saving'
            : saveState

  const saveLatest =
    useCallback(
      async (
        options:
          SaveLatestOptions = {},
      ) => {
        const suppressUi =
          options.suppressUi ??
          false

        /*
         * Always secure the latest draft locally before any
         * network/lease decision. A failed or unavailable server
         * save must never be the only copy of user changes.
         */
        persistRecoverySnapshot()

        if (
          !canManage ||
          !artifactLeaseCanEdit ||
          artifactLeaseState ===
            'offline' ||
          !artifactLeaseToken ||
          saveInFlightRef.current
        ) {
          return
        }

        const nextBundle:
          OrganizationArtifactRichTextInput = {
            description:
              descriptionRef.current,

            collectionInstructions:
              collectionInstructionsRef.current,

            reviewerGuidance:
              reviewerGuidanceRef.current,
          }

        const nextFingerprint =
          bundleFingerprint(
            nextBundle,
          )

        if (
          nextFingerprint ===
            bundleFingerprint(
              persistedRef.current,
            )
        ) {
          clearGovernedRichTextDraftRecovery(
            recoveryIdentity,
          )

          if (
            componentMountedRef.current
          ) {
            setPersisted(
              persistedRef.current,
            )

            setSaveState(
              'saved',
            )
          }

          return
        }

        const currentDetail =
          detailRef.current

        saveInFlightRef.current =
          true

        if (
          componentMountedRef.current &&
          !suppressUi
        ) {
          setSaveError(
            null,
          )

          setSaveState(
            'saving',
          )
        }

        try {
          const result =
            await updateOrganizationArtifact(
              organizationId,
              currentDetail
                .artifact
                .artifactId,
              {
                name:
                  currentDetail
                    .artifact
                    .name,

                description:
                  currentDetail
                    .artifact
                    .description,

                artifactType:
                  currentDetail
                    .artifact
                    .artifactType,

                collectionMethod:
                  currentDetail
                    .artifact
                    .collectionMethod ===
                    'Automatic'
                    ? 'Automatic'
                    : 'Manual',

                sourceType:
                  currentDetail
                    .artifact
                    .sourceType,

                sourceSystem:
                  currentDetail
                    .artifact
                    .sourceSystem,

                configuration:
                  currentDetail
                    .configuration
                    ? {
                        expectedFileNamePattern:
                          currentDetail
                            .configuration
                            .expectedFileNamePattern,

                        expectedFileExtensions:
                          currentDetail
                            .configuration
                            .expectedFileExtensions,

                        collectionInstructions:
                          currentDetail
                            .configuration
                            .collectionInstructions,

                        reviewerGuidance:
                          currentDetail
                            .configuration
                            .reviewerGuidance,
                      }
                    : null,

                expectedConcurrencyToken:
                  currentDetail
                    .artifact
                    .concurrencyToken,

                richText:
                  nextBundle,

                editLeaseToken:
                  artifactLeaseToken,

                editLeaseClientInstanceId:
                  artifactLeaseClientInstanceId,
              },
            )

          detailRef.current =
            result

          const canonical =
            normalizeBundle(
              result,
            )

          persistedRef.current =
            canonical

          const currentDraft:
            OrganizationArtifactRichTextInput = {
              description:
                descriptionRef.current,

              collectionInstructions:
                collectionInstructionsRef.current,

              reviewerGuidance:
                reviewerGuidanceRef.current,
            }

          const currentDraftMatchesSavedAttempt =
            bundleFingerprint(
              currentDraft,
            ) ===
            nextFingerprint

          /*
           * A successful request only persisted nextBundle. If the
           * user typed again while that request was in flight, the
           * newer draft must immediately remain recoverable against
           * the newly returned canonical server base.
           */
          if (
            currentDraftMatchesSavedAttempt
          ) {
            clearGovernedRichTextDraftRecovery(
              recoveryIdentity,
            )
          } else {
            persistRecoverySnapshot()
          }

          if (
            componentMountedRef.current
          ) {
            setPersisted(
              canonical,
            )

            if (
              currentDraftMatchesSavedAttempt
            ) {
              applyDraftBundle(
                canonical,
              )
            }

            setSaveError(
              null,
            )

            setSaveState(
              'saved',
            )

            setRecoveryRestored(
              false,
            )

            setRecoveryConflict(
              null,
            )

            await onSaved(
              result,
            )
          }
        } catch (
          caught
        ) {
          /*
           * Recovery remains intact on every failure.
           */
          persistRecoverySnapshot()

          if (
            componentMountedRef.current &&
            !suppressUi
          ) {
            setSaveError(
              responseMessage(
                caught,
              ),
            )

            setSaveState(
              responseStatus(
                caught,
              ) ===
                409
                ? 'conflict'
                : 'error',
            )
          }
        } finally {
          saveInFlightRef.current =
            false
        }
      },
      [
        applyDraftBundle,
        artifactLeaseCanEdit,
        artifactLeaseClientInstanceId,
        artifactLeaseState,
        artifactLeaseToken,
        canManage,
        onSaved,
        organizationId,
        persistRecoverySnapshot,
        recoveryIdentity,
      ],
    )

  useEffect(
    () => {
      saveLatestRef.current =
        saveLatest

      return () => {
        saveLatestRef.current =
          null
      }
    },
    [
      saveLatest,
    ],
  )

  const flushLatest =
    useCallback(
      async () => {
        persistRecoverySnapshot()

        await saveLatest()
      },
      [
        persistRecoverySnapshot,
        saveLatest,
      ],
    )
  useEffect(
    () => {
      if (
        !canManage ||
        !lease.canEdit ||
        lease.state ===
          'offline' ||
        !dirty ||
        saveState ===
          'conflict'
      ) {
        return
      }

      const timer =
        window.setTimeout(
          () => {
            void saveLatest()
          },
          700,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      dirty,
      lease.canEdit,
      lease.state,
      canManage,
      retryRevision,
      saveLatest,
      saveState,
    ],
  )

  useEffect(
    () => {
      if (
        artifactLeaseState ===
          'offline'
      ) {
        wasOfflineRef.current =
          true

        return
      }

      if (
        artifactLeaseState !==
          'owned' ||
        !wasOfflineRef.current
      ) {
        return
      }

      wasOfflineRef.current =
        false

      const currentDraft:
        OrganizationArtifactRichTextInput = {
          description:
            descriptionRef.current,

          collectionInstructions:
            collectionInstructionsRef.current,

          reviewerGuidance:
            reviewerGuidanceRef.current,
        }

      if (
        bundleFingerprint(
          currentDraft,
        ) ===
        bundleFingerprint(
          persistedRef.current,
        )
      ) {
        return
      }

      const timer =
        window.setTimeout(
          () => {
            setSaveState(
              'syncing',
            )

            void saveLatestRef.current?.()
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
      artifactLeaseState,
    ],
  )

  useEffect(
    () => {
      const hasUnsavedDraft =
        () => {
          const currentDraft:
            OrganizationArtifactRichTextInput = {
              description:
                descriptionRef.current,

              collectionInstructions:
                collectionInstructionsRef.current,

              reviewerGuidance:
                reviewerGuidanceRef.current,
            }

          return (
            bundleFingerprint(
              currentDraft,
            ) !==
            bundleFingerprint(
              persistedRef.current,
            )
          )
        }

      const flushForNavigation =
        () => {
          persistRecoverySnapshot()

          void saveLatestRef.current?.({
            suppressUi:
              true,
          })
        }

      const handlePageHide =
        () => {
          if (
            hasUnsavedDraft()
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
            !hasUnsavedDraft()
          ) {
            return
          }

          flushForNavigation()

          /*
           * Modern browsers decide the warning text. We only mark
           * that unsaved work exists while durable recovery is
           * synchronously preserved.
           */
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
          hasUnsavedDraft()
        ) {
          flushForNavigation()
        }
      }
    },
    [
      persistRecoverySnapshot,
    ],
  )
  function changeDescription(
    value:
      OrganizationArtifactRichTextDocument | null,
  ) {
    descriptionRef.current =
      value

    setDescription(
      value,
    )

    persistRecoverySnapshot()
  }

  function changeCollectionInstructions(
    value:
      OrganizationArtifactRichTextDocument | null,
  ) {
    collectionInstructionsRef.current =
      value

    setCollectionInstructions(
      value,
    )

    persistRecoverySnapshot()
  }

  function changeReviewerGuidance(
    value:
      OrganizationArtifactRichTextDocument | null,
  ) {
    reviewerGuidanceRef.current =
      value

    setReviewerGuidance(
      value,
    )

    persistRecoverySnapshot()
  }

  const editorDisabled =
    !lease.canEdit

  const renderEditors =
    canManage &&
    (
      lease.canEdit ||
      dirty ||
      lease.state ===
        'expired' ||
      lease.state ===
        'error'
    )

  return (
    <Card variant="outlined">
      <CardContent>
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
                md:
                  'center',
              },
            }}
          >
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    850,
                }}
              >
                Narrative Content
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt:
                    0.4,
                }}
              >
                Governed rich-text content autosaves while this editing session owns the Artifact Narrative lease.
              </Typography>
            </Box>

            <Stack
              direction="row"
              spacing={1}
              sx={{
                alignItems:
                  'center',
                flexWrap:
                  'wrap',
              }}
            >
              {canManage && (
                <Chip
                  size="small"
                  variant="outlined"
                  label={
                    lease.state ===
                      'held'
                      ? 'View only — another session is editing'
                      : lease.state ===
                          'expired'
                        ? 'Editing lease expired'
                        : lease.state ===
                            'acquiring'
                          ? 'Acquiring editing lease…'
                          : lease.canEdit
                            ? 'Editing lease active'
                            : 'View only'
                  }
                  color={
                    lease.state ===
                      'held' ||
                    lease.state ===
                      'expired'
                      ? 'warning'
                      : lease.canEdit
                        ? 'success'
                        : 'default'
                  }
                />
              )}

              {canManage && (
                <Chip
                  size="small"
                  label={
                    autosaveLabel(
                      effectiveSaveState,
                    )
                  }
                  color={
                    autosaveColor(
                      effectiveSaveState,
                    )
                  }
                />
              )}
            </Stack>
          </Stack>

          {recoveryRestored && (
            <Alert
              severity="info"
              variant="outlined"
            >
              Recovered unsaved Artifact Narrative changes from this browser session. Autosave will resume when the editing lease is available.
            </Alert>
          )}

          {recoveryConflict && (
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
                        recoveryIdentity,
                      )

                      setRecoveryConflict(
                        null,
                      )
                    }}
                  >
                    Discard Local Draft
                  </Button>

                  <Button
                    color="inherit"
                    onClick={() => {
                      if (
                        !isArtifactNarrativeBundle(
                          recoveryConflict.draft,
                        )
                      ) {
                        clearGovernedRichTextDraftRecovery(
                          recoveryIdentity,
                        )

                        setRecoveryConflict(
                          null,
                        )

                        return
                      }

                      applyDraftBundle(
                        recoveryConflict.draft,
                      )

                      setRecoveryConflict(
                        null,
                      )

                      setRecoveryRestored(
                        true,
                      )

                      persistRecoverySnapshot()

                      setRetryRevision(
                        current =>
                          current +
                          1,
                      )
                    }}
                  >
                    Use Local Draft
                  </Button>
                </Stack>
              }
            >
              A local Artifact Narrative recovery draft exists, but the server content changed after that draft was created. Arty has not applied the local draft automatically.
            </Alert>
          )}
          {lease.state ===
            'held' && (
            <Alert
              severity="warning"
              action={
                <Button
                  color="inherit"
                  onClick={() =>
                    void lease.acquire()
                  }
                >
                  Retry
                </Button>
              }
            >
              Another editing session currently owns this Artifact Narrative. Content is view-only until that lease is released or expires.
            </Alert>
          )}

          {lease.state ===
            'expired' && (
            <Alert
              severity="warning"
              action={
                <Button
                  color="inherit"
                  onClick={() =>
                    void lease.acquire()
                  }
                >
                  Reacquire
                </Button>
              }
            >
              The editing lease expired. The current draft remains in this workspace, but further autosaves are blocked until a new lease is acquired.
            </Alert>
          )}

          {lease.state ===
            'offline' && (
            <Alert
              severity="info"
              variant="outlined"
            >
              Arty is offline. The current draft remains in browser memory. Autosave will resume only while this session's lease is still valid.
            </Alert>
          )}

          {lease.state ===
            'error' &&
            lease.error && (
            <Alert
              severity="error"
              action={
                <Button
                  color="inherit"
                  onClick={() =>
                    void lease.acquire()
                  }
                >
                  Retry Lease
                </Button>
              }
            >
              {lease.error}
            </Alert>
          )}

          {saveState ===
            'error' &&
            saveError && (
            <Alert
              severity="error"
              action={
                <Button
                  color="inherit"
                  onClick={() => {
                    setSaveState(
                      'saved',
                    )

                    setRetryRevision(
                      current =>
                        current +
                        1,
                    )
                  }}
                >
                  Retry
                </Button>
              }
            >
              {saveError} The current draft remains in the editor.
            </Alert>
          )}

          {saveState ===
            'conflict' && (
            <Alert
              severity="warning"
            >
              Conflict detected. The Artifact changed after this editor loaded. Your current draft remains in the workspace; refresh the Artifact before deciding how to reconcile it.
            </Alert>
          )}

          {renderEditors ? (
            <Stack spacing={2.5}>
              <GovernedRichTextEditor
                profile="enterpriseNarrative"
                referenceContext={
                  referenceContext
                }
                imageAssets={{
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                attachmentAssets={{
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                commentContext={{
                  resourceType:
                    'ArtifactNarrative',
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                  fieldKey:
                    'Description',
                  canCollaborate:
                    canManage &&
                    artifactLeaseState !==
                      'offline',
                  canAnchor:
                    canManage &&
                    artifactLeaseCanEdit &&
                    artifactLeaseState !==
                      'offline',
                }}
                label="Description"
                value={
                  description
                }
                disabled={
                  editorDisabled
                }
                minHeight={
                  260
                }
                expandable
                onRequestFlush={
                  flushLatest
                }
                onChange={
                  changeDescription
                }
              />

              <GovernedRichTextEditor
                profile="enterpriseNarrative"
                referenceContext={
                  referenceContext
                }
                imageAssets={{
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                attachmentAssets={{
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                commentContext={{
                  resourceType:
                    'ArtifactNarrative',
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                  fieldKey:
                    'CollectionInstructions',
                  canCollaborate:
                    canManage &&
                    artifactLeaseState !==
                      'offline',
                  canAnchor:
                    canManage &&
                    artifactLeaseCanEdit &&
                    artifactLeaseState !==
                      'offline',
                }}
                label="Collection Instructions"
                value={
                  collectionInstructions
                }
                disabled={
                  editorDisabled
                }
                minHeight={
                  320
                }
                expandable
                onRequestFlush={
                  flushLatest
                }
                onChange={
                  changeCollectionInstructions
                }
              />

              <GovernedRichTextEditor
                profile="enterpriseNarrative"
                referenceContext={
                  referenceContext
                }
                imageAssets={{
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                attachmentAssets={{
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                commentContext={{
                  resourceType:
                    'ArtifactNarrative',
                  organizationId:
                    organizationId,
                  artifactId:
                    artifact.artifactId,
                  fieldKey:
                    'ReviewerGuidance',
                  canCollaborate:
                    canManage &&
                    artifactLeaseState !==
                      'offline',
                  canAnchor:
                    canManage &&
                    artifactLeaseCanEdit &&
                    artifactLeaseState !==
                      'offline',
                }}
                label="Reviewer Guidance"
                value={
                  reviewerGuidance
                }
                disabled={
                  editorDisabled
                }
                minHeight={
                  320
                }
                expandable
                onRequestFlush={
                  flushLatest
                }
                onChange={
                  changeReviewerGuidance
                }
              />
            </Stack>
          ) : (
            <Stack spacing={3}>
              <Box>
                <Typography
                  variant="subtitle2"
                  sx={{
                    mb:
                      1,
                    fontWeight:
                      800,
                  }}
                >
                  Description
                </Typography>

                <GovernedRichTextViewer
                  referenceContext={
                    referenceContext
                  }
                  imageAssets={{
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                  }}
                  attachmentAssets={{
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                  }}
                  commentContext={{
                    resourceType:
                      'ArtifactNarrative',
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                    fieldKey:
                      'Description',
                    canCollaborate:
                      canManage &&
                      artifactLeaseState !==
                        'offline',
                    canAnchor:
                      false,
                  }}
                  value={
                    detail.richText
                      ?.description ??
                    null
                  }
                  emptyText="No description has been provided."
                />
              </Box>

              <Box>
                <Typography
                  variant="subtitle2"
                  sx={{
                    mb:
                      1,
                    fontWeight:
                      800,
                  }}
                >
                  Collection Instructions
                </Typography>

                <GovernedRichTextViewer
                  referenceContext={
                    referenceContext
                  }
                  imageAssets={{
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                  }}
                  attachmentAssets={{
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                  }}
                  commentContext={{
                    resourceType:
                      'ArtifactNarrative',
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                    fieldKey:
                      'CollectionInstructions',
                    canCollaborate:
                      canManage &&
                      artifactLeaseState !==
                        'offline',
                    canAnchor:
                      false,
                  }}
                  value={
                    detail.richText
                      ?.collectionInstructions ??
                    null
                  }
                  emptyText="No collection instructions have been provided."
                />
              </Box>

              <Box>
                <Typography
                  variant="subtitle2"
                  sx={{
                    mb:
                      1,
                    fontWeight:
                      800,
                  }}
                >
                  Reviewer Guidance
                </Typography>

                <GovernedRichTextViewer
                  referenceContext={
                    referenceContext
                  }
                  imageAssets={{
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                  }}
                  attachmentAssets={{
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                  }}
                  commentContext={{
                    resourceType:
                      'ArtifactNarrative',
                    organizationId:
                      organizationId,
                    artifactId:
                      artifact.artifactId,
                    fieldKey:
                      'ReviewerGuidance',
                    canCollaborate:
                      canManage &&
                      artifactLeaseState !==
                        'offline',
                    canAnchor:
                      false,
                  }}
                  value={
                    detail.richText
                      ?.reviewerGuidance ??
                    null
                  }
                  emptyText="No reviewer guidance has been provided."
                />
              </Box>
            </Stack>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
