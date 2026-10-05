import ArtimationCollectAction from '../../../artimation/ArtimationCollectAction'
import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Breadcrumbs,
  Button,
  Card,
  CardContent,
  CircularProgress,
  Link,
  Stack,
  Typography,
} from '@mui/material'

import ArchiveRoundedIcon from '@mui/icons-material/ArchiveRounded'
import ArrowBackRoundedIcon from '@mui/icons-material/ArrowBackRounded'
import ContentCopyRoundedIcon from '@mui/icons-material/ContentCopyRounded'
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded'
import EditRoundedIcon from '@mui/icons-material/EditRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'
import RestoreRoundedIcon from '@mui/icons-material/RestoreRounded'

import {
  useNavigate,
  useParams,
  useSearchParams,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../../../auth/permissions'

import {
  archiveOrganizationArtifact,
  deleteOrganizationArtifact,
  duplicateOrganizationArtifact,
  getOrganizationArtifact,
  restoreOrganizationArtifact,
  getOrganizationArtifactPublicationState,
  publishOrganizationArtifact,
  reviewOrganizationArtifactPublication,
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactDetail,
  OrganizationArtifactLibraryItem,
  OrganizationArtifactPublicationStateResult,
  OrganizationArtifactReviewAction,
} from '../../../../services/api/organizationArtifacts'

import {
  useWorkspaceCapabilities,
} from '../../../shared/enterprise/hooks/useWorkspaceCapabilities'

import {
  buildArtifactWorkspaceRoute,
  getArtifactWorkspaceTabs,
  resolveArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

import type {
  ArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

import OrganizationArtifactApplicabilityEditor from './OrganizationArtifactApplicabilityEditor'
import ArtifactDetailWorkspaceHeaderPanel from './ArtifactDetailWorkspaceHeaderPanel'
import ArtifactDetailWorkspaceNavigation from './ArtifactDetailWorkspaceNavigation'
import ArtifactWorkspaceOverview from './ArtifactWorkspaceOverview'
import ArtifactControlMappingsShell from './ArtifactControlMappingsShell'
import ArtifactAssessmentsUsingWorkspace from './ArtifactAssessmentsUsingWorkspace'
import ArtifactDetailsRichTextWorkspace from './ArtifactDetailsRichTextWorkspace'
import ArtifactHumanReadableHistoryWorkspace from './ArtifactHumanReadableHistoryWorkspace'

import ArtifactOrganizationReviewActions from './ArtifactOrganizationReviewActions'
import ArtifactVersionHistoryWorkspace from './ArtifactVersionHistoryWorkspace'
import OrganizationArtifactReviewDialog from './OrganizationArtifactReviewDialog'

import OrganizationArtifactDuplicateDialog from './OrganizationArtifactDuplicateDialog'

import OrganizationArtifactLifecycleDialog from './OrganizationArtifactLifecycleDialog'

import type {
  OrganizationArtifactLifecycleDialogAction,
} from './OrganizationArtifactLifecycleDialog'

function mutationMessage(
  caught: unknown,
) {
  if (
    typeof caught ===
      'object' &&
    caught !== null &&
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

    return (
      response?.data?.error ??
      response?.data?.detail ??
      response?.data?.title ??
      'Unable to apply the Artifact lifecycle action.'
    )
  }

  return caught instanceof
    Error
    ? caught.message
    : 'Unable to apply the Artifact lifecycle action.'
}

function formatDate(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return 'Not available'
  }

  const parsed =
    new Date(
      value,
    )

  return Number.isNaN(
    parsed.getTime(),
  )
    ? value
    : parsed.toLocaleString()
}

function tabLabel(
  tab:
    ArtifactWorkspaceTab,
  artifact:
    OrganizationArtifactLibraryItem,
) {
  switch (tab) {
    case 'control-mappings':
      return `Control Mappings (${artifact.objectiveMappingCount})`

    case 'assessments-using':
      return `Assessments Using (${artifact.assessmentUseCount})`

    case 'details':
      return 'Details'

    case 'versions':
      return 'Versions'

    case 'automation':
      return 'Automation'

    case 'history':
      return 'History'

    default:
      return 'Overview'
  }
}

function MetadataItem(
  props: {
    label: string
    value:
      React.ReactNode
  },
) {
  return (
    <Box>
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          mb:
            0.25,
        }}
      >
        {props.label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          fontWeight:
            650,
          overflowWrap:
            'anywhere',
        }}
      >
        {props.value}
      </Typography>
    </Box>
  )
}


