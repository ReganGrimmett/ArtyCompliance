import {
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Box,
  DialogTitle,
  DialogContent,
  DialogActions,
  Dialog,
  Button,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  IconButton,
  MenuItem,
  Paper,
  Stack,
  Tab,
  Tabs,
  TextField,
  Tooltip,
  Typography,
} from '@mui/material'

import AccountTreeRoundedIcon from '@mui/icons-material/AccountTreeRounded'
import AddRoundedIcon from '@mui/icons-material/AddRounded'
import ChevronLeftRoundedIcon from '@mui/icons-material/ChevronLeftRounded'
import MenuOpenRoundedIcon from '@mui/icons-material/MenuOpenRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'

import {
  useSearchParams,
} from 'react-router-dom'

import {
  createFramework,
  getFramework,
  getFrameworkDrilldownNode,
  getFrameworkDrilldownWorkspace,
  listFrameworks,
  type FrameworkDetail,
  type FrameworkDrilldownNodeDetail,
  type FrameworkDrilldownOverview,
  type FrameworkSummary,
} from '../../../../services/api/frameworks'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  frameworkWorkspaceTabLabel,
  frameworkWorkspaceTabs,
  resolveFrameworkWorkspaceTab,
  type FrameworkWorkspaceTab,
} from '../../frameworkWorkspaceRouteModel'

import FrameworkDrilldownOverviewPanel from './drilldown/FrameworkDrilldownOverviewPanel'
import FrameworkDrilldownHierarchyPanel from './drilldown/FrameworkDrilldownHierarchyPanel'
import FrameworkDrilldownRelationshipPanel from './drilldown/FrameworkDrilldownRelationshipPanel'
import FrameworkDrilldownUsagePanel from './drilldown/FrameworkDrilldownUsagePanel'
import FrameworkDrilldownVersionsPanel from './drilldown/FrameworkDrilldownVersionsPanel'
import {
  frameworkVersionSelectorLabel,
  orderedFrameworkVersionPresentations,
} from './drilldown/frameworkVersionPresentation'

import FrameworkLibraryLanding from './FrameworkLibraryLanding'
import FrameworkLifecycleSettings from './FrameworkLifecycleSettings'
import FrameworkLibraryImportDialog from './FrameworkLibraryImportDialog'
function errorMessage(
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
      'Unable to load the Framework workspace.'
    )
  }

  if (
    caught instanceof
    Error
  ) {
    return caught.message
  }

  return 'Unable to load the Framework workspace.'
}

