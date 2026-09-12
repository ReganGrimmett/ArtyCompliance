import {
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Accordion,
  AccordionDetails,
  AccordionSummary,
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  FormControlLabel,
  IconButton,
  MenuItem,
  Paper,
  Stack,
  Switch,
  Tab,
  Tabs,
  TextField,
  Tooltip,
  Typography,
} from '@mui/material'

import AccountTreeRoundedIcon from '@mui/icons-material/AccountTreeRounded'
import AddRoundedIcon from '@mui/icons-material/AddRounded'
import ArchiveOutlinedIcon from '@mui/icons-material/ArchiveOutlined'
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded'
import DeleteForeverRoundedIcon from '@mui/icons-material/DeleteForeverRounded'
import ExpandMoreRoundedIcon from '@mui/icons-material/ExpandMoreRounded'
import HistoryRoundedIcon from '@mui/icons-material/HistoryRounded'
import PublishRoundedIcon from '@mui/icons-material/PublishRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'
import SaveRoundedIcon from '@mui/icons-material/SaveRounded'
import VerifiedRoundedIcon from '@mui/icons-material/VerifiedRounded'

import {
  archiveFramework,
  archiveFrameworkVersion,
  createFramework,
  createFrameworkVersion,
  deleteUnusedFramework,
  getFramework,
  getFrameworkAudit,
  getFrameworkVersion,
  listFrameworks,
  previewFrameworkScore,
  publishFrameworkVersion,
  replaceFrameworkVersion,
  validateFrameworkVersion,
  type FrameworkAuditEvent,
  type FrameworkDetail,
  type FrameworkScorePreviewResponse,
  type FrameworkSummary,
  type FrameworkValidationResponse,
  type FrameworkVersionDetail,
} from '../../services/api/frameworks'

import {
  createFrameworkNode,
  frameworkNodeTypes,
  isDraftStatus,
  reconcileScoringRules,
  removeNode,
  scoringMethods,
  validateDraft,
  versionToDraft,
  type FrameworkDraft,
} from './frameworkBuilderModel'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  flattenHierarchy,
} from './frameworkHierarchyModel'

import {
  visibleHierarchyEntries,
} from './frameworkVisibilityModel'

import {
  frameworkNodeLabel,
  resolvePreferredFrameworkVersion,
  summarizeFrameworkNodes,
} from './frameworkCmmcPresentationModel'
import {
  frameworkNodePresentationType,
  isCmmcFrameworkPresentation,
} from './frameworkNodePresentationModel'
type BuilderTab =
  'structure' |
  'scoring' |
  'validation'

