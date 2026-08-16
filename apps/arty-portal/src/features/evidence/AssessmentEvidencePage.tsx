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
  Chip,
  CircularProgress,
  Divider,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import ArrowBackRoundedIcon from '@mui/icons-material/ArrowBackRounded'
import CheckCircleRoundedIcon from '@mui/icons-material/CheckCircleRounded'
import FactCheckRoundedIcon from '@mui/icons-material/FactCheckRounded'
import HistoryRoundedIcon from '@mui/icons-material/HistoryRounded'
import LockRoundedIcon from '@mui/icons-material/LockRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'

import {
  useNavigate,
  useParams,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

import {
  getAssessment,
  type AssessmentDetail,
} from '../../services/api/assessments'

import {
  getArtifactHistory,
  getArtifactLifecycle,
  listArtifacts,
  type Artifact,
  type ArtifactHistoryEvent,
  type ArtifactLifecycle,
} from '../../services/api/artifacts'

import {
  finalizeEvidenceVersion,
  getArtifactQuarantineState,
  getAssessmentEvidenceQaPolicy,
  getEvidenceDownloadEligibility,
  getEvidenceExternalVisibility,
  getEvidencePurgeEligibility,
  getEvidenceRetention,
  listEvidenceReuses,
  transitionEvidenceLifecycle,
  type ArtifactQuarantineState,
  type EvidenceDecision,
  type EvidenceQaPolicy,
  type EvidenceRetention,
  type EvidenceReuseLineage,
} from '../../services/api/evidence'

import {
  formatEvidenceBytes,
  lifecycleActions,
  shortSha256,
  type EvidenceLifecycleAction,
} from './evidenceModel'

import EvidenceGovernanceControls from './EvidenceGovernanceControls'
import EvidencePurgeControl from './EvidencePurgeControl'

function errorMessage(
  caught: unknown,
) {
  if (
    typeof caught === 'object' &&
    caught !== null &&
    'response' in caught
  ) {
    const response =
      (
        caught as {
          response?: {
            status?: number
            data?: {
              error?: string
              detail?: string
              title?: string
            }
          }
        }
      ).response

    if (response?.status === 409) {
      return (
        response.data?.error ??
        response.data?.detail ??
        'Evidence state changed while you were working. Reload and try again.'
      )
    }

    return (
      response?.data?.error ??
      response?.data?.detail ??
      response?.data?.title ??
      'The evidence operation failed.'
    )
  }

  return caught instanceof Error
    ? caught.message
    : 'The evidence operation failed.'
}

function formatDate(
  value: string | null | undefined,
) {
  if (!value) {
    return 'Not set'
  }

  const date =
    new Date(value)

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return value
  }

  return date.toLocaleString()
}

function decisionDescription(
  decision:
    EvidenceDecision | null,
) {
  if (!decision) {
    return 'Not evaluated in this security context.'
  }

  return (
    decision.message ??
    decision.reason ??
    decision.code
  )
}

function actionLabel(
  action: EvidenceLifecycleAction,
) {
  switch (action) {
    case 'review':
      return 'Send to review'

    case 'request-changes':
      return 'Request changes'

    case 'reject':
      return 'Reject'

    case 'approve':
      return 'Approve'

    case 'finalize':
      return 'Finalize'

    default:
      return action
  }
}

