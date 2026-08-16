import {
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  isAxiosError,
} from 'axios'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  Divider,
  FormControlLabel,
  Stack,
  Switch,
  TextField,
  Typography,
} from '@mui/material'

import AddRoundedIcon from
  '@mui/icons-material/AddRounded'
import PolicyRoundedIcon from
  '@mui/icons-material/PolicyRounded'
import DevicesRoundedIcon from
  '@mui/icons-material/DevicesRounded'
import HandshakeRoundedIcon from
  '@mui/icons-material/HandshakeRounded'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

import {
  createInScopeTechnology,
  createServiceAgreement,
  getApplicabilitySettings,
  listInScopeTechnologies,
  listServiceAgreements,
  updateApplicabilitySettings,
  type ApplicabilityCatalogEntryView,
  type ArtifactApplicabilitySettings,
} from '../../services/api/applicability'

type SessionProjection = {
  organizationId?: unknown
  targetOrganizationId?: unknown
  actorOrganizationId?: unknown
  accessPath?: unknown
}

type DraftCatalogEntry = {
  stableKey: string
  name: string
  description: string
}

const emptyCatalogEntry:
  DraftCatalogEntry = {
    stableKey: '',
    name: '',
    description: '',
  }

function stringValue(
  value: unknown,
) {
  return typeof value === 'string'
    ? value
    : ''
}

function targetOrganizationId(
  context: unknown,
) {
  if (
    !context ||
    typeof context !== 'object'
  ) {
    return ''
  }

  const projected =
    context as SessionProjection

  return (
    stringValue(
      projected.targetOrganizationId,
    ) ||
    stringValue(
      projected.organizationId,
    )
  )
}

function catalogSourceType(
  context: unknown,
  targetId: string,
): 'Provider' | 'Organization' {
  if (
    !context ||
    typeof context !== 'object'
  ) {
    return 'Organization'
  }

  const projected =
    context as SessionProjection

  const accessPath =
    stringValue(
      projected.accessPath,
    )

  const actorOrganizationId =
    stringValue(
      projected.actorOrganizationId,
    )

  if (
    accessPath ===
      'ProviderDelegated' &&
    actorOrganizationId &&
    actorOrganizationId !==
      targetId
  ) {
    return 'Provider'
  }

  return 'Organization'
}

function errorMessage(
  caught: unknown,
) {
  if (isAxiosError(caught)) {
    const data =
      caught.response?.data

    if (
      data &&
      typeof data === 'object' &&
      'error' in data &&
      typeof data.error === 'string'
    ) {
      return data.error
    }

    if (caught.message) {
      return caught.message
    }
  }

  if (caught instanceof Error) {
    return caught.message
  }

  return 'The operation could not be completed.'
}

function sourceLabel(
  item:
    ApplicabilityCatalogEntryView,
) {
  if (
    item.isBuiltIn ||
    item.sourceType === 'Arty'
  ) {
    return 'Arty built-in'
  }

  if (
    item.sourceType === 'Provider'
  ) {
    return 'Provider'
  }

  return 'Organization'
}

function CatalogCard({
  title,
  description,
  icon,
  entries,
  emptyMessage,
}: {
  title: string
  description: string
  icon: React.ReactNode
  entries:
    readonly ApplicabilityCatalogEntryView[]
  emptyMessage: string
}) {
  return (
    <Card
      variant="outlined"
      sx={{
        height: '100%',
        borderRadius: 3,
      }}
    >
      <CardContent sx={{ p: 3 }}>
        <Stack
          direction="row"
          spacing={1.5}
          sx={{ alignItems: 'center' }}
        >
          {icon}

          <Box sx={{ minWidth: 0 }}>
            <Typography variant="h6">
              {title}
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
            >
              {description}
            </Typography>
          </Box>

          <Chip
            label={entries.length}
            size="small"
            sx={{ ml: 'auto' }}
          />
        </Stack>

        <Divider sx={{ my: 2.5 }} />

        {entries.length === 0 ? (
          <Typography
            color="text.secondary"
            variant="body2"
          >
            {emptyMessage}
          </Typography>
        ) : (
          <Stack spacing={1.25}>
            {entries.map(item => (
              <Box
                key={item.id}
                sx={{
                  border: 1,
                  borderColor:
                    'divider',
                  borderRadius: 2,
                  p: 1.75,
                }}
              >
                <Stack
                  direction={{
                    xs: 'column',
                    sm: 'row',
                  }}
                  spacing={1}
                  sx={{
                    alignItems: {
                      xs: 'flex-start',
                      sm: 'center',
                    },
                  }}
                >
                  <Box
                    sx={{
                      minWidth: 0,
                      flex: 1,
                    }}
                  >
                    <Typography
                      sx={{ fontWeight: 650 }}
                    >
                      {item.name}
                    </Typography>

                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{
                        overflowWrap:
                          'anywhere',
                      }}
                    >
                      {item.stableKey}
                    </Typography>
                  </Box>

                  <Chip
                    label={sourceLabel(item)}
                    size="small"
                    variant="outlined"
                  />
                </Stack>

                {item.description && (
                  <Typography
                    variant="body2"
                    color="text.secondary"
                    sx={{ mt: 1 }}
                  >
                    {item.description}
                  </Typography>
                )}
              </Box>
            ))}
          </Stack>
        )}
      </CardContent>
    </Card>
  )
}