export default function FrameworkWorkspacePage() {
  const {
    context,
  } =
    useArtySession()

  const organizationId =
    context?.targetOrganizationId ??
    ''

  const canManage =
    context?.permissions
      ?.includes(
        'framework.manage',
      ) ??
    false

  const activeAuthoringOrganizationId =
    context?.actorOrganizationId ??
    context?.targetOrganizationId ??
    null

  const [
    searchParams,
    setSearchParams,
  ] =
    useSearchParams()

  const requestedFrameworkId =
    searchParams.get(
      'frameworkId',
    )

  const requestedVersionId =
    searchParams.get(
      'versionId',
    )

  const requestedNodeId =
    searchParams.get(
      'nodeId',
    )

  const activeTab =
    resolveFrameworkWorkspaceTab(
      searchParams.get(
        'tab',
      ),
    )

  const [
    libraryCollapsed,
    setLibraryCollapsed,
  ] =
    useState(
      () =>
        Boolean(
          requestedFrameworkId,
        ),
    )
  const [
    frameworks,
    setFrameworks,
  ] =
    useState<
      FrameworkSummary[]
    >([])

  const [
    registrySearch,
    setRegistrySearch,
  ] =
    useState('')

  const [
    framework,
    setFramework,
  ] =
    useState<
      FrameworkDetail |
      null
    >(null)

  const [
    overview,
    setOverview,
  ] =
    useState<
      FrameworkDrilldownOverview |
      null
    >(null)

  const [
    selectedVersionId,
    setSelectedVersionId,
  ] =
    useState<
      string |
      null
    >(null)

  const [
    selectedNode,
    setSelectedNode,
  ] =
    useState<
      FrameworkDrilldownNodeDetail |
      null
    >(null)

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    nodeLoading,
    setNodeLoading,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(null)

  const [
    refreshKey,
    setRefreshKey,
  ] =
    useState(0)

  const [
    createFrameworkOpen,
    setCreateFrameworkOpen,
  ] =
    useState(false)

  const [
    creatingFramework,
    setCreatingFramework,
  ] =
    useState(false)

  const [
    importFrameworkOpen,
    setImportFrameworkOpen,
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
  const updateUrl =
    useCallback(
      (
        values:
          Record<
            string,
            string |
            null
          >,
      ) => {
        setSearchParams(
          current => {
            const next =
              new URLSearchParams(
                current,
              )

            for (
              const [
                key,
                value,
              ]
              of Object.entries(
                values,
              )
            ) {
              if (value) {
                next.set(
                  key,
                  value,
                )
              }
              else {
                next.delete(
                  key,
                )
              }
            }

            return next
          },
          {
            replace:
              true,
          },
        )
      },
      [
        setSearchParams,
      ],
    )

  useEffect(
    () => {
      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                if (!organizationId) {
                  setFrameworks(
                    [],
                  )
                  setFramework(
                    null,
                  )
                  setOverview(
                    null,
                  )
                  setSelectedNode(
                    null,
                  )
                  setSelectedVersionId(
                    null,
                  )
                  setLoading(
                    false,
                  )
                  return
                }

                setLoading(
                  true,
                )
                setError(
                  null,
                )

                try {
                  const registry =
                    await listFrameworks(
                      organizationId,
                    )

                  if (cancelled) {
                    return
                  }

                  setFrameworks(
                    registry,
                  )

                  const selectedSummary =
                    requestedFrameworkId
                      ? registry.find(
                          item =>
                            item.id ===
                            requestedFrameworkId,
                        ) ??
                        null
                      : null
                  if (!selectedSummary) {
                    setFramework(
                      null,
                    )
                    setOverview(
                      null,
                    )
                    setSelectedNode(
                      null,
                    )
                    setSelectedVersionId(
                      null,
                    )
                    return
                  }

                  const detail =
                    await getFramework(
                      organizationId,
                      selectedSummary.id,
                    )

                  if (cancelled) {
                    return
                  }

                  setFramework(
                    detail,
                  )

                  const requestedVersion =
                    detail.versions.find(
                      version =>
                        version.id ===
                        requestedVersionId,
                    )

                  const preferredVersion =
                    requestedVersion ??
                    detail.versions.find(
                      version =>
                        version.id ===
                        detail.currentPublishedVersionId,
                    ) ??
                    detail.versions.find(
                      version =>
                        version.status ===
                        'Published',
                    ) ??
                    detail.versions[0] ??
                    null

                  const versionId =
                    preferredVersion?.id ??
                    null

                  setSelectedVersionId(
                    versionId,
                  )

                  const nextOverview =
                    await getFrameworkDrilldownWorkspace(
                      organizationId,
                      detail.id,
                      versionId,
                    )

                  if (cancelled) {
                    return
                  }

                  setOverview(
                    nextOverview,
                  )

                  let nextNode:
                    FrameworkDrilldownNodeDetail |
                    null =
                    null

                  if (
                    versionId &&
                    requestedNodeId
                  ) {
                    try {
                      nextNode =
                        await getFrameworkDrilldownNode(
                          organizationId,
                          detail.id,
                          versionId,
                          requestedNodeId,
                        )
                    }
                    catch {
                      nextNode =
                        null
                    }
                  }

                  if (cancelled) {
                    return
                  }

                  setSelectedNode(
                    nextNode,
                  )

                  const nextUrl:
                    Record<
                      string,
                      string |
                      null
                    > =
                    {}

                  if (
                    requestedFrameworkId !==
                    detail.id
                  ) {
                    nextUrl.frameworkId =
                      detail.id
                  }

                  if (
                    requestedVersionId !==
                    versionId
                  ) {
                    nextUrl.versionId =
                      versionId
                  }

                  if (
                    requestedNodeId &&
                    !nextNode
                  ) {
                    nextUrl.nodeId =
                      null
                  }

                  if (
                    Object.keys(
                      nextUrl,
                    ).length >
                    0
                  ) {
                    updateUrl(
                      nextUrl,
                    )
                  }
                }
                catch (caught) {
                  if (!cancelled) {
                    setError(
                      errorMessage(
                        caught,
                      ),
                    )
                  }
                }
                finally {
                  if (!cancelled) {
                    setLoading(
                      false,
                    )
                  }
                }
              }

            void load()
          },
          0,
        )

      return () => {
        cancelled =
          true

        window.clearTimeout(
          timer,
        )
      }
    },
    [
      organizationId,
      refreshKey,
      requestedFrameworkId,
      requestedNodeId,
      requestedVersionId,
      updateUrl,
    ],
  )

  const visibleFrameworks =
    useMemo(
      () => {
        const search =
          registrySearch
            .trim()
            .toLowerCase()

        if (!search) {
          return frameworks
        }

        return frameworks.filter(
          item =>
            item.name
              .toLowerCase()
              .includes(
                search,
              ) ||
            item.code
              .toLowerCase()
              .includes(
                search,
              ),
        )
      },
      [
        frameworks,
        registrySearch,
      ],
    )

  async function selectNode(
    nodeId: string,
  ) {
    if (
      !organizationId ||
      !framework ||
      !selectedVersionId
    ) {
      return
    }

    setNodeLoading(
      true,
    )
    setError(
      null,
    )

    try {
      const node =
        await getFrameworkDrilldownNode(
          organizationId,
          framework.id,
          selectedVersionId,
          nodeId,
        )

      setSelectedNode(
        node,
      )

      updateUrl({
        nodeId:
          nodeId,
      })
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    }
    finally {
      setNodeLoading(
        false,
      )
    }
  }

  function clearNodeSelection() {
    setSelectedNode(
      null,
    )

    updateUrl({
      nodeId:
        null,
    })
  }
  function selectFramework(
    frameworkId: string,
  ) {
    setLibraryCollapsed(
      true,
    )

    updateUrl({
      frameworkId,
      versionId:
        null,
      nodeId:
        null,
    })
  }

  function selectVersion(
    versionId: string,
  ) {
    updateUrl({
      versionId,
      nodeId:
        null,
    })
  }

  function selectTab(
    tab:
      FrameworkWorkspaceTab,
  ) {
    updateUrl({
      tab,
    })
  }

  const isOrganizationConfigurationFramework =
    framework?.layer ===
    'OrganizationConfiguration'

  const canAdministerSelectedFramework =
    Boolean(
      canManage &&
      framework &&
      isOrganizationConfigurationFramework &&
      activeAuthoringOrganizationId &&
      framework.originOrganizationId ===
        activeAuthoringOrganizationId,
    )

  async function handleCreateFramework() {
    if (
      !organizationId ||
      !canManage ||
      creatingFramework
    ) {
      return
    }

    const code =
      frameworkForm.code.trim()

    const name =
      frameworkForm.name.trim()

    if (
      !code ||
      !name
    ) {
      return
    }

    setCreatingFramework(
      true,
    )

    setError(
      null,
    )

    try {
      const created =
        await createFramework(
          organizationId,
          {
            code,
            name,
            description:
              frameworkForm.description
                .trim() ||
              null,
          },
        )

      setCreateFrameworkOpen(
        false,
      )

      setFrameworkForm({
        code: '',
        name: '',
        description: '',
      })

      updateUrl({
        tab:
          'overview',
        frameworkId:
          created.id,
        versionId:
          null,
        nodeId:
          null,
      })

      setRefreshKey(
        current =>
          current +
          1,
      )
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    }
    finally {
      setCreatingFramework(
        false,
      )
    }
  }
  if (loading) {
    return (
      <Box
        sx={{
          minHeight:
            420,
          display:
            'grid',
          placeItems:
            'center',
        }}
      >
        <CircularProgress />
      </Box>
    )
  }

  return (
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
            md:
              'center',
          },
          justifyContent:
            'space-between',
        }}
      >
        <Box>
          <Typography
            variant="h4"
            sx={{
              fontWeight:
                850,
            }}
          >
            Frameworks
          </Typography>

          <Typography
            color="text.secondary"
            sx={{
              mt:
                0.5,
            }}
          >
            Govern Framework versions, authoritative content, hierarchy, relationships, and usage.
          </Typography>
        </Box>

        {canManage && (
          <Button
            variant="contained"
            startIcon={
              <AddRoundedIcon />
            }
            data-testid="create-framework-action"
            onClick={() =>
              setCreateFrameworkOpen(
                true,
              )
            }
          >
            Create Framework
          </Button>
        )}
        <Tooltip title="Refresh Framework workspace">
          <IconButton
            onClick={() =>
              setRefreshKey(
                current =>
                  current +
                  1,
              )
            }
          >
            <RefreshRoundedIcon />
          </IconButton>
        </Tooltip>
      </Stack>

      <Dialog
        open={
          createFrameworkOpen
        }
        onClose={() => {
          if (
            !creatingFramework
          ) {
            setCreateFrameworkOpen(
              false,
            )
          }
        }}
        fullWidth
        maxWidth="sm"
        data-testid="create-framework-dialog"
      >
        <DialogTitle>
          Create Framework
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt: 1,
            }}
          >
            <TextField
              label="Framework Code"
              required
              value={
                frameworkForm.code
              }
              onChange={
                event =>
                  setFrameworkForm(
                    current => ({
                      ...current,
                      code:
                        event.target.value,
                    }),
                  )
              }
              helperText="Stable organization-defined framework identifier."
            />

            <TextField
              label="Framework Name"
              required
              value={
                frameworkForm.name
              }
              onChange={
                event =>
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
              onChange={
                event =>
                  setFrameworkForm(
                    current => ({
                      ...current,
                      description:
                        event.target.value,
                    }),
                  )
              }
            />

            <Alert
              severity="info"
              variant="outlined"
            >
              Frameworks created here are Organization Configuration
              content. Arty-managed and authoritative framework layers
              cannot be created or claimed through this workflow.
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
            disabled={
              creatingFramework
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
              creatingFramework ||
              !frameworkForm.code.trim() ||
              !frameworkForm.name.trim()
            }
          >
            {creatingFramework
              ? 'Creating...'
              : 'Create Framework'}
          </Button>
        </DialogActions>
      </Dialog>
      <FrameworkLibraryImportDialog
        open={
          importFrameworkOpen
        }
        organizationId={
          organizationId
        }
        onClose={() =>
          setImportFrameworkOpen(
            false,
          )
        }
        onImported={
          imported => {
            setImportFrameworkOpen(
              false,
            )

            setSelectedNode(
              null,
            )

            updateUrl({
              tab:
                'overview',
              frameworkId:
                imported.id,
              versionId:
                null,
              nodeId:
                null,
            })

            setRefreshKey(
              current =>
                current +
                1,
            )
          }
        }
      />
      {error && (
        <Alert
          severity="error"
          onClose={() =>
            setError(
              null,
            )
          }
        >
          {error}
        </Alert>
      )}

      {!framework ? (
        <FrameworkLibraryLanding
          key={organizationId}
          items={
            frameworks
          }
          search={
            registrySearch
          }
          onSearchChange={
            setRegistrySearch
          }
          preferenceScope={
            organizationId
          }
          canManage={
            canManage
          }
          onImport={() =>
            setImportFrameworkOpen(
              true,
            )
          }
          onOpen={
            selectFramework
          }
        />
      ) : (      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            lg:
              libraryCollapsed
                ? 'minmax(0,1fr)'
                : 'minmax(240px,300px) minmax(0,1fr)',
          },
          gap:
            2.5,
          alignItems:
            'start',
        }}
      >
        {!libraryCollapsed && (
        <Card
          variant="outlined"
          sx={{
            position: {
              lg:
                'sticky',
            },
            top: {
              lg:
                16,
            },
            maxHeight: {
              lg:
                'calc(100vh - 140px)',
            },
            overflow:
              'hidden',
          }}
        >
          <CardContent>
            <Stack spacing={1.5}>
              <Stack
                direction="row"
                sx={{
                  alignItems:
                    'center',
                  justifyContent:
                    'space-between',
                }}
              >
                <Typography
                  variant="h6"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Framework Library
                </Typography>

                <Stack
                  direction="row"
                  spacing={0.5}
                  sx={{
                    alignItems:
                      'center',
                  }}
                >
                  <Chip
                    size="small"
                    label={
                      frameworks.length
                    }
                  />

                  {framework && (
                    <Tooltip title="Collapse Framework Library">
                      <IconButton
                        size="small"
                        aria-label="Collapse Framework Library"
                        onClick={() =>
                          setLibraryCollapsed(
                            true,
                          )
                        }
                      >
                        <ChevronLeftRoundedIcon />
                      </IconButton>
                    </Tooltip>
                  )}
                </Stack>
              </Stack>

              <TextField
                size="small"
                label="Search Frameworks"
                value={
                  registrySearch
                }
                onChange={
                  event =>
                    setRegistrySearch(
                      event.target.value,
                    )
                }
              />

              <Stack
                spacing={1}
                sx={{
                  overflowY:
                    'auto',
                  pr:
                    0.5,
                }}
              >
                {visibleFrameworks.map(
                  item => {
                    const selected =
                      item.id ===
                      framework?.id

                    return (
                      <Paper
                        key={item.id}
                        variant="outlined"
                        onClick={() =>
                          selectFramework(
                            item.id,
                          )
                        }
                        sx={{
                          p:
                            1.5,
                          cursor:
                            'pointer',
                          borderColor:
                            selected
                              ? 'primary.main'
                              : 'divider',
                          bgcolor:
                            selected
                              ? 'action.selected'
                              : 'transparent',
                          '&:hover': {
                            borderColor:
                              'primary.main',
                          },
                        }}
                      >
                        <Stack
                          direction="row"
                          spacing={1.2}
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
                              minWidth:
                                0,
                            }}
                          >
                            <Typography
                              sx={{
                                fontWeight:
                                  750,
                              }}
                            >
                              {item.name}
                            </Typography>

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              {item.code}
                            </Typography>

                            <Stack
                              direction="row"
                              spacing={0.75}
                              sx={{
                                mt:
                                  0.75,
                                flexWrap:
                                  'wrap',
                              }}
                            >
                              <Chip
                                size="small"
                                variant="outlined"
                                label={item.layer}
                              />

                              {item.isArchived && (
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

                {visibleFrameworks.length ===
                  0 && (
                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    No Frameworks match the current search.
                  </Typography>
                )}
              </Stack>
            </Stack>
          </CardContent>
        </Card>
        )}

        {!framework ||
        !overview ? (
          <Alert
            severity="info"
            variant="outlined"
          >
            Select a Framework to open its workspace.
          </Alert>
        ) : (
          <Stack spacing={2}>
            <Card variant="outlined">
              <CardContent>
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
                      md:
                        'center',
                    },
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
                        flexWrap:
                          'wrap',
                      }}
                    >
                      <Typography
                        variant="h5"
                        sx={{
                          fontWeight:
                            850,
                        }}
                      >
                        {framework.name}
                      </Typography>

                      <Chip
                        size="small"
                        variant="outlined"
                        label={framework.layer}
                      />

                      {overview.version
                        ?.isCurrentPublished && (
                        <Chip
                          size="small"
                          color="success"
                          label="Current"
                        />
                      )}
                    </Stack>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{
                        mt:
                          0.6,
                      }}
                    >
                      {framework.code}
                      {' | '}
                      {overview.version?.versionLabel ??
                        'No version selected'}
                    </Typography>
                  </Box>

                  <Stack
                    direction={{
                      xs:
                        'column',
                      sm:
                        'row',
                    }}
                    spacing={1}
                    sx={{
                      alignItems: {
                        sm:
                          'center',
                      },
                    }}
                  >
                    {libraryCollapsed && (
                      <Button
                        size="small"
                        variant="outlined"
                        startIcon={
                          <MenuOpenRoundedIcon />
                        }
                        onClick={() =>
                          setLibraryCollapsed(
                            false,
                          )
                        }
                      >
                        Framework Library
                      </Button>
                    )}

                    {framework.versions.length >
                      0 && (
                      <TextField
                        select
                        size="small"
                        label="Framework Version"
                        value={
                          selectedVersionId ??
                          ''
                        }
                        onChange={
                          event =>
                            selectVersion(
                              event.target.value,
                            )
                        }
                        sx={{
                          minWidth:
                            260,
                        }}
                      >
                        {orderedFrameworkVersionPresentations(
                        framework,
                      ).map(
                        ({ version }) => (
                            <MenuItem
                              key={version.id}
                              value={version.id}
                            >
                              {frameworkVersionSelectorLabel(
                              framework,
                              version,
                            )}
                            </MenuItem>
                          ),
                        )}
                      </TextField>
                    )}
                  </Stack>
                </Stack>
              </CardContent>

              <Tabs
                value={activeTab}
                onChange={(
                  _,
                  value:
                    FrameworkWorkspaceTab,
                ) =>
                  selectTab(
                    value,
                  )
                }
                variant="scrollable"
                scrollButtons="auto"
                allowScrollButtonsMobile
                aria-label="Framework workspace"
                sx={{
                  px:
                    1,
                  borderTop:
                    1,
                  borderColor:
                    'divider',
                }}
              >
                {frameworkWorkspaceTabs.map(
                  tab => (
                    <Tab
                      key={tab}
                      value={tab}
                      label={
                        frameworkWorkspaceTabLabel(
                          tab,
                        )
                      }
                    />
                  ),
                )}
              </Tabs>
            </Card>

            {nodeLoading && (
              <Alert
                severity="info"
                variant="outlined"
              >
                Loading Framework node...
              </Alert>
            )}

            {activeTab ===
              'overview' && (
              <FrameworkDrilldownOverviewPanel
                overview={overview}
              />
            )}

            {activeTab ===
              'hierarchy' &&
              selectedVersionId && (
              <FrameworkDrilldownHierarchyPanel
                organizationId={
                  organizationId
                }
                frameworkId={
                  framework.id
                }
                versionId={
                  selectedVersionId
                }
                frameworkName={
                  framework.name
                }
                selectedNodeId={
                  selectedNode?.id ??
                  requestedNodeId
                }
                selectedNode={
                  selectedNode
                }
                onClearSelection={
                  clearNodeSelection
                }
                onSelectNode={
                  nodeId =>
                    void selectNode(
                      nodeId,
                    )
                }
              />
            )}

            {activeTab ===
              'relationships' &&
              selectedVersionId && (
              <FrameworkDrilldownRelationshipPanel
                organizationId={
                  organizationId
                }
                frameworkId={
                  framework.id
                }
                versionId={
                  selectedVersionId
                }
                logicalNodeId={
                  selectedNode
                    ?.logicalNodeId ??
                  null
                }
                nodeLabel={
                  selectedNode
                    ? `${selectedNode.code} - ${selectedNode.title}`
                    : null
                }
              />
            )}

            {activeTab ===
              'usage' &&
              selectedVersionId && (
              <FrameworkDrilldownUsagePanel
                organizationId={
                  organizationId
                }
                frameworkId={
                  framework.id
                }
                versionId={
                  selectedVersionId
                }
                logicalNodeId={
                  selectedNode
                    ?.logicalNodeId ??
                  null
                }
                nodeLabel={
                  selectedNode
                    ? `${selectedNode.code} - ${selectedNode.title}`
                    : null
                }
              />
            )}

            {activeTab ===
              'versions' && (
              <FrameworkDrilldownVersionsPanel
                framework={framework}
                selectedVersionId={
                  selectedVersionId
                }
                onSelectVersion={
                  selectVersion
                }
              />
            )}

            {activeTab ===
              'settings' && (
              <FrameworkLifecycleSettings
                organizationId={
                  organizationId
                }
                framework={
                  framework
                }
                canAdminister={
                  canAdministerSelectedFramework
                }
                onDeleted={() => {
                  setSelectedNode(
                    null,
                  )

                  updateUrl({
                    tab:
                      'overview',
                    frameworkId:
                      null,
                    versionId:
                      null,
                    nodeId:
                      null,
                  })

                  setRefreshKey(
                    current =>
                      current +
                      1,
                  )
                }}
                onLifecycleChanged={() => {
                  setRefreshKey(
                    current =>
                      current +
                      1,
                  )
                }}
              />
            )}
          </Stack>
        )}
      </Box>
      )}
    </Stack>
  )
}