export default function ArtifactDetailWorkspacePage() {
  const navigate =
    useNavigate()

  const [
    searchParams,
    setSearchParams,
  ] =
    useSearchParams()

  const {
    artifactId = '',
  } =
    useParams<{
      artifactId: string
    }>()

  const {
    context,
  } =
    useArtySession()

  const organizationId =
    context
      ?.targetOrganizationId ??
    ''

  const {
    can,
  } =
    useWorkspaceCapabilities()

  const canManageArtifacts =
    can(
      'canManageArtifacts',
    )

  const canMutateArtifact =
    hasPermission(
      context?.permissions,
      artyPermissions.artifactUpload,
    )

  const canGovernArtifact =
    hasPermission(
      context?.permissions,
      artyPermissions
        .artifactGovernanceManage,
    )
const [
    duplicateOpen,
    setDuplicateOpen,
  ] =
    useState(false)

  const [
    duplicateBusy,
    setDuplicateBusy,
  ] =
    useState(false)

  const [
    duplicateError,
    setDuplicateError,
  ] =
    useState<
      string | null
    >(null)

  const [
    reviewAction,
    setReviewAction,
  ] =
    useState<
      OrganizationArtifactReviewAction |
      null
    >(null)

  const [
    lifecycleAction,
    setLifecycleAction,
  ] =
    useState<
      OrganizationArtifactLifecycleDialogAction |
      null
    >(null)

  const [
    lifecycleBusy,
    setLifecycleBusy,
  ] =
    useState(false)

  const [
    lifecycleError,
    setLifecycleError,
  ] =
    useState<
      string | null
    >(null)

  const [
    lifecycleMessage,
    setLifecycleMessage,
  ] =
    useState<
      string | null
    >(null)

  const [
    detail,
    setDetail,
  ] =
    useState<
      OrganizationArtifactDetail |
      null
    >(
      null,
    )

  const [
    publication,
    setPublication,
  ] =
    useState<
      OrganizationArtifactPublicationStateResult |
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

  const activeTab =
    resolveArtifactWorkspaceTab(
      searchParams.get(
        'tab',
      ),
      detail?.artifact
        .collectionMethod,
    )

  const refresh =
    useCallback(
      async () => {
        if (
          !organizationId ||
          !artifactId
        ) {
          setDetail(null)

          setPublication(null)

          setError(
            'A valid target Organization and Artifact are required.',
          )

          return
        }

        setLoading(true)
        setError(null)

        try {
          const [
            loaded,
            loadedPublication,
          ] =
            await Promise.all([
              getOrganizationArtifact(
                organizationId,
                artifactId,
              ),
              getOrganizationArtifactPublicationState(
                organizationId,
                artifactId,
              ),
            ])

          setDetail(
            loaded,
          )

          setPublication(
            loadedPublication,
          )
        } catch (caught) {
          setDetail(null)

          setPublication(null)

          setError(
            caught instanceof
              Error
              ? caught.message
              : 'Unable to load the Organization Artifact.',
          )
        } finally {
          setLoading(false)
        }
      },
      [
        artifactId,
        organizationId,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void refresh()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      refresh,
    ],
  )

  function selectTab(
    tab:
      ArtifactWorkspaceTab,
  ) {
    navigate(
      buildArtifactWorkspaceRoute(
        artifactId,
        tab,
      ),
      {
        replace:
          true,
      },
    )
  }

  async function applyLifecycle(
    action:
      | OrganizationArtifactLifecycleDialogAction
      | 'restore',
    reason = '',
  ) {
    const artifact =
      detail?.artifact

    if (
      !organizationId ||
      !artifact ||
      lifecycleBusy
    ) {
      return
    }

    setLifecycleBusy(
      true,
    )

    setLifecycleError(
      null,
    )

    setLifecycleMessage(
      null,
    )

    try {
      if (
        action ===
        'archive'
      ) {
        await archiveOrganizationArtifact(
          organizationId,
          artifact.artifactId,
          artifact.concurrencyToken,
          reason.trim() ||
          null,
        )

        setLifecycleMessage(
          'Artifact archived successfully.',
        )
      } else if (
        action ===
        'restore'
      ) {
        await restoreOrganizationArtifact(
          organizationId,
          artifact.artifactId,
          artifact.concurrencyToken,
        )

        setLifecycleMessage(
          'Artifact restored successfully.',
        )
      } else if (
        action ===
        'delete'
      ) {
        await deleteOrganizationArtifact(
          organizationId,
          artifact.artifactId,
          artifact.concurrencyToken,
          reason.trim(),
        )

        navigate(
          '/artifacts?refresh=true',
          {
            replace:
              true,
          },
        )

        return
      } else {
        return
      }

      setLifecycleAction(
        null,
      )

      await refresh()
    } catch (caught) {
      setLifecycleError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setLifecycleBusy(
        false,
      )
    }
  }

  async function applyReviewLifecycle(
    action:
      OrganizationArtifactReviewAction,
    reason = '',
  ) {
    const artifact =
      detail?.artifact

    if (
      !organizationId ||
      !artifact ||
      artifact.isArchived ||
      artifact.isDeleted ||
      lifecycleBusy
    ) {
      return
    }

    setLifecycleBusy(
      true,
    )

    setLifecycleError(
      null,
    )

    setLifecycleMessage(
      null,
    )

    try {
      if (
        action ===
          'publish'
      ) {
        await publishOrganizationArtifact(
          organizationId,
          artifact.artifactId,
          artifact.concurrencyToken,
          reason.trim() ||
            null,
        )
      } else {
        const revisionId =
          publication?.pendingRevisionId

        if (!revisionId) {
          throw new Error(
            'The exact Artifact version pending approval could not be resolved. Refresh and retry.',
          )
        }

        await reviewOrganizationArtifactPublication(
          organizationId,
          artifact.artifactId,
          action,
          artifact.concurrencyToken,
          revisionId,
          reason.trim(),
        )
      }

      const message =
        action ===
          'publish'
          ? 'Artifact version published for review.'
          : action ===
              'request-changes'
            ? 'Changes requested for the published Artifact version.'
            : action ===
                'reject'
              ? 'Published Artifact version declined.'
              : 'Published Artifact version approved.'

      setLifecycleMessage(
        message,
      )

      setReviewAction(
        null,
      )

      await refresh()
    } catch (caught) {
      setLifecycleError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setLifecycleBusy(
        false,
      )
    }
  }

  const artifact =
    detail?.artifact
  const workspaceTabs =
    getArtifactWorkspaceTabs(
      artifact
        ?.collectionMethod,
    )

  const duplicateRequested =
    searchParams.get(
      'duplicate',
    ) ===
    'true'

  const duplicateDialogOpen =
    Boolean(
      artifact &&
      canMutateArtifact &&
      !artifact.isDeleted &&
      (
        duplicateOpen ||
        duplicateRequested
      ),
    )

  function closeDuplicateDialog() {
    if (duplicateBusy) {
      return
    }

    setDuplicateOpen(
      false,
    )

    setDuplicateError(
      null,
    )

    if (!duplicateRequested) {
      return
    }

    const next =
      new URLSearchParams(
        searchParams,
      )

    next.delete(
      'duplicate',
    )

    setSearchParams(
      next,
      {
        replace:
          true,
      },
    )
  }

  async function submitDuplicate(
    name: string,
    operationId: string,
  ) {
    const source =
      detail?.artifact

    if (
      !organizationId ||
      !source ||
      duplicateBusy
    ) {
      return
    }

    setDuplicateBusy(
      true,
    )

    setDuplicateError(
      null,
    )

    try {
      const created =
        await duplicateOrganizationArtifact(
          organizationId,
          source.artifactId,
          {
            name,
            expectedConcurrencyToken:
              source.concurrencyToken,
            operationId,
          },
        )

      setDuplicateOpen(
        false,
      )

      navigate(
        buildArtifactWorkspaceRoute(
          created.artifactId,
          'overview',
        ),
      )
    } catch (caught) {
      setDuplicateError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setDuplicateBusy(
        false,
      )
    }
  }

  const applicability =
    detail?.applicability ??
    []

  return (
    <Box
      sx={{
        width:
          '100%',
        maxWidth:
          1600,
        mx:
          'auto',
        px: {
          xs:
            2,
          md:
            3,
        },
        py:
          3,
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
            alignItems: {
              xs:
                'stretch',
              md:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <Breadcrumbs>
            <Link
              component="button"
              underline="hover"
              color="inherit"
              onClick={() =>
                navigate(
                  '/artifacts',
                )
              }
            >
              Artifacts
            </Link>

            <Typography
              color="text.primary"
            >
              {
                artifact?.name ??
                'Artifact'
              }
            </Typography>
          </Breadcrumbs>

          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
            }}
          >
            {artifact &&
              canMutateArtifact &&
              !artifact.isArchived && (
              <Button
                variant="contained"
                startIcon={
                  <EditRoundedIcon />
                }
                disabled={
                  loading ||
                  lifecycleBusy ||
                  publication?.state ===
                    'Pending Approval'
                }
                onClick={() =>
                  navigate(
                    `/artifacts/${artifact.artifactId}/edit`,
                  )
                }
              >
                Edit Artifact
              </Button>
            )}

            {artifact &&
              canMutateArtifact &&
              !artifact.isDeleted && (
              <Button
                variant="outlined"
                startIcon={
                  <ContentCopyRoundedIcon />
                }
                disabled={
                  loading ||
                  lifecycleBusy ||
                  duplicateBusy
                }
                onClick={() => {
                  setDuplicateError(
                    null,
                  )

                  setDuplicateOpen(
                    true,
                  )
                }}
              >
                Duplicate
              </Button>
            )}
            {artifact &&
              !artifact.isArchived &&
              !artifact.isDeleted && (
              <ArtifactOrganizationReviewActions
                publication={
                  publication
                }
                canPublish={
                  canMutateArtifact
                }
                canReview={
                  canGovernArtifact
                }
                disabled={
                  loading ||
                  lifecycleBusy ||
                  duplicateBusy
                }
                onAction={
                  action => {
                    setLifecycleError(
                      null,
                    )

                    setReviewAction(
                      action,
                    )
                  }
                }
              />
            )}
            {artifact &&
              canMutateArtifact &&
              !artifact.isArchived && (
              <Button
                variant="outlined"
                startIcon={
                  <ArchiveRoundedIcon />
                }
                disabled={
                  loading ||
                  lifecycleBusy
                }
                onClick={() => {
                  setLifecycleError(
                    null,
                  )

                  setLifecycleAction(
                    'archive',
                  )
                }}
              >
                Archive
              </Button>
            )}

            {artifact &&
              canMutateArtifact &&
              artifact.isArchived && (
              <Button
                variant="contained"
                startIcon={
                  <RestoreRoundedIcon />
                }
                disabled={
                  loading ||
                  lifecycleBusy
                }
                onClick={() =>
                  void applyLifecycle(
                    'restore',
                  )
                }
              >
                Restore
              </Button>
            )}

            {artifact &&
              canGovernArtifact && (
              <Button
                variant="outlined"
                color="error"
                startIcon={
                  <DeleteOutlineRoundedIcon />
                }
                disabled={
                  loading ||
                  lifecycleBusy
                }
                onClick={() => {
                  setLifecycleError(
                    null,
                  )

                  setLifecycleAction(
                    'delete',
                  )
                }}
              >
                Delete
              </Button>
            )}

            <Button
              variant="outlined"
              startIcon={
                <ArrowBackRoundedIcon />
              }
              onClick={() =>
                navigate(
                  '/artifacts',
                )
              }
            >
              Back to Artifacts
            </Button>

            <Button
              variant="outlined"
              startIcon={
                loading
                  ? (
                      <CircularProgress
                        size={16}
                      />
                    )
                  : (
                      <RefreshRoundedIcon />
                    )
              }
              disabled={
                loading
              }
              onClick={() =>
                void refresh()
              }
            >
              Refresh
            </Button>
          </Stack>
        </Stack>

        {error && (
          <Alert severity="error">
            {error}
          </Alert>
        )}

        {lifecycleError && (
          <Alert severity="error">
            {lifecycleError}
          </Alert>
        )}

        {lifecycleMessage && (
          <Alert severity="success">
            {lifecycleMessage}
          </Alert>
        )}

        {artifact?.isArchived && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            This Artifact is archived. Its historical record is preserved, but active editing, collection, uploads, applicability mutation, and new Assessment usage are disabled until it is restored.
            {artifact.archiveReason
              ? ` Archive reason: ${artifact.archiveReason}`
              : ''}
          </Alert>
        )}

        {loading &&
          !detail && (
          <Stack
            direction="row"
            spacing={1.25}
            sx={{
              alignItems:
                'center',
              py:
                4,
              justifyContent:
                'center',
            }}
          >
            <CircularProgress
              size={22}
            />

            <Typography
              color="text.secondary"
            >
              Loading Organization Artifact...
            </Typography>
          </Stack>
        )}

        {artifact && detail && (
          <>
            <ArtifactDetailWorkspaceHeaderPanel
              artifact={
                artifact
              }
            />

            {(artifact.collectionMethod === 'Automatic' || artifact.collectionMethod === 'Artimation') &&
              artifact.artifactDefinitionId && artifact.artifactDefinitionVersionId && !artifact.isArchived && !artifact.isDeleted &&
              <ArtimationCollectAction definitionId={artifact.artifactDefinitionId} versionId={artifact.artifactDefinitionVersionId} label="Collect with Artimation" />}
            <ArtifactDetailWorkspaceNavigation
              activeTab={
                activeTab
              }
              tabs={
                workspaceTabs
              }
              getTabLabel={
                tab =>
                  tabLabel(
                    tab,
                    artifact,
                  )
              }
              onTabChange={
                selectTab
              }
            />
            {activeTab ===
              'overview' && (
              <ArtifactWorkspaceOverview
                detail={detail}
                onNavigateTab={
                  selectTab
                }
              />
            )}
            {activeTab ===
              'control-mappings' && (
              <ArtifactControlMappingsShell
                organizationId={
                  organizationId
                }
                artifact={
                  artifact
                }
                count={
                  artifact.objectiveMappingCount
                }
                mappings={
                  detail.objectiveMappings ??
                  []
                }
                canManage={
                  canMutateArtifact &&
                  !artifact.isArchived &&
                  !artifact.isDeleted
                }
                onSaved={
                  refresh
                }
              />
            )}
{activeTab ===
              'assessments-using' && (
              <ArtifactAssessmentsUsingWorkspace
                artifactName={
                  artifact.name
                }
                assessmentUses={
                  detail.assessmentUses ??
                  []
                }
              />
            )}

            {activeTab ===
              'details' && (
              <Stack spacing={2}>
                <ArtifactDetailsRichTextWorkspace
                  key={
                    artifact.artifactId
                  }
                  organizationId={
                    organizationId
                  }
                  detail={
                    detail
                  }
                  canManage={
                    canMutateArtifact &&
                    !artifact.isArchived &&
                    !artifact.isDeleted &&
                    publication?.state !==
                      'Pending Approval'
                  }
                  onSaved={
                    async next => {
                      setDetail(
                        next,
                      )

                      try {
                        const nextPublication =
                          await getOrganizationArtifactPublicationState(
                            organizationId,
                            next.artifact
                              .artifactId,
                          )

                        setPublication(
                          nextPublication,
                        )
                      } catch {
                        setPublication(
                          null,
                        )
                      }
                    }
                  }
                />
                <Card variant="outlined">
                  <CardContent>
                    <Stack spacing={2}>
                      <Typography
                        variant="h6"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        Artifact Details
                      </Typography>

                      <Box
                        sx={{
                          display:
                            'grid',
                          gridTemplateColumns: {
                            xs:
                              '1fr',
                            md:
                              'repeat(2,minmax(0,1fr))',
                          },
                          gap:
                            2,
                        }}
                      >
                        <MetadataItem
                          label="Owner Organization"
                          value={
                            artifact.ownerOrganizationId
                          }
                        />

                        <MetadataItem
                          label="Ownership Kind"
                          value={
                            artifact.ownershipKind
                          }
                        />

                        <MetadataItem
                          label="Access Classification"
                          value={
                            artifact.accessClassification
                          }
                        />

                        <MetadataItem
                          label="Source System"
                          value={
                            artifact.sourceSystem ??
                            'Not specified'
                          }
                        />

                        <MetadataItem
                          label="Artifact Definition"
                          value={
                            artifact.artifactDefinitionId ??
                            'Not definition-backed'
                          }
                        />

                        <MetadataItem
                          label="Artifact Definition Version"
                          value={
                            artifact.artifactDefinitionVersionId ??
                            'Not bound'
                          }
                        />

                        <MetadataItem
                          label="Created"
                          value={
                            formatDate(
                              artifact.createdAtUtc,
                            )
                          }
                        />

                        <MetadataItem
                          label="Updated"
                          value={
                            formatDate(
                              artifact.updatedAtUtc,
                            )
                          }
                        />
                      </Box>
                    </Stack>
                  </CardContent>
                </Card>

                <OrganizationArtifactApplicabilityEditor
                  organizationId={
                    organizationId
                  }
                  artifactId={
                    artifact.artifactId
                  }
                  concurrencyToken={
                    artifact.concurrencyToken
                  }
                  applicability={
                    applicability
                  }
                  canManage={
                    canManageArtifacts &&
                    !artifact.isArchived
                  }
                  onSaved={
                    refresh
                  }
                />
              </Stack>
            )}

            {activeTab ===
              'automation' &&
              artifact.collectionMethod ===
                'Automatic' && (
              <Card variant="outlined">
                <CardContent>
                  <Stack spacing={2}>
                    <Typography
                      variant="h6"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      Automation
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      Automation configuration for this Organization Artifact. Collection execution remains outside the generic Artifact workspace.
                    </Typography>

                    <Box
                      sx={{
                        display:
                          'grid',
                        gridTemplateColumns: {
                          xs:
                            '1fr',
                          md:
                            'repeat(3,minmax(0,1fr))',
                        },
                        gap:
                          2,
                      }}
                    >
                      <MetadataItem
                        label="Recipe Binding"
                        value={
                          detail.configuration
                            ?.artimationVersionId
                            ? 'Configured'
                            : 'Not configured'
                        }
                      />

                      <MetadataItem
                        label="Integration Connection"
                        value={
                          detail.configuration
                            ?.integrationConnectionId
                            ? 'Configured'
                            : 'Not configured'
                        }
                      />

                      <MetadataItem
                        label="Schedule"
                        value={
                          detail.configuration
                            ?.scheduleExpression
                            ? 'Configured'
                            : 'Not configured'
                        }
                      />
                    </Box>

                    <Alert
                      severity="info"
                      variant="outlined"
                    >
                      Connector credentials, immutable recipe/version selection, ordered collection steps, processing, validation, retry policy, and execution behavior remain governed by the dedicated Automation configuration workflow.
                    </Alert>
                  </Stack>
                </CardContent>
              </Card>
            )}

            {activeTab ===
              'history' && (
              <ArtifactHumanReadableHistoryWorkspace
                key={
                  `${artifact.artifactId}:${artifact.concurrencyToken}`
                }
                organizationId={
                  organizationId
                }
                artifact={
                  artifact
                }
              />
            )}
            {activeTab ===
              'versions' && (
              <ArtifactVersionHistoryWorkspace
                key={
                  `${artifact.artifactId}:${artifact.concurrencyToken}`
                }
                organizationId={
                  organizationId
                }
                artifact={
                  artifact
                }
                publication={
                  publication
                }
              />
            )}
          </>
        )}

{duplicateDialogOpen &&
          artifact && (
          <OrganizationArtifactDuplicateDialog
            artifact={artifact}
            busy={
              duplicateBusy
            }
            error={
              duplicateError
            }
            onCancel={
              closeDuplicateDialog
            }
            onConfirm={
              (
                name,
                operationId,
              ) =>
                void submitDuplicate(
                  name,
                  operationId,
                )
            }
          />
        )}
        <OrganizationArtifactReviewDialog
          key={
            reviewAction ??
            'artifact-review-closed'
          }
          open={
            reviewAction !==
            null
          }
          action={
            reviewAction
          }
          artifactName={
            artifact?.name ??
            'Artifact'
          }
          busy={
            lifecycleBusy
          }
          error={
            lifecycleError
          }
          onCancel={() => {
            if (
              lifecycleBusy
            ) {
              return
            }

            setReviewAction(
              null,
            )

            setLifecycleError(
              null,
            )
          }}
          onConfirm={
            reason => {
              if (!reviewAction) {
                return
              }

              void applyReviewLifecycle(
                reviewAction,
                reason,
              )
            }
          }
        />

        <OrganizationArtifactLifecycleDialog
          key={
            lifecycleAction ??
            'artifact-lifecycle-closed'
          }
          open={
            lifecycleAction !==
            null
          }
          action={
            lifecycleAction
          }
          artifact={
            artifact ??
            null
          }
          busy={
            lifecycleBusy
          }
          error={
            lifecycleError
          }
          onCancel={() => {
            if (
              lifecycleBusy
            ) {
              return
            }

            setLifecycleAction(
              null,
            )

            setLifecycleError(
              null,
            )
          }}
          onConfirm={
            reason =>
              void applyLifecycle(
                lifecycleAction!,
                reason,
              )
          }
        />
      </Stack>
    </Box>
  )
}