export default function ApplicabilityPage() {
  const {
    context,
  } = useArtySession()

  const organizationId =
    useMemo(
      () =>
        targetOrganizationId(
          context,
        ),
      [context],
    )

  const sourceType =
    useMemo(
      () =>
        catalogSourceType(
          context,
          organizationId,
        ),
      [
        context,
        organizationId,
      ],
    )

  const canManageCatalog =
    hasPermission(
      context?.permissions,
      artyPermissions
        .applicabilityCatalogManage,
    )

  const canManageSettings =
    hasPermission(
      context?.permissions,
      artyPermissions
        .applicabilitySettingsManage,
    )

  const [technologies, setTechnologies] =
    useState<
      ApplicabilityCatalogEntryView[]
    >([])

  const [
    serviceAgreements,
    setServiceAgreements,
  ] =
    useState<
      ApplicabilityCatalogEntryView[]
    >([])

  const [settings, setSettings] =
    useState<
      ArtifactApplicabilitySettings |
      null
    >(null)

  const [
    technologyDraft,
    setTechnologyDraft,
  ] =
    useState<DraftCatalogEntry>({
      ...emptyCatalogEntry,
    })

  const [
    serviceAgreementDraft,
    setServiceAgreementDraft,
  ] =
    useState<DraftCatalogEntry>({
      ...emptyCatalogEntry,
    })

  const [loading, setLoading] =
    useState(true)

  const [busy, setBusy] =
    useState(false)

  const [error, setError] =
    useState<string | null>(null)

  const [notice, setNotice] =
    useState<string | null>(null)

  const load =
    useCallback(
      async () => {
        if (!organizationId) {
          setLoading(false)
          setError(
            'No target organization is active in the current workspace.',
          )
          return
        }

        setLoading(true)
        setError(null)

        try {
          const [
            technologyItems,
            agreementItems,
            governanceSettings,
          ] =
            await Promise.all([
              listInScopeTechnologies(
                organizationId,
              ),
              listServiceAgreements(
                organizationId,
              ),
              getApplicabilitySettings(
                organizationId,
              ),
            ])

          setTechnologies(
            technologyItems,
          )

          setServiceAgreements(
            agreementItems,
          )

          setSettings(
            governanceSettings,
          )
        } catch (caught) {
          setError(
            errorMessage(caught),
          )
        } finally {
          setLoading(false)
        }
      },
      [organizationId],
    )

  useEffect(() => {
    const timeoutId =
      window.setTimeout(
        () => {
          void load()
        },
        0,
      )

    return () => {
      window.clearTimeout(
        timeoutId,
      )
    }
  }, [load])

  async function createTechnology() {
    if (
      !organizationId ||
      !technologyDraft
        .stableKey
        .trim() ||
      !technologyDraft
        .name
        .trim()
    ) {
      setError(
        'Technology stable key and name are required.',
      )
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      await createInScopeTechnology(
        organizationId,
        {
          sourceType,
          stableKey:
            technologyDraft
              .stableKey
              .trim(),
          name:
            technologyDraft
              .name
              .trim(),
          description:
            technologyDraft
              .description
              .trim() || null,
        },
      )

      setTechnologyDraft({
        ...emptyCatalogEntry,
      })

      await load()

      setNotice(
        'In-scope technology created.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function createAgreement() {
    if (
      !organizationId ||
      !serviceAgreementDraft
        .stableKey
        .trim() ||
      !serviceAgreementDraft
        .name
        .trim()
    ) {
      setError(
        'Service agreement stable key and name are required.',
      )
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      await createServiceAgreement(
        organizationId,
        {
          sourceType,
          stableKey:
            serviceAgreementDraft
              .stableKey
              .trim(),
          name:
            serviceAgreementDraft
              .name
              .trim(),
          description:
            serviceAgreementDraft
              .description
              .trim() || null,
        },
      )

      setServiceAgreementDraft({
        ...emptyCatalogEntry,
      })

      await load()

      setNotice(
        'Service agreement created.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function saveSettings() {
    if (
      !organizationId ||
      !settings
    ) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      const updated =
        await updateApplicabilitySettings(
          organizationId,
          {
            requireTechnologyAssociations:
              settings
                .requireTechnologyAssociations,
            requireServiceAgreementAssociations:
              settings
                .requireServiceAgreementAssociations,
            expectedConcurrencyToken:
              settings
                .concurrencyToken ||
              null,
          },
        )

      setSettings(updated)

      setNotice(
        'Applicability governance settings saved.',
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )

      await load()
    } finally {
      setBusy(false)
    }
  }

  if (loading) {
    return (
      <Box
        sx={{
          minHeight: 320,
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
      <Box>
        <Stack
          direction={{
            xs: 'column',
            md: 'row',
          }}
          spacing={2}
          sx={{
            alignItems: {
              xs: 'flex-start',
              md: 'center',
            },
          }}
        >
          <Box sx={{ flex: 1 }}>
            <Typography
              variant="h4"
              sx={{ fontWeight: 750 }}
            >
              Applicability
            </Typography>

            <Typography
              color="text.secondary"
              sx={{
                mt: 0.75,
                maxWidth: 860,
              }}
            >
              Govern which technology
              categories and service
              agreements can determine
              whether Artifact Definitions
              apply to an assessment.
            </Typography>
          </Box>

          <Chip
            icon={
              <PolicyRoundedIcon />
            }
            label={
              sourceType === 'Provider'
                ? 'Provider delegated catalog'
                : 'Organization catalog'
            }
            variant="outlined"
          />
        </Stack>
      </Box>

      {!canManageCatalog &&
        !canManageSettings && (
          <Alert
            severity="info"
            variant="outlined"
          >
            Applicability catalogs and
            governance settings are read
            only in the current security
            context.
          </Alert>
        )}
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
            lg: 'repeat(2, minmax(0, 1fr))',
          },
          gap: 2.5,
        }}
      >
        <CatalogCard
          title="In-scope technologies"
          description="Applicability categories used to scope evidence requirements. These are separate from Technology Registry product inventory."
          icon={
            <DevicesRoundedIcon
              color="primary"
            />
          }
          entries={technologies}
          emptyMessage="No in-scope technology definitions are available."
        />

        <CatalogCard
          title="Service agreements"
          description="Provider- or organization-defined service relationships used as a hard applicability gate when a definition is restricted."
          icon={
            <HandshakeRoundedIcon
              color="primary"
            />
          }
          entries={
            serviceAgreements
          }
          emptyMessage="No service agreements have been defined."
        />
      </Box>

      {canManageCatalog && (
        <Card
          variant="outlined"
          sx={{ borderRadius: 3 }}
        >
          <CardContent sx={{ p: 3 }}>
            <Typography variant="h6">
              Catalog management
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{ mt: 0.5 }}
            >
              Custom definitions are
              attributed to the active
              organization or delegated
              provider context. Arty
              built-ins remain governed
              by the platform.
            </Typography>

            <Box
              sx={{
                mt: 2.5,
                display: 'grid',
                gridTemplateColumns: {
                  xs: '1fr',
                  xl:
                    'repeat(2, minmax(0, 1fr))',
                },
                gap: 3,
              }}
            >
              <Stack spacing={1.5}>
                <Typography
                  sx={{ fontWeight: 700 }}
                >
                  Add in-scope technology
                </Typography>

                <TextField
                  label="Stable key"
                  value={
                    technologyDraft
                      .stableKey
                  }
                  onChange={event =>
                    setTechnologyDraft(
                      current => ({
                        ...current,
                        stableKey:
                          event.target
                            .value,
                      }),
                    )
                  }
                  disabled={busy}
                  fullWidth
                />

                <TextField
                  label="Name"
                  value={
                    technologyDraft.name
                  }
                  onChange={event =>
                    setTechnologyDraft(
                      current => ({
                        ...current,
                        name:
                          event.target
                            .value,
                      }),
                    )
                  }
                  disabled={busy}
                  fullWidth
                />

                <TextField
                  label="Description"
                  value={
                    technologyDraft
                      .description
                  }
                  onChange={event =>
                    setTechnologyDraft(
                      current => ({
                        ...current,
                        description:
                          event.target
                            .value,
                      }),
                    )
                  }
                  disabled={busy}
                  multiline
                  minRows={2}
                  fullWidth
                />

                <Button
                  variant="contained"
                  startIcon={
                    <AddRoundedIcon />
                  }
                  onClick={() =>
                    void createTechnology()
                  }
                  disabled={busy}
                  sx={{
                    alignSelf:
                      'flex-start',
                  }}
                >
                  Add technology
                </Button>
              </Stack>

              <Stack spacing={1.5}>
                <Typography
                  sx={{ fontWeight: 700 }}
                >
                  Add service agreement
                </Typography>

                <TextField
                  label="Stable key"
                  value={
                    serviceAgreementDraft
                      .stableKey
                  }
                  onChange={event =>
                    setServiceAgreementDraft(
                      current => ({
                        ...current,
                        stableKey:
                          event.target
                            .value,
                      }),
                    )
                  }
                  disabled={busy}
                  fullWidth
                />

                <TextField
                  label="Name"
                  value={
                    serviceAgreementDraft
                      .name
                  }
                  onChange={event =>
                    setServiceAgreementDraft(
                      current => ({
                        ...current,
                        name:
                          event.target
                            .value,
                      }),
                    )
                  }
                  disabled={busy}
                  fullWidth
                />

                <TextField
                  label="Description"
                  value={
                    serviceAgreementDraft
                      .description
                  }
                  onChange={event =>
                    setServiceAgreementDraft(
                      current => ({
                        ...current,
                        description:
                          event.target
                            .value,
                      }),
                    )
                  }
                  disabled={busy}
                  multiline
                  minRows={2}
                  fullWidth
                />

                <Button
                  variant="contained"
                  startIcon={
                    <AddRoundedIcon />
                  }
                  onClick={() =>
                    void createAgreement()
                  }
                  disabled={busy}
                  sx={{
                    alignSelf:
                      'flex-start',
                  }}
                >
                  Add service agreement
                </Button>
              </Stack>
            </Box>
          </CardContent>
        </Card>
      )}

      <Card
        variant="outlined"
        sx={{ borderRadius: 3 }}
      >
        <CardContent sx={{ p: 3 }}>
          <Typography variant="h6">
            Artifact Definition governance
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt: 0.5,
              mb: 2,
              maxWidth: 860,
            }}
          >
            These controls determine
            whether administrators must
            associate published Artifact
            Definitions with technologies,
            service agreements, or both.
            Empty associations never imply
            unrestricted applicability.
          </Typography>

          {settings ? (
            <Stack spacing={1.25}>
              <FormControlLabel
                control={
                  <Switch
                    checked={
                      settings
                        .requireTechnologyAssociations
                    }
                    onChange={event =>
                      setSettings(
                        current =>
                          current
                            ? {
                                ...current,
                                requireTechnologyAssociations:
                                  event
                                    .target
                                    .checked,
                              }
                            : current,
                      )
                    }
                    disabled={
                      !canManageSettings ||
                      busy
                    }
                  />
                }
                label="Require technology associations"
              />

              <FormControlLabel
                control={
                  <Switch
                    checked={
                      settings
                        .requireServiceAgreementAssociations
                    }
                    onChange={event =>
                      setSettings(
                        current =>
                          current
                            ? {
                                ...current,
                                requireServiceAgreementAssociations:
                                  event
                                    .target
                                    .checked,
                              }
                            : current,
                      )
                    }
                    disabled={
                      !canManageSettings ||
                      busy
                    }
                  />
                }
                label="Require service agreement associations"
              />

              {canManageSettings && (
                <Button
                  variant="contained"
                  onClick={() =>
                    void saveSettings()
                  }
                  disabled={busy}
                  sx={{
                    alignSelf:
                      'flex-start',
                    mt: 1,
                  }}
                >
                  Save governance settings
                </Button>
              )}

              {!canManageSettings && (
                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  Your current permission
                  set provides read-only
                  access to these governance
                  settings.
                </Typography>
              )}
            </Stack>
          ) : (
            <Alert severity="warning">
              Applicability governance
              settings are unavailable for
              the current workspace.
            </Alert>
          )}
        </CardContent>
      </Card>
    </Stack>
  )
}