function errorMessage(
  error: unknown,
) {
  if (
    typeof error === 'object' &&
    error !== null &&
    'response' in error
  ) {
    const response =
      (
        error as {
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
      'The framework operation failed.'
    )
  }

  if (error instanceof Error) {
    return error.message
  }

  return 'The framework operation failed.'
}

function statusColor(
  status: string,
):
  | 'default'
  | 'success'
  | 'warning' {
  if (status === 'Published') {
    return 'success'
  }

  if (status === 'Draft') {
    return 'warning'
  }

  return 'default'
}

type FrameworksPageProps = {
  embedded?: boolean
  preferredFrameworkId?: string
}

export default function FrameworksPage({
  embedded = false,
  preferredFrameworkId,
}: FrameworksPageProps) {
  const {
    context,
  } = useArtySession()

  const organizationId =
    context?.targetOrganizationId ?? ''

  const permissions =
    context?.permissions ?? []

  const canManage =
    permissions.includes(
      'framework.manage',
    )

  const canPublish =
    permissions.includes(
      'framework.publish',
    )

  const [
    frameworks,
    setFrameworks,
  ] =
    useState<FrameworkSummary[]>([])

  const [
    selectedFramework,
    setSelectedFramework,
  ] =
    useState<FrameworkDetail | null>(
      null,
    )

  const [
    selectedVersion,
    setSelectedVersion,
  ] =
    useState<FrameworkVersionDetail | null>(
      null,
    )

  const [
    draft,
    setDraft,
  ] =
    useState<FrameworkDraft | null>(
      null,
    )

  const [
    auditEvents,
    setAuditEvents,
  ] =
    useState<FrameworkAuditEvent[]>([])

  const [
    validation,
    setValidation,
  ] =
    useState<FrameworkValidationResponse | null>(
      null,
    )

  const [
    scorePreview,
    setScorePreview,
  ] =
    useState<FrameworkScorePreviewResponse | null>(
      null,
    )

  const [
    tab,
    setTab,
  ] =
    useState<BuilderTab>(
      'structure',
    )

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    busy,
    setBusy,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<string | null>(null)

  const [
    notice,
    setNotice,
  ] =
    useState<string | null>(null)

  const [
    createFrameworkOpen,
    setCreateFrameworkOpen,
  ] =
    useState(false)

  const [
    createVersionOpen,
    setCreateVersionOpen,
  ] =
    useState(false)

  const [
    frameworkForm,
    setFrameworkForm,
  ] =
    useState({
      code: '',
      name: '',
      description: '',
    })

  const [
    versionForm,
    setVersionForm,
  ] =
    useState({
      versionLabel: '',
      revision: '',
      level: '',
      profile: '',
      cloneSelected: true,
    })

  const [
    expandedFrameworkNodeKeys,
    setExpandedFrameworkNodeKeys,
  ] =
    useState<Set<string>>(
      () => new Set(),
    )

  const frameworkHierarchy =
    useMemo(
      () => {
        if (!draft) {
          return []
        }

        return flattenHierarchy(
          draft.nodes,
          node => node.key,
          node => node.parentKey,
          node => node.sortOrder,
          node => node.code,
        )
      },
      [draft],
    )

  const visibleFrameworkHierarchy =
    useMemo(
      () =>
        visibleHierarchyEntries(
          frameworkHierarchy,
          expandedFrameworkNodeKeys,
          node => node.key,
        ),
      [
        expandedFrameworkNodeKeys,
        frameworkHierarchy,
      ],
    )

  const frameworkNodeCounts =
    useMemo(
      () =>
        summarizeFrameworkNodes(
          draft?.nodes ?? [],
        ),
      [draft],
    )
  function setFrameworkNodeExpanded(
    nodeKey: string,
    expanded: boolean,
  ) {
    setExpandedFrameworkNodeKeys(
      current => {
        const next =
          new Set(current)

        if (expanded) {
          next.add(nodeKey)
        }
        else {
          next.delete(nodeKey)
        }

        return next
      },
    )
  }
  const editable =
    Boolean(
      canManage &&
      selectedVersion &&
      isDraftStatus(
        selectedVersion.status,
      ) &&
      !selectedFramework?.isArchived,
    )

  const activeAuthoringOrganizationId =
    context?.actorOrganizationId ??
    context?.targetOrganizationId ??
    null

  const cmmcPresentation =
    Boolean(
      selectedFramework &&
        isCmmcFrameworkPresentation(
          selectedFramework.code,
        ),
    )

  const canDeleteUnusedFramework =
    Boolean(
      canManage &&
        selectedFramework &&
        activeAuthoringOrganizationId &&
        selectedFramework.layer ===
          'OrganizationConfiguration' &&
        selectedFramework
          .originOrganizationId ===
          activeAuthoringOrganizationId &&
        selectedFramework
          .currentPublishedVersionId ===
          null &&
        selectedFramework.versions.every(
          version =>
            version.status === 'Draft',
        ),
    )
  const loadFrameworkList =
    useCallback(
      async (
        preferredFrameworkId?: string,
      ) => {
        /*
         * Defer React state transitions beyond the
         * effect's synchronous execution phase.
         */
        await Promise.resolve()

        if (!organizationId) {
          setFrameworks([])
          setSelectedFramework(null)
          setSelectedVersion(null)
          setDraft(null)
          setLoading(false)
          return
        }

        setLoading(true)
        setError(null)

        try {
          const items =
            await listFrameworks(
              organizationId,
            )

          setFrameworks(items)

          const frameworkId =
            preferredFrameworkId ??
            items[0]?.id

          if (!frameworkId) {
            setSelectedFramework(null)
            setSelectedVersion(null)
            setDraft(null)
            setAuditEvents([])
            return
          }

          const detail =
            await getFramework(
              organizationId,
              frameworkId,
            )

          setSelectedFramework(detail)

          const version =
            await resolvePreferredFrameworkVersion(
              detail,
              versionId =>
                getFrameworkVersion(
                  organizationId,
                  detail.id,
                  versionId,
                ),
            )

          if (version) {
            setSelectedVersion(version)
            setDraft(
              versionToDraft(version),
            )
          } else {
            setSelectedVersion(null)
            setDraft(null)
          }

          setAuditEvents(
            await getFrameworkAudit(
              organizationId,
              detail.id,
            ),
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
      ],
    )

  useEffect(() => {
    const loadTimer =
      window.setTimeout(
        () => {
          void loadFrameworkList(
            preferredFrameworkId,
          )
        },
        0,
      )

    return () => {
      window.clearTimeout(
        loadTimer,
      )
    }
  }, [
    loadFrameworkList,
    preferredFrameworkId,
  ])

  async function selectFramework(
    frameworkId: string,
  ) {
    if (
      !organizationId ||
      frameworkId ===
        selectedFramework?.id
    ) {
      return
    }

    setBusy(true)
    setError(null)
    setValidation(null)
    setScorePreview(null)

    try {
      const detail =
        await getFramework(
          organizationId,
          frameworkId,
        )

      setSelectedFramework(detail)

      const version =
        await resolvePreferredFrameworkVersion(
          detail,
          versionId =>
            getFrameworkVersion(
              organizationId,
              detail.id,
              versionId,
            ),
        )

      if (version) {
        setSelectedVersion(version)
        setDraft(
          versionToDraft(version),
        )
        setValidation(null)
        setScorePreview(null)
      } else {
        setSelectedVersion(null)
        setDraft(null)
      }

      setAuditEvents(
        await getFrameworkAudit(
          organizationId,
          frameworkId,
        ),
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function selectVersion(
    framework:
      FrameworkDetail,
    versionId: string,
  ) {
    if (!organizationId) {
      return
    }

    const version =
      await getFrameworkVersion(
        organizationId,
        framework.id,
        versionId,
      )

    setSelectedVersion(version)
    setDraft(
      versionToDraft(version),
    )
    setValidation(null)
    setScorePreview(null)
  }

  async function handleVersionChange(
    versionId: string,
  ) {
    if (!selectedFramework) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await selectVersion(
        selectedFramework,
        versionId,
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleCreateFramework() {
    if (
      !organizationId ||
      !canManage
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      const created =
        await createFramework(
          organizationId,
          {
            code:
              frameworkForm.code.trim(),
            name:
              frameworkForm.name.trim(),
            description:
              frameworkForm.description
                .trim() || null,
          },
        )

      setCreateFrameworkOpen(false)
      setFrameworkForm({
        code: '',
        name: '',
        description: '',
      })

      await loadFrameworkList(
        created.id,
      )

      setNotice(
        'Framework created.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleCreateVersion() {
    if (
      !organizationId ||
      !selectedFramework ||
      !canManage
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      const created =
        await createFrameworkVersion(
          organizationId,
          selectedFramework.id,
          {
            versionLabel:
              versionForm.versionLabel
                .trim(),
            revision:
              versionForm.revision
                .trim(),
            level:
              versionForm.level.trim() ||
              null,
            profile:
              versionForm.profile.trim() ||
              null,
            sourceVersionId:
              versionForm.cloneSelected
                ? selectedVersion?.id ??
                  null
                : null,
          },
        )

      const refreshed =
        await getFramework(
          organizationId,
          selectedFramework.id,
        )

      setSelectedFramework(
        refreshed,
      )

      await selectVersion(
        refreshed,
        created.id,
      )

      setCreateVersionOpen(false)
      setVersionForm({
        versionLabel: '',
        revision: '',
        level: '',
        profile: '',
        cloneSelected: true,
      })

      setNotice(
        'Draft framework version created.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  function updateDraftNode(
    index: number,
    patch: Partial<
      FrameworkDraft['nodes'][number]
    >,
  ) {
    setDraft(current => {
      if (!current) {
        return current
      }

      const nodes =
        current.nodes.map(
          (node, nodeIndex) =>
            nodeIndex === index
              ? {
                  ...node,
                  ...patch,
                }
              : node,
        )

      return {
        ...current,
        nodes,
        scoringProfile: {
          ...current.scoringProfile,
          rules:
            reconcileScoringRules(
              nodes,
              current.scoringProfile.rules,
            ),
        },
      }
    })
  }

  function addNode(
    parentKey: string | null = null,
  ) {
    setDraft(current => {
      if (!current) {
        return current
      }

      return {
        ...current,
        nodes: [
          ...current.nodes,
          createFrameworkNode(
            current.nodes,
            parentKey,
          ),
        ],
      }
    })
  }

  function deleteNode(
    key: string,
  ) {
    try {
      setDraft(current => {
        if (!current) {
          return current
        }

        const nodes =
          removeNode(
            current.nodes,
            key,
          )

        return {
          ...current,
          nodes,
          scoringProfile: {
            ...current.scoringProfile,
            rules:
              reconcileScoringRules(
                nodes,
                current.scoringProfile
                  .rules,
              ),
          },
        }
      })
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    }
  }

  async function handleSave() {
    if (
      !organizationId ||
      !selectedFramework ||
      !selectedVersion ||
      !draft ||
      !editable
    ) {
      return
    }

    const errors =
      validateDraft(draft)

    if (errors.length > 0) {
      setValidation({
        isValid: false,
        errors,
        warnings: [],
      })
      setTab('validation')
      return
    }

    setBusy(true)
    setError(null)

    try {
      const saved =
        await replaceFrameworkVersion(
          organizationId,
          selectedFramework.id,
          selectedVersion.id,
          draft,
        )

      setSelectedVersion(saved)
      setDraft(
        versionToDraft(saved),
      )

      const refreshed =
        await getFramework(
          organizationId,
          selectedFramework.id,
        )

      setSelectedFramework(
        refreshed,
      )

      setAuditEvents(
        await getFrameworkAudit(
          organizationId,
          selectedFramework.id,
        ),
      )

      setNotice(
        'Draft saved.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleValidate() {
    if (
      !organizationId ||
      !selectedFramework ||
      !selectedVersion
    ) {
      return
    }

    if (draft) {
      const localErrors =
        validateDraft(draft)

      if (localErrors.length > 0) {
        setValidation({
          isValid: false,
          errors: localErrors,
          warnings: [],
        })
        return
      }
    }

    setBusy(true)
    setError(null)

    try {
      const result =
        await validateFrameworkVersion(
          organizationId,
          selectedFramework.id,
          selectedVersion.id,
        )

      setValidation(result)
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handlePreview() {
    if (
      !organizationId ||
      !selectedFramework ||
      !selectedVersion ||
      !draft
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      const result =
        await previewFrameworkScore(
          organizationId,
          selectedFramework.id,
          selectedVersion.id,
          draft.nodes
            .filter(
              node =>
                node.isScoreBearing,
            )
            .map(node => ({
              nodeKey: node.key,
              evaluationState:
                'NeedsEvidence',
            })),
        )

      setScorePreview(result)
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handlePublish() {
    if (
      !organizationId ||
      !selectedFramework ||
      !selectedVersion ||
      !canPublish ||
      selectedVersion.status !==
        'Draft'
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      const validationResult =
        await validateFrameworkVersion(
          organizationId,
          selectedFramework.id,
          selectedVersion.id,
        )

      setValidation(
        validationResult,
      )

      if (!validationResult.isValid) {
        setTab('validation')
        return
      }

      const published =
        await publishFrameworkVersion(
          organizationId,
          selectedFramework.id,
          selectedVersion.id,
          selectedVersion
            .concurrencyToken,
        )

      setSelectedVersion(
        published,
      )

      setDraft(
        versionToDraft(
          published,
        ),
      )

      const refreshed =
        await getFramework(
          organizationId,
          selectedFramework.id,
        )

      setSelectedFramework(
        refreshed,
      )

      setAuditEvents(
        await getFrameworkAudit(
          organizationId,
          selectedFramework.id,
        ),
      )

      setNotice(
        'Framework version published. This version is now immutable.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleArchiveVersion() {
    if (
      !organizationId ||
      !selectedFramework ||
      !selectedVersion ||
      !canManage
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await archiveFrameworkVersion(
        organizationId,
        selectedFramework.id,
        selectedVersion.id,
        selectedVersion
          .concurrencyToken,
      )

      await loadFrameworkList(
        selectedFramework.id,
      )

      setNotice(
        'Framework version archived.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleArchiveFramework() {
    if (
      !organizationId ||
      !selectedFramework ||
      !canManage
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await archiveFramework(
        organizationId,
        selectedFramework.id,
        selectedFramework
          .concurrencyToken,
      )

      await loadFrameworkList()

      setNotice(
        'Framework archived.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function handleDeleteUnusedFramework() {
    if (
      !organizationId ||
      !selectedFramework ||
      !canDeleteUnusedFramework
    ) {
      return
    }

    const confirmed =
      window.confirm(
        `Delete "${selectedFramework.name}" permanently? This is only allowed for an unused, never-published framework draft.`,
      )

    if (!confirmed) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await deleteUnusedFramework(
        organizationId,
        selectedFramework.id,
        selectedFramework
          .concurrencyToken,
      )

      await loadFrameworkList()

      setNotice(
        'Unused framework deleted.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }
  const localValidation =
    useMemo(
      () =>
        draft
          ? validateDraft(draft)
          : [],
      [draft],
    )

  if (loading) {
    return (
      <Box
        sx={{
          minHeight: 360,
          display: 'grid',
          placeItems: 'center',
        }}
      >
        <CircularProgress />
      </Box>
    )
  }

  return (
    <Stack spacing={3}>
      <Stack
        direction={{
          xs: 'column',
          sm: 'row',
        }}
        spacing={2}
        sx={{
          alignItems: {
            xs: 'stretch',
            sm: 'center',
          },
          justifyContent:
            'space-between',
        }}
      >
        <Box>
          <Typography
            variant={
              embedded
                ? 'h5'
                : 'h4'
            }
          >
            {embedded
              ? 'Framework administration'
              : 'Frameworks'}
          </Typography>

          <Typography
            color="text.secondary"
            sx={{ mt: 0.6 }}
          >
            {embedded
              ? 'Author, validate, score, publish, archive, and manage Framework lifecycle configuration.'
              : 'Build, version, validate, score, and publish assessment frameworks.'}
          </Typography>
        </Box>

        <Stack
          direction="row"
          spacing={1}
        >
          <Tooltip title="Refresh">
            <IconButton
              onClick={() =>
                void loadFrameworkList(
                selectedFramework?.id,
              )
              }
              disabled={busy}
            >
              <RefreshRoundedIcon />
            </IconButton>
          </Tooltip>

          {canManage && (
            <Button
              variant="contained"
              startIcon={
                <AddRoundedIcon />
              }
              onClick={() =>
                setCreateFrameworkOpen(
                  true,
                )
              }
            >
              New framework
            </Button>
          )}
        </Stack>
      </Stack>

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

      {!canManage && (
        <Alert severity="info">
          This workspace is read-only for
          framework definitions. Publishing
          and authoring require explicit
          framework permissions.
        </Alert>
      )}

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            lg: 'minmax(270px, 340px) minmax(0, 1fr)',
          },
          gap: 3,
          alignItems: 'start',
        }}
      >
        <Card>
          <CardContent
            sx={{ p: 2.5 }}
          >
            <Stack
              direction="row"
              sx={{
                alignItems: 'center',
                justifyContent:
                  'space-between',
                mb: 2,
              }}
            >
              <Typography variant="h6">
                Framework registry
              </Typography>

              <Chip
                size="small"
                label={
                  frameworks.length
                }
              />
            </Stack>

            <Stack spacing={1}>
              {frameworks.length ===
                0 && (
                <Typography
                  color="text.secondary"
                  variant="body2"
                >
                  No frameworks have been
                  created in this workspace.
                </Typography>
              )}

              {frameworks.map(
                framework => {
                  const selected =
                    framework.id ===
                    selectedFramework?.id

                  return (
                    <Paper
                      key={
                        framework.id
                      }
                      variant="outlined"
                      onClick={() =>
                        void selectFramework(
                          framework.id,
                        )
                      }
                      sx={{
                        p: 1.6,
                        cursor: 'pointer',
                        borderColor:
                          selected
                            ? 'primary.main'
                            : 'divider',
                        bgcolor:
                          selected
                            ? 'action.selected'
                            : 'transparent',
                        transition:
                          'border-color 120ms ease, background-color 120ms ease',
                        '&:hover': {
                          borderColor:
                            'primary.main',
                        },
                      }}
                    >
                      <Stack
                        direction="row"
                        spacing={1.2}
                        sx={{
                          alignItems:
                            'flex-start',
                        }}
                      >
                        <AccountTreeRoundedIcon
                          color={
                            selected
                              ? 'primary'
                              : 'action'
                          }
                        />

                        <Box
                          sx={{
                            minWidth: 0,
                            flex: 1,
                          }}
                        >
                          <Typography
                            style={{ fontWeight: 700 }}
                            noWrap
                          >
                            {
                              framework.name
                            }
                          </Typography>

                          <Typography
                            variant="caption"
                            color="text.secondary"
                          >
                            {
                              framework.code
                            }
                          </Typography>

                          <Stack
                            direction="row"
                            spacing={0.7}
                            sx={{
                              mt: 1,
                              flexWrap:
                                'wrap',
                            }}
                          >
                            <Chip
                              size="small"
                              variant="outlined"
                              label={
                                framework.layer
                              }
                            />

                            {framework.isArchived && (
                              <Chip
                                size="small"
                                label="Archived"
                              />
                            )}
                          </Stack>
                        </Box>
                      </Stack>
                    </Paper>
                  )
                },
              )}
            </Stack>
          </CardContent>
        </Card>

        {!selectedFramework ? (
          <Card>
            <CardContent
              sx={{
                minHeight: 300,
                display: 'grid',
                placeItems: 'center',
                textAlign: 'center',
              }}
            >
              <Box>
                <AccountTreeRoundedIcon
                  color="action"
                  sx={{
                    fontSize: 54,
                    mb: 1.5,
                  }}
                />

                <Typography variant="h6">
                  Select a framework
                </Typography>

                <Typography
                  color="text.secondary"
                  sx={{ mt: 0.8 }}
                >
                  Choose a framework from the
                  registry to review its
                  hierarchy and versions.
                </Typography>
              </Box>
            </CardContent>
          </Card>
        ) : (
          <Stack spacing={2.5}>
            <Card>
              <CardContent
                sx={{ p: 3 }}
              >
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
                    <Stack
                      direction="row"
                      spacing={1}
                      sx={{
                        alignItems:
                          'center',
                        flexWrap: 'wrap',
                      }}
                    >
                      <Typography
                        variant="h5"
                        style={{ fontWeight: 750 }}
                      >
                        {
                          selectedFramework
                            .name
                        }
                      </Typography>

                      <Chip
                        size="small"
                        label={
                          selectedFramework
                            .layer
                        }
                        variant="outlined"
                      />

                      {selectedFramework
                        .isArchived && (
                        <Chip
                          size="small"
                          label="Archived"
                        />
                      )}
                    </Stack>

                    <Typography
                      color="text.secondary"
                      sx={{ mt: 0.8 }}
                    >
                      {
                        selectedFramework
                          .description ??
                        'No framework description.'
                      }
                    </Typography>

                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{
                        mt: 1,
                        display: 'block',
                      }}
                    >
                      Code:{' '}
                      {
                        selectedFramework
                          .code
                      }
                    </Typography>
                  </Box>

                  {canManage &&
                    !selectedFramework
                      .isArchived && (
                    <Stack
                      direction="row"
                      spacing={1}
                      sx={{
                        alignItems:
                          'flex-start',
                      }}
                    >
                      <Button
                        variant="outlined"
                        startIcon={
                          <AddRoundedIcon />
                        }
                        onClick={() =>
                          setCreateVersionOpen(
                            true,
                          )
                        }
                      >
                        New version
                      </Button>

                      <Tooltip title="Archive framework">
                        <IconButton
                          onClick={() =>
                            void handleArchiveFramework()
                          }
                          disabled={busy}
                        >
                          <ArchiveOutlinedIcon />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  )}
                </Stack>

                <Divider sx={{ my: 2.5 }} />

                <Stack
                  direction={{
                    xs: 'column',
                    md: 'row',
                  }}
                  spacing={1.5}
                  sx={{
                    alignItems: {
                      xs: 'stretch',
                      md: 'center',
                    },
                  }}
                >
                  <TextField
                    select
                    size="small"
                    label="Framework version"
                    value={
                      selectedVersion?.id ??
                      ''
                    }
                    onChange={event =>
                      void handleVersionChange(
                        event.target.value,
                      )
                    }
                    sx={{
                      minWidth: 220,
                    }}
                  >
                    {selectedFramework
                      .versions.map(
                        version => (
                          <MenuItem
                            key={
                              version.id
                            }
                            value={
                              version.id
                            }
                          >
                            {
                              version.versionLabel
                            }{' '}
                            ({version.status})
                          </MenuItem>
                        ),
                      )}
                  </TextField>

                  {selectedVersion && (
                    <>
                      <Chip
                        color={statusColor(
                          selectedVersion
                            .status,
                        )}
                        label={
                          selectedVersion
                            .status
                        }
                      />

                      {selectedVersion.level && (
                        <Chip
                          variant="outlined"
                          label={`Level ${selectedVersion.level}`}
                        />
                      )}

                      {selectedVersion.profile && (
                        <Chip
                          variant="outlined"
                          label={
                            selectedVersion
                              .profile
                          }
                        />
                      )}
                    </>
                  )}

                  <Box sx={{ flex: 1 }} />

                  {!embedded && canDeleteUnusedFramework && (
                    <Button
                      color="error"
                      startIcon={
                        <DeleteForeverRoundedIcon />
                      }
                      onClick={() =>
                        void handleDeleteUnusedFramework()
                      }
                      disabled={busy}
                    >
                      Delete unused
                    </Button>
                  )}

                  {editable && (
                    <Button
                      variant="outlined"
                      startIcon={
                        <SaveRoundedIcon />
                      }
                      onClick={() =>
                        void handleSave()
                      }
                      disabled={busy}
                    >
                      Save draft
                    </Button>
                  )}

                  {selectedVersion?.status ===
                    'Draft' &&
                    canPublish && (
                    <Button
                      variant="contained"
                      startIcon={
                        <PublishRoundedIcon />
                      }
                      onClick={() =>
                        void handlePublish()
                      }
                      disabled={busy}
                    >
                      Publish
                    </Button>
                  )}

                  {selectedVersion &&
                    selectedVersion.status !==
                      'Archived' &&
                    canManage && (
                    <Tooltip title="Archive version">
                      <IconButton
                        onClick={() =>
                          void handleArchiveVersion()
                        }
                        disabled={busy}
                      >
                        <ArchiveOutlinedIcon />
                      </IconButton>
                    </Tooltip>
                  )}
                </Stack>
              </CardContent>
            </Card>

            {!selectedVersion ||
            !draft ? (
              <Alert severity="info">
                This framework does not yet
                have a version.
              </Alert>
            ) : (
              <Card>
                <Tabs
                  value={tab}
                  onChange={(
                    _,
                    value:
                      BuilderTab,
                  ) =>
                    setTab(value)
                  }
                  variant="scrollable"
                  scrollButtons="auto"
                  sx={{
                    px: 2,
                    borderBottom: 1,
                    borderColor:
                      'divider',
                  }}
                >
                  <Tab
                    value="structure"
                    label="Hierarchy"
                  />
                  <Tab
                    value="scoring"
                    label="Scoring"
                  />
                  <Tab
                    value="validation"
                    label="Validation & history"
                  />
                </Tabs>

                <CardContent
                  sx={{ p: 3 }}
                >
                  {tab ===
                    'structure' && (
                    <Stack spacing={2}>
                      <Stack
                        direction={{
                          xs: 'column',
                          sm: 'row',
                        }}
                        spacing={1}
                        sx={{
                          alignItems: {
                            xs: 'stretch',
                            sm: 'center',
                          },
                          justifyContent:
                            'space-between',
                        }}
                      >
                        <Box>
                          <Typography
                            variant="h6"
                          >
                            Control hierarchy
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            Configure domains,
                            families, controls,
                            requirements,
                            objectives, and
                            sub-objectives.
                          </Typography>
                        </Box>

                        {editable && (
                          <Button
                            startIcon={
                              <AddRoundedIcon />
                            }
                            onClick={() =>
                              addNode(null)
                            }
                          >
                            Add root node
                          </Button>
                        )}
                      </Stack>

                      {draft.nodes.length ===
                        0 && (
                        <Alert severity="info">
                          Add the first domain,
                          family, control, or
                          requirement to begin
                          the framework.
                        </Alert>
                      )}

                      <Stack
                        direction="row"
                        spacing={1}
                        sx={{
                          flexWrap: 'wrap',
                          alignItems: 'center',
                        }}
                      >
                        <Chip
                          size="small"
                          variant="outlined"
                          label={
                            `${frameworkNodeCounts.domains} domains / families`
                          }
                        />

                        <Chip
                          size="small"
                          variant="outlined"
                          label={
                            `${frameworkNodeCounts.controls} controls / requirements`
                          }
                        />

                        <Chip
                          size="small"
                          color={
                            frameworkNodeCounts.objectives >
                            0
                              ? 'primary'
                              : 'warning'
                          }
                          variant="outlined"
                          label={
                            `${frameworkNodeCounts.objectives} objectives`
                          }
                        />
                      </Stack>

                      {frameworkNodeCounts.controls >
                        0 &&
                        frameworkNodeCounts.objectives ===
                          0 &&
                        selectedFramework?.code
                          .toUpperCase()
                          .startsWith(
                            'CMMC-',
                          ) && (
                          <Alert severity="error">
                            This CMMC version contains
                            controls but no assessment
                            objectives. Arty will not
                            silently treat this as a
                            complete CMMC baseline.
                          </Alert>
                        )}
                      {visibleFrameworkHierarchy.map(
                        ({
                          node,
                          depth,
                        }) => {
                          const index =
                            draft.nodes.indexOf(
                              node,
                            )

                          const title =
                            frameworkNodeLabel(
                              node,
                            )

                          return (
                            <Accordion

                              expanded={
                                expandedFrameworkNodeKeys.has(
                                  node.key,
                                )
                              }
                              onChange={(
                                _,
                                isExpanded,
                              ) =>
                                setFrameworkNodeExpanded(
                                  node.key,
                                  isExpanded,
                                )
                              }
                              key={
                                node.logicalNodeId ??
                                `${index}-${node.sortOrder}`
                              }
                              variant="outlined"
                              disableGutters
                              sx={{
                                ml: {
                                  xs: 0,
                                  sm: depth * 2,
                                },
                                borderLeftWidth:
                                  depth > 0 ? 3 : 1,
                                borderLeftColor:
                                  depth > 0
                                    ? 'primary.main'
                                    : 'divider',
                              }}
                            >
                              <AccordionSummary
                                expandIcon={
                                  <ExpandMoreRoundedIcon />
                                }
                              >
                                <Stack
                                  direction="row"
                                  spacing={1}
                                  sx={{
                                    alignItems:
                                      'center',
                                    minWidth: 0,
                                  }}
                                >
                                  <Chip
                                    size="small"
                                    label={
                                      frameworkNodePresentationType(
                                        node,
                                        cmmcPresentation,
                                      )
                                    }
                                  />

                                  <Typography
                                    style={{ fontWeight:
                                      700
                                     }}
                                  >
                                    {title}
                                  </Typography>

                                  {node.isAssessable && (
                                    <Chip
                                      size="small"
                                      variant="outlined"
                                      label="Assessable"
                                    />
                                  )}

                                  {node.isScoreBearing && (
                                    <Chip
                                      size="small"
                                      variant="outlined"
                                      label="Scored"
                                    />
                                  )}
                                </Stack>
                              </AccordionSummary>

                              {expandedFrameworkNodeKeys.has(
                                node.key,
                              ) && (
                               <AccordionDetails>
                                <Box
                                  sx={{
                                    display:
                                      'grid',
                                    gridTemplateColumns:
                                      {
                                        xs: '1fr',
                                        sm: 'repeat(2, minmax(0, 1fr))',
                                        xl: 'repeat(4, minmax(0, 1fr))',
                                      },
                                    gap: 2,
                                  }}
                                >
                                  <TextField
                                    label="Key"
                                    value={
                                      node.key
                                    }
                                    disabled={
                                      !editable ||
                                      Boolean(
                                        node.logicalNodeId,
                                      )
                                    }
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            key:
                                              event
                                                .target
                                                .value,
                                          },
                                        )
                                    }
                                  />

                                  <TextField
                                    label="Code"
                                    value={
                                      node.code
                                    }
                                    disabled={
                                      !editable
                                    }
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            code:
                                              event
                                                .target
                                                .value,
                                          },
                                        )
                                    }
                                  />

                                  <TextField
                                    select
                                    label="Canonical type"
                                    value={
                                      node.canonicalType
                                    }
                                    disabled={
                                      !editable
                                    }
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            canonicalType:
                                              event
                                                .target
                                                .value,
                                          },
                                        )
                                    }
                                  >
                                    {frameworkNodeTypes.map(
                                      type => (
                                        <MenuItem
                                          key={
                                            type
                                          }
                                          value={
                                            type
                                          }
                                        >
                                          {
                                            type
                                          }
                                        </MenuItem>
                                      ),
                                    )}
                                  </TextField>

                                  <TextField
                                    label="Display type"
                                    value={
                                      editable
                                        ? node.displayType
                                        : frameworkNodePresentationType(
                                            node,
                                            cmmcPresentation,
                                          )
                                    }
                                    disabled={!editable}
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            displayType:
                                              event
                                                .target
                                                .value,
                                          },
                                        )
                                    }
                                  />

                                  <TextField
                                    select
                                    label="Parent"
                                    value={
                                      node.parentKey ??
                                      ''
                                    }
                                    disabled={
                                      !editable
                                    }
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            parentKey:
                                              event
                                                .target
                                                .value ||
                                              null,
                                          },
                                        )
                                    }
                                  >
                                    <MenuItem value="">
                                      No parent
                                    </MenuItem>

                                    {draft.nodes
                                      .filter(
                                        candidate =>
                                          candidate !==
                                          node,
                                      )
                                      .map(
                                        candidate => (
                                          <MenuItem
                                            key={
                                              candidate.key ||
                                              candidate.sortOrder
                                            }
                                            value={
                                              candidate.key
                                            }
                                          >
                                            {
                                              candidate.code ||
                                              candidate.key ||
                                              'Unnamed node'
                                            }
                                          </MenuItem>
                                        ),
                                      )}
                                  </TextField>

                                  <TextField
                                    label="Sort order"
                                    type="number"
                                    value={
                                      node.sortOrder
                                    }
                                    disabled={
                                      !editable
                                    }
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            sortOrder:
                                              Number(
                                                event
                                                  .target
                                                  .value,
                                              ),
                                          },
                                        )
                                    }
                                  />

                                  <TextField
                                    label="Title"
                                    value={
                                      node.title
                                    }
                                    disabled={
                                      !editable
                                    }
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            title:
                                              event
                                                .target
                                                .value,
                                          },
                                        )
                                    }
                                    sx={{
                                      gridColumn:
                                        {
                                          sm: 'span 2',
                                        },
                                    }}
                                  />

                                  <TextField
                                    label="Description"
                                    value={
                                      node.description ??
                                      ''
                                    }
                                    disabled={
                                      !editable
                                    }
                                    multiline
                                    minRows={2}
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            description:
                                              event
                                                .target
                                                .value ||
                                              null,
                                          },
                                        )
                                    }
                                    sx={{
                                      gridColumn:
                                        {
                                          sm: 'span 2',
                                        },
                                    }}
                                  />

                                  <TextField
                                    label="Guidance"
                                    value={
                                      node.guidance ??
                                      ''
                                    }
                                    disabled={
                                      !editable
                                    }
                                    multiline
                                    minRows={2}
                                    onChange={
                                      event =>
                                        updateDraftNode(
                                          index,
                                          {
                                            guidance:
                                              event
                                                .target
                                                .value ||
                                              null,
                                          },
                                        )
                                    }
                                    sx={{
                                      gridColumn:
                                        {
                                          sm: 'span 2',
                                        },
                                    }}
                                  />
                                </Box>

                                <Stack
                                  direction="row"
                                  spacing={1.5}
                                  sx={{
                                    mt: 2,
                                    flexWrap:
                                      'wrap',
                                  }}
                                >
                                  <FormControlLabel
                                    control={
                                      <Switch
                                        checked={
                                          node.isAssessable
                                        }
                                        disabled={
                                          !editable
                                        }
                                        onChange={
                                          event =>
                                            updateDraftNode(
                                              index,
                                              {
                                                isAssessable:
                                                  event
                                                    .target
                                                    .checked,
                                              },
                                            )
                                        }
                                      />
                                    }
                                    label="Assessable"
                                  />

                                  <FormControlLabel
                                    control={
                                      <Switch
                                        checked={
                                          node.isScoreBearing
                                        }
                                        disabled={
                                          !editable
                                        }
                                        onChange={
                                          event =>
                                            updateDraftNode(
                                              index,
                                              {
                                                isScoreBearing:
                                                  event
                                                    .target
                                                    .checked,
                                              },
                                            )
                                        }
                                      />
                                    }
                                    label="Score bearing"
                                  />

                                  <FormControlLabel
                                    control={
                                      <Switch
                                        checked={
                                          node.allowNotApplicable
                                        }
                                        disabled={
                                          !editable
                                        }
                                        onChange={
                                          event =>
                                            updateDraftNode(
                                              index,
                                              {
                                                allowNotApplicable:
                                                  event
                                                    .target
                                                    .checked,
                                              },
                                            )
                                        }
                                      />
                                    }
                                    label="Allow N/A"
                                  />

                                  <FormControlLabel
                                    control={
                                      <Switch
                                        checked={
                                          node.rollupFromChildren
                                        }
                                        disabled={
                                          !editable
                                        }
                                        onChange={
                                          event =>
                                            updateDraftNode(
                                              index,
                                              {
                                                rollupFromChildren:
                                                  event
                                                    .target
                                                    .checked,
                                              },
                                            )
                                        }
                                      />
                                    }
                                    label="Roll up children"
                                  />

                                  <FormControlLabel
                                    control={
                                      <Switch
                                        checked={
                                          node.inheritanceAllowed
                                        }
                                        disabled={
                                          !editable
                                        }
                                        onChange={
                                          event =>
                                            updateDraftNode(
                                              index,
                                              {
                                                inheritanceAllowed:
                                                  event
                                                    .target
                                                    .checked,
                                              },
                                            )
                                        }
                                      />
                                    }
                                    label="Inheritance allowed"
                                  />

                                  <FormControlLabel
                                    control={
                                      <Switch
                                        checked={
                                          node.isSupplemental
                                        }
                                        disabled={
                                          !editable
                                        }
                                        onChange={
                                          event =>
                                            updateDraftNode(
                                              index,
                                              {
                                                isSupplemental:
                                                  event
                                                    .target
                                                    .checked,
                                              },
                                            )
                                        }
                                      />
                                    }
                                    label="Supplemental"
                                  />
                                </Stack>

                                {editable && (
                                  <Stack
                                    direction="row"
                                    spacing={1}
                                    sx={{
                                      mt: 2,
                                      justifyContent:
                                        'flex-end',
                                    }}
                                  >
                                    <Button
                                      size="small"
                                      startIcon={
                                        <AddRoundedIcon />
                                      }
                                      onClick={() =>
                                        addNode(
                                          node.key ||
                                          null,
                                        )
                                      }
                                    >
                                      Add child
                                    </Button>

                                    <Button
                                      size="small"
                                      color="error"
                                      startIcon={
                                        <DeleteOutlineRoundedIcon />
                                      }
                                      onClick={() =>
                                        deleteNode(
                                          node.key,
                                        )
                                      }
                                      disabled={
                                        !node.key
                                      }
                                    >
                                      Remove
                                    </Button>
                                  </Stack>
                                )}
                              </AccordionDetails>
                              )}
                            </Accordion>
                          )
                        })}
                    </Stack>
                  )}

                  {tab ===
                    'scoring' && (
                    <Stack spacing={3}>
                      <Box>
                        <Typography
                          variant="h6"
                        >
                          Scoring model
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          Configure scoring at
                          the framework-version
                          level. Scoring is not
                          hardcoded globally.
                        </Typography>
                      </Box>

                      <Box
                        sx={{
                          display: 'grid',
                          gridTemplateColumns:
                            {
                              xs: '1fr',
                              md: 'repeat(2, minmax(0, 1fr))',
                              xl: 'repeat(4, minmax(0, 1fr))',
                            },
                          gap: 2,
                        }}
                      >
                        <TextField
                          label="Profile name"
                          value={
                            draft
                              .scoringProfile
                              .name
                          }
                          disabled={
                            !editable
                          }
                          onChange={
                            event =>
                              setDraft(
                                current =>
                                  current
                                    ? {
                                        ...current,
                                        scoringProfile:
                                          {
                                            ...current
                                              .scoringProfile,
                                            name:
                                              event
                                                .target
                                                .value,
                                          },
                                      }
                                    : current,
                              )
                          }
                        />

                        <TextField
                          select
                          label="Method"
                          value={
                            draft
                              .scoringProfile
                              .method
                          }
                          disabled={
                            !editable
                          }
                          onChange={
                            event =>
                              setDraft(
                                current =>
                                  current
                                    ? {
                                        ...current,
                                        scoringProfile:
                                          {
                                            ...current
                                              .scoringProfile,
                                            method:
                                              event
                                                .target
                                                .value,
                                          },
                                      }
                                    : current,
                              )
                          }
                        >
                          {scoringMethods.map(
                            method => (
                              <MenuItem
                                key={
                                  method
                                }
                                value={
                                  method
                                }
                              >
                                {
                                  method
                                }
                              </MenuItem>
                            ),
                          )}
                        </TextField>

                        <TextField
                          label="Preset key"
                          value={
                            draft
                              .scoringProfile
                              .presetKey ??
                            ''
                          }
                          disabled={
                            !editable
                          }
                          placeholder="Optional"
                          onChange={
                            event =>
                              setDraft(
                                current =>
                                  current
                                    ? {
                                        ...current,
                                        scoringProfile:
                                          {
                                            ...current
                                              .scoringProfile,
                                            presetKey:
                                              event
                                                .target
                                                .value ||
                                              null,
                                          },
                                      }
                                    : current,
                              )
                          }
                        />

                        <TextField
                          label="Initial score"
                          type="number"
                          value={
                            draft
                              .scoringProfile
                              .initialScore
                          }
                          disabled={
                            !editable
                          }
                          onChange={
                            event =>
                              setDraft(
                                current =>
                                  current
                                    ? {
                                        ...current,
                                        scoringProfile:
                                          {
                                            ...current
                                              .scoringProfile,
                                            initialScore:
                                              Number(
                                                event
                                                  .target
                                                  .value,
                                              ),
                                          },
                                      }
                                    : current,
                              )
                          }
                        />

                        <TextField
                          label="Minimum score"
                          type="number"
                          value={
                            draft
                              .scoringProfile
                              .minimumScore ??
                            ''
                          }
                          disabled={
                            !editable
                          }
                          onChange={
                            event =>
                              setDraft(
                                current =>
                                  current
                                    ? {
                                        ...current,
                                        scoringProfile:
                                          {
                                            ...current
                                              .scoringProfile,
                                            minimumScore:
                                              event
                                                .target
                                                .value ===
                                              ''
                                                ? null
                                                : Number(
                                                    event
                                                      .target
                                                      .value,
                                                  ),
                                          },
                                      }
                                    : current,
                              )
                          }
                        />

                        <TextField
                          label="Maximum score"
                          type="number"
                          value={
                            draft
                              .scoringProfile
                              .maximumScore ??
                            ''
                          }
                          disabled={
                            !editable
                          }
                          onChange={
                            event =>
                              setDraft(
                                current =>
                                  current
                                    ? {
                                        ...current,
                                        scoringProfile:
                                          {
                                            ...current
                                              .scoringProfile,
                                            maximumScore:
                                              event
                                                .target
                                                .value ===
                                              ''
                                                ? null
                                                : Number(
                                                    event
                                                      .target
                                                      .value,
                                                  ),
                                          },
                                      }
                                    : current,
                              )
                          }
                        />

                        <FormControlLabel
                          control={
                            <Switch
                              checked={
                                draft
                                  .scoringProfile
                                  .allowNegativeScores
                              }
                              disabled={
                                !editable
                              }
                              onChange={
                                event =>
                                  setDraft(
                                    current =>
                                      current
                                        ? {
                                            ...current,
                                            scoringProfile:
                                              {
                                                ...current
                                                  .scoringProfile,
                                                allowNegativeScores:
                                                  event
                                                    .target
                                                    .checked,
                                              },
                                          }
                                        : current,
                                  )
                              }
                            />
                          }
                          label="Allow negative scores"
                        />
                      </Box>

                      <Divider />

                      <Typography
                        variant="subtitle1"
                        style={{ fontWeight: 700 }}
                      >
                        Score-bearing nodes
                      </Typography>

                      {draft.scoringProfile
                        .rules.length ===
                        0 && (
                        <Alert severity="info">
                          Mark one or more
                          hierarchy nodes as
                          score bearing to
                          configure scoring
                          rules.
                        </Alert>
                      )}

                      {draft.scoringProfile
                        .rules.map(
                          (
                            rule,
                            ruleIndex,
                          ) => (
                            <Paper
                              variant="outlined"
                              key={
                                rule.nodeKey ||
                                ruleIndex
                              }
                              sx={{ p: 2 }}
                            >
                              <Typography
                                style={{ fontWeight:
                                  700
                                 }}
                                sx={{
                                  mb: 2,
                                }}
                              >
                                {
                                  rule.nodeKey
                                }
                              </Typography>

                              <Box
                                sx={{
                                  display:
                                    'grid',
                                  gridTemplateColumns:
                                    {
                                      xs: '1fr 1fr',
                                      lg: 'repeat(5, minmax(0, 1fr))',
                                    },
                                  gap: 1.5,
                                }}
                              >
                                {[
                                  [
                                    'Met',
                                    'metDelta',
                                  ],
                                  [
                                    'Not met',
                                    'notMetDelta',
                                  ],
                                  [
                                    'Needs evidence',
                                    'needsEvidenceDelta',
                                  ],
                                  [
                                    'N/A',
                                    'notApplicableDelta',
                                  ],
                                ].map(
                                  ([
                                    label,
                                    field,
                                  ]) => (
                                    <TextField
                                      key={
                                        field
                                      }
                                      label={
                                        label
                                      }
                                      type="number"
                                      disabled={
                                        !editable
                                      }
                                      value={
                                        rule[
                                          field as
                                            | 'metDelta'
                                            | 'notMetDelta'
                                            | 'needsEvidenceDelta'
                                            | 'notApplicableDelta'
                                        ]
                                      }
                                      onChange={
                                        event =>
                                          setDraft(
                                            current => {
                                              if (
                                                !current
                                              ) {
                                                return current
                                              }

                                              const rules =
                                                current
                                                  .scoringProfile
                                                  .rules
                                                  .map(
                                                    (
                                                      candidate,
                                                      index,
                                                    ) =>
                                                      index ===
                                                      ruleIndex
                                                        ? {
                                                            ...candidate,
                                                            [field]:
                                                              Number(
                                                                event
                                                                  .target
                                                                  .value,
                                                              ),
                                                          }
                                                        : candidate,
                                                  )

                                              return {
                                                ...current,
                                                scoringProfile:
                                                  {
                                                    ...current
                                                      .scoringProfile,
                                                    rules,
                                                  },
                                              }
                                            },
                                          )
                                      }
                                    />
                                  ),
                                )}

                                <FormControlLabel
                                  control={
                                    <Switch
                                      checked={
                                        rule.isRequiredForCompletion
                                      }
                                      disabled={
                                        !editable
                                      }
                                      onChange={
                                        event =>
                                          setDraft(
                                            current => {
                                              if (
                                                !current
                                              ) {
                                                return current
                                              }

                                              return {
                                                ...current,
                                                scoringProfile:
                                                  {
                                                    ...current
                                                      .scoringProfile,
                                                    rules:
                                                      current
                                                        .scoringProfile
                                                        .rules
                                                        .map(
                                                          (
                                                            candidate,
                                                            index,
                                                          ) =>
                                                            index ===
                                                            ruleIndex
                                                              ? {
                                                                  ...candidate,
                                                                  isRequiredForCompletion:
                                                                    event
                                                                      .target
                                                                      .checked,
                                                                }
                                                              : candidate,
                                                        ),
                                                  },
                                              }
                                            },
                                          )
                                      }
                                    />
                                  }
                                  label="Required"
                                />
                              </Box>
                            </Paper>
                          ),
                        )}
                    </Stack>
                  )}

                  {tab ===
                    'validation' && (
                    <Stack spacing={3}>
                      <Stack
                        direction={{
                          xs: 'column',
                          sm: 'row',
                        }}
                        spacing={1}
                        sx={{
                          justifyContent:
                            'space-between',
                          alignItems: {
                            xs: 'stretch',
                            sm: 'center',
                          },
                        }}
                      >
                        <Box>
                          <Typography
                            variant="h6"
                          >
                            Validation
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            Review structural and
                            scoring integrity
                            before publication.
                          </Typography>
                        </Box>

                        <Stack
                          direction="row"
                          spacing={1}
                        >
                          <Button
                            variant="outlined"
                            startIcon={
                              <VerifiedRoundedIcon />
                            }
                            onClick={() =>
                              void handleValidate()
                            }
                            disabled={busy}
                          >
                            Validate
                          </Button>

                          <Button
                            variant="outlined"
                            onClick={() =>
                              void handlePreview()
                            }
                            disabled={
                              busy ||
                              draft
                                .scoringProfile
                                .method ===
                                'None'
                            }
                          >
                            Preview score
                          </Button>
                        </Stack>
                      </Stack>

                      {localValidation.length >
                        0 && (
                        <Alert severity="warning">
                          <Stack spacing={0.5}>
                            {localValidation.map(
                              item => (
                                <Typography
                                  variant="body2"
                                  key={
                                    item
                                  }
                                >
                                  {item}
                                </Typography>
                              ),
                            )}
                          </Stack>
                        </Alert>
                      )}

                      {validation && (
                        <Alert
                          severity={
                            validation.isValid
                              ? 'success'
                              : 'error'
                          }
                        >
                          <Typography
                            style={{ fontWeight:
                              700
                             }}
                          >
                            {validation.isValid
                              ? 'Framework version is valid.'
                              : 'Framework version requires correction.'}
                          </Typography>

                          {validation.errors.map(
                            item => (
                              <Typography
                                variant="body2"
                                key={
                                  `error-${item}`
                                }
                              >
                                {item}
                              </Typography>
                            ),
                          )}

                          {validation.warnings.map(
                            item => (
                              <Typography
                                variant="body2"
                                key={
                                  `warning-${item}`
                                }
                              >
                                Warning: {item}
                              </Typography>
                            ),
                          )}
                        </Alert>
                      )}

                      {scorePreview && (
                        <Paper
                          variant="outlined"
                          sx={{ p: 2.5 }}
                        >
                          <Typography
                            variant="subtitle1"
                            style={{ fontWeight:
                              700
                             }}
                          >
                            Score preview
                          </Typography>

                          <Stack
                            direction="row"
                            spacing={1}
                            sx={{
                              mt: 1.5,
                              flexWrap:
                                'wrap',
                            }}
                          >
                            <Chip
                              label={`Score ${scorePreview.score}`}
                            />
                            <Chip
                              variant="outlined"
                              label={`Maximum ${scorePreview.maximumScore}`}
                            />
                            <Chip
                              variant="outlined"
                              label={`${scorePreview.resolvedRequiredCount}/${scorePreview.requiredCount} required resolved`}
                            />
                            <Chip
                              color={
                                scorePreview.isComplete
                                  ? 'success'
                                  : 'warning'
                              }
                              label={
                                scorePreview.isComplete
                                  ? 'Complete'
                                  : 'Incomplete'
                              }
                            />
                          </Stack>
                        </Paper>
                      )}

                      <Divider />

                      <Stack
                        direction="row"
                        spacing={1}
                        sx={{
                          alignItems:
                            'center',
                        }}
                      >
                        <HistoryRoundedIcon
                          color="action"
                        />

                        <Typography
                          variant="h6"
                        >
                          Framework history
                        </Typography>
                      </Stack>

                      {auditEvents.length ===
                        0 && (
                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          No framework audit
                          events are available.
                        </Typography>
                      )}

                      <Stack spacing={1}>
                        {auditEvents.map(
                          event => (
                            <Paper
                              key={
                                event.id
                              }
                              variant="outlined"
                              sx={{
                                p: 1.8,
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
                                    style={{ fontWeight:
                                      700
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
                                    Actor:{' '}
                                    {
                                      event.actorOrganizationId ??
                                      event.userId
                                    }{' '}
                                    |{' '}
                                    {
                                      event.accessPath
                                    }
                                    {event.designation
                                      ? ` | ${event.designation}`
                                      : ''}
                                  </Typography>
                                </Box>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {new Date(
                                    event.occurredAtUtc,
                                  ).toLocaleString()}
                                </Typography>
                              </Stack>
                            </Paper>
                          ),
                        )}
                      </Stack>
                    </Stack>
                  )}
                </CardContent>
              </Card>
            )}
          </Stack>
        )}
      </Box>

      <Dialog
        open={createFrameworkOpen}
        onClose={() =>
          setCreateFrameworkOpen(false)
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Create framework
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{ pt: 1 }}
          >
            <TextField
              autoFocus
              label="Framework code"
              value={
                frameworkForm.code
              }
              onChange={event =>
                setFrameworkForm(
                  current => ({
                    ...current,
                    code:
                      event.target.value,
                  }),
                )
              }
            />

            <TextField
              label="Framework name"
              value={
                frameworkForm.name
              }
              onChange={event =>
                setFrameworkForm(
                  current => ({
                    ...current,
                    name:
                      event.target.value,
                  }),
                )
              }
            />

            <TextField
              label="Description"
              multiline
              minRows={3}
              value={
                frameworkForm.description
              }
              onChange={event =>
                setFrameworkForm(
                  current => ({
                    ...current,
                    description:
                      event.target.value,
                  }),
                )
              }
            />

            <Alert severity="info">
              Workspace-created frameworks
              are organization configuration
              content. Authoritative and Arty
              baseline layers cannot be claimed
              from this customer authoring flow.
            </Alert>
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            onClick={() =>
              setCreateFrameworkOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            onClick={() =>
              void handleCreateFramework()
            }
            disabled={
              busy ||
              !frameworkForm.code.trim() ||
              !frameworkForm.name.trim()
            }
          >
            Create
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={createVersionOpen}
        onClose={() =>
          setCreateVersionOpen(false)
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Create framework version
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{ pt: 1 }}
          >
            <TextField
              autoFocus
              label="Version label"
              value={
                versionForm.versionLabel
              }
              onChange={event =>
                setVersionForm(
                  current => ({
                    ...current,
                    versionLabel:
                      event.target.value,
                  }),
                )
              }
            />

            <TextField
              label="Revision"
              value={
                versionForm.revision
              }
              onChange={event =>
                setVersionForm(
                  current => ({
                    ...current,
                    revision:
                      event.target.value,
                  }),
                )
              }
            />

            <TextField
              label="Level"
              value={
                versionForm.level
              }
              onChange={event =>
                setVersionForm(
                  current => ({
                    ...current,
                    level:
                      event.target.value,
                  }),
                )
              }
            />

            <TextField
              label="Profile"
              value={
                versionForm.profile
              }
              onChange={event =>
                setVersionForm(
                  current => ({
                    ...current,
                    profile:
                      event.target.value,
                  }),
                )
              }
            />

            <FormControlLabel
              control={
                <Switch
                  checked={
                    versionForm.cloneSelected
                  }
                  disabled={
                    !selectedVersion
                  }
                  onChange={event =>
                    setVersionForm(
                      current => ({
                        ...current,
                        cloneSelected:
                          event.target
                            .checked,
                      }),
                    )
                  }
                />
              }
              label="Clone the currently selected version"
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            onClick={() =>
              setCreateVersionOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            onClick={() =>
              void handleCreateVersion()
            }
            disabled={
              busy ||
              !versionForm.versionLabel
                .trim() ||
              !versionForm.revision.trim()
            }
          >
            Create draft
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}