export default function AssessmentEvidencePage() {
  const navigate =
    useNavigate()

  const {
    assessmentId = '',
  } =
    useParams<{
      assessmentId: string
    }>()

  const {
    context,
  } =
    useArtySession()

  const organizationId =
    context?.targetOrganizationId ?? ''

  const canReview =
    hasPermission(
      context?.permissions,
      artyPermissions.artifactReview,
    )

  const canApprove =
    hasPermission(
      context?.permissions,
      artyPermissions.artifactApprove,
    )

  const canFinalize =
    hasPermission(
      context?.permissions,
      artyPermissions.artifactFinalize,
    )

  const canCheckDownload =
    hasPermission(
      context?.permissions,
      artyPermissions.artifactDownload,
    )

  const canCheckPurge =
    hasPermission(
      context?.permissions,
      artyPermissions
        .artifactRetentionManage,
    )
  const canReuse =
    hasPermission(
      context?.permissions,
      artyPermissions.artifactReuse,
    )

  const [
    assessment,
    setAssessment,
  ] =
    useState<
      AssessmentDetail | null
    >(null)

  const [
    artifacts,
    setArtifacts,
  ] =
    useState<Artifact[]>([])

  const [
    qaPolicy,
    setQaPolicy,
  ] =
    useState<
      EvidenceQaPolicy | null
    >(null)

  const [
    reuses,
    setReuses,
  ] =
    useState<
      EvidenceReuseLineage[]
    >([])

  const [
    selectedArtifactId,
    setSelectedArtifactId,
  ] =
    useState<
      string | null
    >(null)

  const [
    lifecycle,
    setLifecycle,
  ] =
    useState<
      ArtifactLifecycle | null
    >(null)

  const [
    history,
    setHistory,
  ] =
    useState<
      ArtifactHistoryEvent[]
    >([])

  const [
    retention,
    setRetention,
  ] =
    useState<
      EvidenceRetention | null
    >(null)

  const [
    quarantine,
    setQuarantine,
  ] =
    useState<
      ArtifactQuarantineState | null
    >(null)

  const [
    downloadDecision,
    setDownloadDecision,
  ] =
    useState<
      EvidenceDecision | null
    >(null)

  const [
    externalDecision,
    setExternalDecision,
  ] =
    useState<
      EvidenceDecision | null
    >(null)

  const [
    purgeDecision,
    setPurgeDecision,
  ] =
    useState<
      EvidenceDecision | null
    >(null)

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    detailLoading,
    setDetailLoading,
  ] =
    useState(false)

  const [
    busy,
    setBusy,
  ] =
    useState(false)

  const [
    reason,
    setReason,
  ] =
    useState('')

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const [
    notice,
    setNotice,
  ] =
    useState<string | null>(
      null,
    )

  const loadWorkspace =
    useCallback(
      async () => {
        if (
          !organizationId ||
          !assessmentId
        ) {
          return
        }

        setLoading(true)
        setError(null)

        try {
          const [
            nextAssessment,
            nextArtifacts,
            nextQaPolicy,
            nextReuses,
          ] =
            await Promise.all([
              getAssessment(
                organizationId,
                assessmentId,
              ),
              listArtifacts(
                organizationId,
                assessmentId,
              ),
              getAssessmentEvidenceQaPolicy(
                organizationId,
                assessmentId,
              ),
              listEvidenceReuses(
                organizationId,
                assessmentId,
              ),
            ])

          setAssessment(
            nextAssessment,
          )

          setArtifacts(
            nextArtifacts,
          )

          setQaPolicy(
            nextQaPolicy,
          )

          setReuses(
            nextReuses,
          )

          setSelectedArtifactId(
            current => {
              if (
                current &&
                nextArtifacts.some(
                  item =>
                    item.id ===
                    current,
                )
              ) {
                return current
              }

              return (
                nextArtifacts[0]
                  ?.id ??
                null
              )
            },
          )
        } catch (caught) {
          setError(
            errorMessage(caught),
          )
        } finally {
          setLoading(false)
        }
      },
      [
        organizationId,
        assessmentId,
      ],
    )

  const loadEvidence =
    useCallback(
      async (
        artifactId: string,
      ) => {
        if (
          !organizationId ||
          !assessmentId
        ) {
          return
        }

        setDetailLoading(true)
        setError(null)

        try {
          const [
            nextLifecycle,
            nextHistory,
          ] =
            await Promise.all([
              getArtifactLifecycle(
                organizationId,
                assessmentId,
                artifactId,
              ),
              getArtifactHistory(
                organizationId,
                assessmentId,
                artifactId,
              ),
            ])

          setLifecycle(
            nextLifecycle,
          )

          setHistory(
            nextHistory,
          )

          setRetention(null)
          setQuarantine(null)
          setDownloadDecision(null)
          setExternalDecision(null)
          setPurgeDecision(null)

          const version =
            nextLifecycle
              .currentVersion

          if (!version) {
            return
          }

          const [
            nextRetention,
            nextExternalDecision,
          ] =
            await Promise.all([
              getEvidenceRetention(
                organizationId,
                assessmentId,
                artifactId,
                version.id,
              ),
              getEvidenceExternalVisibility(
                organizationId,
                assessmentId,
                artifactId,
                version.id,
              ),
            ])

          setRetention(
            nextRetention,
          )

          setExternalDecision(
            nextExternalDecision,
          )

          /*
           * Reused logical versions intentionally
           * do not manufacture a second malware
           * scan record. Their verified source scan
           * is resolved through immutable lineage by
           * the evidence governance service.
           *
           * Therefore a missing direct quarantine
           * result is not treated as a page failure.
           */
          try {
            const nextQuarantine =
              await getArtifactQuarantineState(
                organizationId,
                assessmentId,
                artifactId,
                version.id,
              )

            setQuarantine(
              nextQuarantine,
            )
          } catch {
            setQuarantine(null)
          }

          if (canCheckDownload) {
            const nextDownload =
              await getEvidenceDownloadEligibility(
                organizationId,
                assessmentId,
                artifactId,
                version.id,
              )

            setDownloadDecision(
              nextDownload,
            )
          }

          if (canCheckPurge) {
            const nextPurge =
              await getEvidencePurgeEligibility(
                organizationId,
                assessmentId,
                artifactId,
                version.id,
              )

            setPurgeDecision(
              nextPurge,
            )
          }
        } catch (caught) {
          setError(
            errorMessage(caught),
          )
        } finally {
          setDetailLoading(false)
        }
      },
      [
        organizationId,
        assessmentId,
        canCheckDownload,
        canCheckPurge,
      ],
    )

  useEffect(
    () => {
      const timeoutId =
        window.setTimeout(
          () => {
            void loadWorkspace()
          },
          0,
        )

      return () => {
        window.clearTimeout(
          timeoutId,
        )
      }
    },
    [
      loadWorkspace,
    ],
  )

  useEffect(
    () => {
      const timeoutId =
        window.setTimeout(
          () => {
            if (
              selectedArtifactId
            ) {
              void loadEvidence(
                selectedArtifactId,
              )
            } else {
              setLifecycle(null)
              setHistory([])
              setRetention(null)
              setQuarantine(null)
              setDownloadDecision(null)
              setExternalDecision(null)
              setPurgeDecision(null)
            }
          },
          0,
        )

      return () => {
        window.clearTimeout(
          timeoutId,
        )
      }
    },
    [
      selectedArtifactId,
      loadEvidence,
    ],
  )

  const selectedArtifact =
    useMemo(
      () =>
        artifacts.find(
          item =>
            item.id ===
            selectedArtifactId,
        ) ?? null,
      [
        artifacts,
        selectedArtifactId,
      ],
    )

  const currentVersion =
    lifecycle?.currentVersion ??
    null

  const lifecycleState =
    currentVersion
      ?.lifecycleState ??
    lifecycle?.status ??
    ''

  const availableActions =
    lifecycleActions(
      lifecycleState,
      qaPolicy
        ?.requireQaApproval ??
        true,
    )

  const visibleActions =
    availableActions.filter(
      action => {
        switch (action) {
          case 'review':
          case 'request-changes':
          case 'reject':
            return canReview

          case 'approve':
            return canApprove

          case 'finalize':
            return canFinalize

          default:
            return false
        }
      },
    )

  const isReadOnly =
    Boolean(
      assessment?.isFinalized ||
      lifecycle?.isDeleted,
    )

  async function runAction(
    action: EvidenceLifecycleAction,
  ) {
    if (
      !selectedArtifactId ||
      !lifecycle ||
      isReadOnly
    ) {
      return
    }

    if (
      action === 'finalize' &&
      !currentVersion
    ) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      if (
        action === 'finalize'
      ) {
        await finalizeEvidenceVersion(
          organizationId,
          assessmentId,
          selectedArtifactId,
          currentVersion!.id,
          lifecycle
            .concurrencyToken,
        )
      } else {
        await transitionEvidenceLifecycle(
          organizationId,
          assessmentId,
          selectedArtifactId,
          action,
          lifecycle
            .concurrencyToken,
          reason.trim() ||
            null,
        )
      }

      setReason('')

      setNotice(
        `${actionLabel(
          action,
        )} completed.`,
      )

      await Promise.all([
        loadWorkspace(),
        loadEvidence(
          selectedArtifactId,
        ),
      ])
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  if (loading) {
    return (
      <Box
        sx={{
          minHeight: 420,
          display: 'grid',
          placeItems: 'center',
        }}
      >
        <CircularProgress />
      </Box>
    )
  }

  if (!assessment) {
    return (
      <Alert severity="error">
        Assessment evidence workspace
        could not be loaded.
      </Alert>
    )
  }

  return (
    <Stack spacing={2.5}>
      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={2}
        sx={{
          justifyContent:
            'space-between',
          alignItems: {
            xs: 'stretch',
            md: 'flex-start',
          },
        }}
      >
        <Box>
          <Button
            size="small"
            startIcon={
              <ArrowBackRoundedIcon />
            }
            onClick={() =>
              navigate(
                `/assessments/${assessmentId}`,
              )
            }
            sx={{
              mb: 1,
            }}
          >
            Assessment workspace
          </Button>

          <Stack
            direction="row"
            spacing={1}
            sx={{
              alignItems: 'center',
              flexWrap: 'wrap',
            }}
          >
            <Typography variant="h4">
              Evidence lifecycle
            </Typography>

            <Chip
              size="small"
              icon={
                <FactCheckRoundedIcon />
              }
              label={
                qaPolicy
                  ?.requireQaApproval
                  ? 'QA required'
                  : 'QA optional'
              }
            />

            {assessment.isFinalized && (
              <Chip
                size="small"
                label="Assessment finalized"
              />
            )}
          </Stack>

          <Typography
            variant="body1"
            color="text.secondary"
            sx={{
              mt: 0.75,
              maxWidth: 880,
            }}
          >
            {assessment.name} - review
            evidence state, immutable file
            identity, quarantine status,
            retention, external visibility,
            and approval history.
          </Typography>
        </Box>

        <Button
          variant="outlined"
          startIcon={
            <RefreshRoundedIcon />
          }
          disabled={
            loading ||
            detailLoading ||
            busy
          }
          onClick={() =>
            void Promise.all([
              loadWorkspace(),
              selectedArtifactId
                ? loadEvidence(
                    selectedArtifactId,
                  )
                : Promise.resolve(),
            ])
          }
        >
          Refresh
        </Button>
      </Stack>

      <Stack
        direction="row"
        spacing={1}
        sx={{
          flexWrap: 'wrap',
        }}
      >
        <Chip
          size="small"
          label={`${artifacts.length} evidence item${
            artifacts.length === 1
              ? ''
              : 's'
          }`}
        />

        <Chip
          size="small"
          label={`${reuses.length} reuse lineage record${
            reuses.length === 1
              ? ''
              : 's'
          }`}
        />

        <Chip
          size="small"
          label={
            qaPolicy
              ?.assessmentOverride ===
            null
              ? 'QA policy inherited'
              : 'QA policy overridden'
          }
        />
      </Stack>

      <Alert
        severity="info"
        icon={
          <LockRoundedIcon />
        }
      >
        Physical storage object keys are
        never exposed by this evidence
        workspace. Secure file retrieval
        will use the tenant-resolved storage
        authorization path rather than
        client-selected storage identity.
      </Alert>

      {error && (
        <Alert
          severity="error"
          onClose={() =>
            setError(null)
          }
        >
          {error}
        </Alert>
      )}

      {notice && (
        <Alert
          severity="success"
          onClose={() =>
            setNotice(null)
          }
        >
          {notice}
        </Alert>
      )}

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            lg:
              'minmax(280px, 0.78fr) minmax(0, 2fr)',
          },
          gap: 2.5,
          alignItems: 'start',
        }}
      >
        <Card>
          <CardContent>
            <Typography variant="h6">
              Assessment evidence
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt: 0.5,
                mb: 2,
              }}
            >
              Select an evidence item to
              inspect its governed lifecycle.
            </Typography>

            <Stack spacing={1}>
              {artifacts.length ===
                0 && (
                <Alert severity="info">
                  No assessment evidence
                  items exist yet.
                </Alert>
              )}

              {artifacts.map(
                artifact => {
                  const selected =
                    artifact.id ===
                    selectedArtifactId

                  return (
                    <Paper
                      key={
                        artifact.id
                      }
                      variant="outlined"
                      component="button"
                      type="button"
                      onClick={() =>
                        setSelectedArtifactId(
                          artifact.id,
                        )
                      }
                      sx={{
                        width: '100%',
                        p: 1.6,
                        textAlign: 'left',
                        cursor:
                          'pointer',
                        borderColor:
                          selected
                            ? 'primary.main'
                            : 'divider',
                        bgcolor:
                          selected
                            ? 'action.selected'
                            : 'background.paper',
                        appearance:
                          'none',
                      }}
                    >
                      <Stack spacing={0.7}>
                        <Stack
                          direction="row"
                          spacing={1}
                          sx={{
                            alignItems:
                              'center',
                            justifyContent:
                              'space-between',
                          }}
                        >
                          <Typography
                            variant="subtitle2"
                            sx={{
                              overflowWrap:
                                'anywhere',
                            }}
                          >
                            {artifact.name}
                          </Typography>

                          <Chip
                            size="small"
                            label={
                              artifact.status
                            }
                          />
                        </Stack>

                        {artifact.description && (
                          <Typography
                            variant="caption"
                            color="text.secondary"
                          >
                            {
                              artifact.description
                            }
                          </Typography>
                        )}

                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          {artifact
                            .currentVersionId
                            ? 'Current version available'
                            : 'No current version'}
                        </Typography>
                      </Stack>
                    </Paper>
                  )
                },
              )}
            </Stack>
          </CardContent>
        </Card>

        <Stack spacing={2}>
          {!selectedArtifact && (
            <Alert severity="info">
              Select an evidence item to
              view lifecycle details.
            </Alert>
          )}

          {selectedArtifact &&
            detailLoading && (
              <Card>
                <CardContent
                  sx={{
                    minHeight: 220,
                    display: 'grid',
                    placeItems:
                      'center',
                  }}
                >
                  <CircularProgress />
                </CardContent>
              </Card>
            )}

          {selectedArtifact &&
            !detailLoading &&
            lifecycle && (
              <>
                <Card>
                  <CardContent>
                    <Stack
                      direction={{
                        xs: 'column',
                        md: 'row',
                      }}
                      spacing={2}
                      sx={{
                        justifyContent:
                          'space-between',
                      }}
                    >
                      <Box>
                        <Typography variant="h5">
                          {lifecycle.name}
                        </Typography>

                        <Stack
                          direction="row"
                          spacing={1}
                          sx={{
                            mt: 1,
                            flexWrap:
                              'wrap',
                          }}
                        >
                          <Chip
                            size="small"
                            label={
                              lifecycleState ||
                              'No lifecycle state'
                            }
                          />

                          {currentVersion && (
                            <Chip
                              size="small"
                              label={`Version ${currentVersion.versionNumber}`}
                            />
                          )}

                          {lifecycle
                            .currentFinalizedVersionId && (
                            <Chip
                              size="small"
                              icon={
                                <CheckCircleRoundedIcon />
                              }
                              label="Finalized version exists"
                            />
                          )}
                        </Stack>
                      </Box>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        Evidence ID:{' '}
                        {lifecycle.id}
                      </Typography>
                    </Stack>

                    {lifecycle.isDeleted && (
                      <Alert
                        severity="warning"
                        sx={{
                          mt: 2,
                        }}
                      >
                        This evidence item is
                        archived/deleted and is
                        read only.
                      </Alert>
                    )}
                  </CardContent>
                </Card>

                <Box
                  sx={{
                    display: 'grid',
                    gridTemplateColumns: {
                      xs: '1fr',
                      xl:
                        'repeat(2, minmax(0, 1fr))',
                    },
                    gap: 2,
                  }}
                >
                  <Card>
                    <CardContent>
                      <Typography variant="h6">
                        Immutable version
                        identity
                      </Typography>

                      {!currentVersion ? (
                        <Alert
                          severity="info"
                          sx={{
                            mt: 2,
                          }}
                        >
                          No current evidence
                          version exists.
                        </Alert>
                      ) : (
                        <Stack
                          spacing={1.2}
                          sx={{
                            mt: 2,
                          }}
                        >
                          <Typography variant="body2">
                            <strong>
                              File:
                            </strong>{' '}
                            {
                              currentVersion.fileName
                            }
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Type:
                            </strong>{' '}
                            {
                              currentVersion.contentType
                            }
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Size:
                            </strong>{' '}
                            {formatEvidenceBytes(
                              currentVersion
                                .fileSizeBytes,
                            )}
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              SHA-256:
                            </strong>{' '}
                            <Box
                              component="span"
                              sx={{
                                fontFamily:
                                  'monospace',
                              }}
                            >
                              {shortSha256(
                                currentVersion
                                  .sha256Hash,
                              )}
                            </Box>
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Freshness:
                            </strong>{' '}
                            {
                              currentVersion
                                .freshnessState
                            }
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Observed:
                            </strong>{' '}
                            {formatDate(
                              currentVersion
                                .evidenceObservedAtUtc,
                            )}
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Fresh until:
                            </strong>{' '}
                            {formatDate(
                              currentVersion
                                .freshUntilUtc,
                            )}
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Expires:
                            </strong>{' '}
                            {formatDate(
                              currentVersion
                                .expiresAtUtc,
                            )}
                          </Typography>
                        </Stack>
                      )}
                    </CardContent>
                  </Card>

                  <Card>
                    <CardContent>
                      <Typography variant="h6">
                        Quarantine & malware
                        verification
                      </Typography>

                      {quarantine ? (
                        <Stack
                          spacing={1.2}
                          sx={{
                            mt: 2,
                          }}
                        >
                          <Typography variant="body2">
                            <strong>
                              Storage state:
                            </strong>{' '}
                            {
                              quarantine.storageState
                            }
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Scan state:
                            </strong>{' '}
                            {
                              quarantine.scanStatus ??
                              'Unknown'
                            }
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Scanner:
                            </strong>{' '}
                            {
                              quarantine.engineName ??
                              'Not reported'
                            }
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Completed:
                            </strong>{' '}
                            {formatDate(
                              quarantine
                                .scanCompletedAtUtc,
                            )}
                          </Typography>

                          {quarantine.detectionName && (
                            <Alert severity="error">
                              Detection:{' '}
                              {
                                quarantine.detectionName
                              }
                            </Alert>
                          )}
                        </Stack>
                      ) : (
                        <Alert
                          severity="info"
                          sx={{
                            mt: 2,
                          }}
                        >
                          No direct quarantine
                          record is exposed for
                          this logical version.
                          Reused evidence may
                          inherit verified source
                          scan identity through
                          immutable lineage.
                        </Alert>
                      )}
                    </CardContent>
                  </Card>

                  <Card>
                    <CardContent>
                      <Typography variant="h6">
                        Access posture
                      </Typography>

                      <Stack
                        spacing={1.5}
                        sx={{
                          mt: 2,
                        }}
                      >
                        <Box>
                          <Typography
                            variant="subtitle2"
                          >
                            Internal download
                            eligibility
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            {decisionDescription(
                              downloadDecision,
                            )}
                          </Typography>

                          {downloadDecision && (
                            <Chip
                              size="small"
                              sx={{
                                mt: 0.8,
                              }}
                              label={
                                downloadDecision.allowed
                                  ? 'Eligible'
                                  : 'Denied'
                              }
                            />
                          )}
                        </Box>

                        <Divider />

                        <Box>
                          <Typography
                            variant="subtitle2"
                          >
                            External visibility
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            {decisionDescription(
                              externalDecision,
                            )}
                          </Typography>

                          {externalDecision && (
                            <Chip
                              size="small"
                              sx={{
                                mt: 0.8,
                              }}
                              label={
                                externalDecision.allowed
                                  ? 'Visible'
                                  : 'Hidden'
                              }
                            />
                          )}
                        </Box>
                      </Stack>
                    </CardContent>
                  </Card>

                  <Card>
                    <CardContent>
                      <Typography variant="h6">
                        Retention
                      </Typography>

                      {!retention ? (
                        <Alert
                          severity="info"
                          sx={{
                            mt: 2,
                          }}
                        >
                          No retention state is
                          available for this
                          version.
                        </Alert>
                      ) : (
                        <Stack
                          spacing={1.2}
                          sx={{
                            mt: 2,
                          }}
                        >
                          <Typography variant="body2">
                            <strong>
                              Retain until:
                            </strong>{' '}
                            {retention
                              .retainUntilUtc
                              ? formatDate(
                                  retention
                                    .retainUntilUtc,
                                )
                              : 'Indefinite'}
                          </Typography>

                          <Typography variant="body2">
                            <strong>
                              Legal hold:
                            </strong>{' '}
                            {retention.legalHold
                              ? 'Active'
                              : 'None'}
                          </Typography>

                          {retention
                            .legalHoldReason && (
                            <Typography variant="body2">
                              <strong>
                                Hold reason:
                              </strong>{' '}
                              {
                                retention
                                  .legalHoldReason
                              }
                            </Typography>
                          )}

                          <Typography variant="body2">
                            <strong>
                              Policy source:
                            </strong>{' '}
                            {retention
                              .hasExplicitPolicy
                              ? 'Persisted version policy'
                              : 'Indefinite legacy/default behavior'}
                          </Typography>

                          {purgeDecision && (
                            <>
                              <Divider />

                              <Typography variant="body2">
                                <strong>
                                  Purge eligibility:
                                </strong>{' '}
                                {purgeDecision.allowed
                                  ? 'Eligible'
                                  : 'Blocked'}
                              </Typography>

                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {decisionDescription(
                                  purgeDecision,
                                )}
                              </Typography>
                            </>
                          )}
                        </Stack>
                      )}
                    </CardContent>
                  </Card>
                </Box>

                {currentVersion && (
                  <EvidencePurgeControl
                    organizationId={
                      organizationId
                    }
                    assessmentId={
                      assessmentId
                    }
                    artifactId={
                      selectedArtifactId!
                    }
                    versionId={
                      currentVersion.id
                    }
                    purgeDecision={
                      purgeDecision
                    }
                    canManageRetention={
                      canCheckPurge
                    }
                    onChanged={async () => {
                      await Promise.all([
                        loadWorkspace(),
                        loadEvidence(
                          selectedArtifactId!,
                        ),
                      ])
                    }}
                  />
                )}
                {currentVersion && (
                  <EvidenceGovernanceControls
                    key={`${currentVersion.id}:${retention?.concurrencyToken ?? 'default'}`}
                    organizationId={
                      organizationId
                    }
                    assessmentId={
                      assessmentId
                    }
                    artifactId={
                      selectedArtifactId!
                    }
                    versionId={
                      currentVersion.id
                    }
                    retention={
                      retention
                    }
                    downloadDecision={
                      downloadDecision
                    }
                    reuses={
                      reuses
                    }
                    canDownload={
                      canCheckDownload
                    }
                    canManageRetention={
                      canCheckPurge
                    }
                    canReuse={
                      canReuse
                    }
                    readOnly={
                      isReadOnly
                    }
                    onChanged={async () => {
                      await Promise.all([
                        loadWorkspace(),
                        loadEvidence(
                          selectedArtifactId!,
                        ),
                      ])
                    }}
                  />
                )}
                <Card>
                  <CardContent>
                    <Typography variant="h6">
                      Evidence lifecycle controls
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{
                        mt: 0.5,
                      }}
                    >
                      Actions are derived from
                      the persisted lifecycle
                      state, effective QA policy,
                      assessment state, and the
                      current permission set.
                    </Typography>

                    {isReadOnly ? (
                      <Alert
                        severity="info"
                        sx={{
                          mt: 2,
                        }}
                      >
                        Lifecycle mutations are
                        disabled because this
                        assessment or evidence
                        item is read only.
                      </Alert>
                    ) : (
                      <>
                        <TextField
                          fullWidth
                          multiline
                          minRows={2}
                          label="Review reason / notes"
                          value={reason}
                          onChange={event =>
                            setReason(
                              event.target
                                .value,
                            )
                          }
                          disabled={busy}
                          sx={{
                            mt: 2,
                          }}
                        />

                        <Stack
                          direction="row"
                          spacing={1}
                          sx={{
                            mt: 2,
                            flexWrap:
                              'wrap',
                          }}
                        >
                          {visibleActions.map(
                            action => (
                              <Button
                                key={action}
                                variant={
                                  action ===
                                  'approve' ||
                                  action ===
                                  'finalize'
                                    ? 'contained'
                                    : 'outlined'
                                }
                                disabled={busy}
                                onClick={() =>
                                  void runAction(
                                    action,
                                  )
                                }
                              >
                                {actionLabel(
                                  action,
                                )}
                              </Button>
                            ),
                          )}

                          {visibleActions.length ===
                            0 && (
                            <Typography
                              variant="body2"
                              color="text.secondary"
                            >
                              No lifecycle
                              mutation is
                              available in the
                              current state and
                              permission context.
                            </Typography>
                          )}
                        </Stack>
                      </>
                    )}
                  </CardContent>
                </Card>

                <Card>
                  <CardContent>
                    <Stack
                      direction="row"
                      spacing={1}
                      sx={{
                        alignItems: 'center',
                      }}
                    >
                      <HistoryRoundedIcon />

                      <Typography variant="h6">
                        Lifecycle history
                      </Typography>
                    </Stack>

                    <Stack
                      spacing={1}
                      sx={{
                        mt: 2,
                      }}
                    >
                      {history.length ===
                        0 && (
                        <Alert severity="info">
                          No lifecycle events
                          have been recorded.
                        </Alert>
                      )}

                      {history
                        .slice(
                          0,
                          8,
                        )
                        .map(
                          event => (
                            <Paper
                              key={
                                event.id
                              }
                              variant="outlined"
                              sx={{
                                p: 1.5,
                              }}
                            >
                              <Stack
                                direction={{
                                  xs: 'column',
                                  sm: 'row',
                                }}
                                spacing={1}
                                sx={{
                                  justifyContent:
                                    'space-between',
                                }}
                              >
                                <Box>
                                  <Typography
                                    variant="subtitle2"
                                  >
                                    {event.eventType ??
                                      event.action ??
                                      'Evidence event'}
                                  </Typography>

                                  {event.reason && (
                                    <Typography
                                      variant="body2"
                                      color="text.secondary"
                                    >
                                      {
                                        event.reason
                                      }
                                    </Typography>
                                  )}
                                </Box>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {formatDate(
                                    event.occurredAtUtc,
                                  )}
                                </Typography>
                              </Stack>
                            </Paper>
                          ),
                        )}
                    </Stack>
                  </CardContent>
                </Card>
              </>
            )}
        </Stack>
      </Box>
    </Stack>
  )
}
