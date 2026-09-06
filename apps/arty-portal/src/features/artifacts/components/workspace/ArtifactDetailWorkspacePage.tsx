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
  Chip,
  CircularProgress,
  Divider,
  Link,
  Stack,
  Tab,
  Tabs,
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
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactDetail,
  OrganizationArtifactApplicabilitySelection,
} from '../../../../services/api/organizationArtifacts'

import {
  useWorkspaceCapabilities,
} from '../../../shared/enterprise/hooks/useWorkspaceCapabilities'

import {
  artifactWorkspaceTabs,
  buildArtifactWorkspaceRoute,
  resolveArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

import type {
  ArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

import OrganizationArtifactApplicabilityEditor from './OrganizationArtifactApplicabilityEditor'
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
) {
  switch (tab) {
    case 'assessments-using':
      return 'Assessments Using'

    case 'details':
      return 'Details'

    case 'versions':
      return 'Versions'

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

function ApplicabilitySummary(
  props: {
    applicability:
      readonly OrganizationArtifactApplicabilitySelection[]
  },
) {
  if (
    props.applicability.length ===
    0
  ) {
    return (
      <Typography
        variant="body2"
        color="text.secondary"
      >
        No applicability assigned.
      </Typography>
    )
  }

  return (
    <Stack spacing={1.25}>
      {props.applicability.map(
        selection => (
          <Box
            key={
              selection.definitionId
            }
          >
            <Typography
              variant="caption"
              color="text.secondary"
              sx={{
                display:
                  'block',
                mb:
                  0.5,
                fontWeight:
                  700,
              }}
            >
              {selection.name}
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
              {selection.values.map(
                value => (
                  <Chip
                    key={
                      value.valueId
                    }
                    size="small"
                    variant="outlined"
                    label={
                      value.name
                    }
                  />
                ),
              )}
            </Stack>
          </Box>
        ),
      )}
    </Stack>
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
    )

  const refresh =
    useCallback(
      async () => {
        if (
          !organizationId ||
          !artifactId
        ) {
          setDetail(null)

          setError(
            'A valid target Organization and Artifact are required.',
          )

          return
        }

        setLoading(true)
        setError(null)

        try {
          const loaded =
            await getOrganizationArtifact(
              organizationId,
              artifactId,
            )

          setDetail(
            loaded,
          )
        } catch (caught) {
          setDetail(null)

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

  const artifact =
    detail?.artifact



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
                  lifecycleBusy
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

        {artifact && (
          <>
            <Card variant="outlined">
              <CardContent>
                <Stack spacing={2}>
                  <Stack
                    direction={{
                      xs:
                        'column',
                      lg:
                        'row',
                    }}
                    spacing={2}
                    sx={{
                      alignItems: {
                        lg:
                          'flex-start',
                      },
                      justifyContent:
                        'space-between',
                    }}
                  >
                    <Box
                      sx={{
                        minWidth:
                          0,
                        flex:
                          1,
                      }}
                    >
                      <Stack
                        direction="row"
                        spacing={1}
                        useFlexGap
                        sx={{
                          alignItems:
                            'center',
                          flexWrap:
                            'wrap',
                        }}
                      >
                        <Typography
                          variant="h4"
                          sx={{
                            fontWeight:
                              800,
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

                        <Chip
                          size="small"
                          variant="outlined"
                          label={
                            artifact.artifactType
                          }
                        />
                      </Stack>

                      <Typography
                        color="text.secondary"
                        sx={{
                          mt:
                            0.75,
                          maxWidth:
                            1000,
                        }}
                      >
                        {
                          artifact.description ??
                          'No description has been provided for this Artifact.'
                        }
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
                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          `Collection: ${artifact.collectionMethod}`
                        }
                      />

                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          `Source: ${artifact.sourceType}`
                        }
                      />
                    </Stack>
                  </Stack>

                  <Divider />

                  <Box
                    sx={{
                      display:
                        'grid',
                      gridTemplateColumns: {
                        xs:
                          '1fr',
                        sm:
                          'repeat(2,minmax(0,1fr))',
                        xl:
                          'repeat(4,minmax(0,1fr))',
                      },
                      gap:
                        2,
                    }}
                  >
                    <MetadataItem
                      label="Artifact ID"
                      value={
                        artifact.artifactId
                      }
                    />

                    <MetadataItem
                      label="Framework"
                      value={
                        artifact.frameworkName ??
                        'Not mapped'
                      }
                    />

                    <MetadataItem
                      label="Objective Mappings"
                      value={
                        artifact.objectiveMappingCount
                      }
                    />

                    <MetadataItem
                      label="Assessment Uses"
                      value={
                        artifact.assessmentUseCount
                      }
                    />
                  </Box>
                </Stack>
              </CardContent>
            </Card>

            <Tabs
              value={
                activeTab
              }
              onChange={(
                _,
                value:
                  ArtifactWorkspaceTab,
              ) =>
                selectTab(
                  value,
                )
              }
              aria-label="Artifact workspace navigation"
              variant="scrollable"
              scrollButtons="auto"
            >
              {artifactWorkspaceTabs.map(
                tab => (
                  <Tab
                    key={tab}
                    value={tab}
                    label={
                      tabLabel(
                        tab,
                      )
                    }
                  />
                ),
              )}
            </Tabs>

            {activeTab ===
              'overview' && (
              <Stack spacing={2}>
                <Box
                  sx={{
                    display:
                      'grid',
                    gridTemplateColumns: {
                      xs:
                        '1fr',
                      md:
                        'repeat(2,minmax(0,1fr))',
                      xl:
                        'repeat(4,minmax(0,1fr))',
                    },
                    gap:
                      1.5,
                  }}
                >
                  <Card variant="outlined">
                    <CardContent>
                      <MetadataItem
                        label="Versions"
                        value={
                          artifact.versionCount
                        }
                      />
                    </CardContent>
                  </Card>

                  <Card variant="outlined">
                    <CardContent>
                      <MetadataItem
                        label="Assessments Using"
                        value={
                          artifact.assessmentUseCount
                        }
                      />
                    </CardContent>
                  </Card>

                  <Card variant="outlined">
                    <CardContent>
                      <MetadataItem
                        label="Mapped Objectives"
                        value={
                          artifact.objectiveMappingCount
                        }
                      />
                    </CardContent>
                  </Card>

                  <Card variant="outlined">
                    <CardContent>
                      <MetadataItem
                        label="Last Updated"
                        value={
                          formatDate(
                            artifact.updatedAtUtc ??
                            artifact.createdAtUtc,
                          )
                        }
                      />
                    </CardContent>
                  </Card>
                </Box>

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
                        Applicability Summary
                      </Typography>

                      <ApplicabilitySummary
                        applicability={
                          applicability
                        }
                      />
                    </Stack>
                  </CardContent>
                </Card>
              </Stack>
            )}

            {activeTab ===
              'assessments-using' && (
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
                      Assessments Using
                    </Typography>

                    {detail.assessmentUses.length ===
                      0 ? (
                      <Alert severity="info">
                        This Artifact is not currently linked to an Assessment.
                      </Alert>
                    ) : (
                      <Stack spacing={1}>
                        {detail.assessmentUses.map(
                          usage => (
                            <Box
                              key={
                                usage.associationId
                              }
                              sx={{
                                p:
                                  1.5,
                                border:
                                  1,
                                borderColor:
                                  'divider',
                                borderRadius:
                                  1.5,
                              }}
                            >
                              <Stack spacing={0.5}>
                                <Typography
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      750,
                                  }}
                                >
                                  Assessment {usage.assessmentId}
                                </Typography>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  Linked {formatDate(usage.linkedAtUtc)}
                                </Typography>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {usage.assessmentFrameworkNodeIds.length} mapped assessment Objective reference{usage.assessmentFrameworkNodeIds.length === 1 ? '' : 's'}
                                </Typography>
                              </Stack>
                            </Box>
                          ),
                        )}
                      </Stack>
                    )}
                  </Stack>
                </CardContent>
              </Card>
            )}

            {activeTab ===
              'details' && (
              <Stack spacing={2}>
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
              'versions' && (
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
                      Versions
                    </Typography>

                    <Alert severity="info">
                      Full version history is completed later in Step 236L. This surface currently exposes the canonical version projection without inventing mutable version history.
                    </Alert>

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
                        label="Version Count"
                        value={
                          artifact.versionCount
                        }
                      />

                      <MetadataItem
                        label="Current Version"
                        value={
                          artifact.currentVersionId ??
                          'None'
                        }
                      />

                      <MetadataItem
                        label="Current Finalized Version"
                        value={
                          artifact.currentFinalizedVersionId ??
                          'None'
                        }
                      />
                    </Box>
                  </Stack>
                </CardContent>
              </Card>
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
