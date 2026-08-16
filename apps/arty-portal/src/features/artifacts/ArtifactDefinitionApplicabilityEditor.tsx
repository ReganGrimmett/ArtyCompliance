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
  Card,
  CardContent,
  Checkbox,
  Chip,
  CircularProgress,
  FormControlLabel,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import DevicesRoundedIcon from
  '@mui/icons-material/DevicesRounded'

import HandshakeRoundedIcon from
  '@mui/icons-material/HandshakeRounded'

import {
  getApplicabilitySettings,
  listInScopeTechnologies,
  listServiceAgreements,
  type ApplicabilityCatalogEntryView,
  type ArtifactApplicabilitySettings,
} from '../../services/api/applicability'

import type {
  ArtifactApplicabilityDraft,
  ArtifactApplicabilityMode,
} from '../../services/api/artifactDefinitions'

import {
  effectiveArtifactApplicability,
  validateArtifactApplicability,
} from './artifactDefinitionApplicabilityModel'

type Props = {
  organizationId:
    string |
    null |
    undefined
  applicability:
    ArtifactApplicabilityDraft |
    null |
    undefined
  editable: boolean
  canView: boolean
  onChange: (
    applicability:
      ArtifactApplicabilityDraft,
  ) => void
}

function operationError(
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

    return caught.message
  }

  return caught instanceof Error
    ? caught.message
    : 'Applicability catalogs could not be loaded.'
}

function sourceLabel(
  item:
    ApplicabilityCatalogEntryView,
) {
  if (
    item.isBuiltIn ||
    item.sourceType === 'Arty'
  ) {
    return 'Arty'
  }

  return item.sourceType
}

function CatalogSelection({
  items,
  selectedIds,
  disabled,
  emptyMessage,
  onToggle,
}: {
  items:
    readonly ApplicabilityCatalogEntryView[]
  selectedIds:
    readonly string[]
  disabled: boolean
  emptyMessage: string
  onToggle: (
    id: string,
    checked: boolean,
  ) => void
}) {
  if (items.length === 0) {
    return (
      <Alert
        severity="info"
        variant="outlined"
      >
        {emptyMessage}
      </Alert>
    )
  }

  const selected =
    new Set(selectedIds)

  return (
    <Stack spacing={1}>
      {items.map(item => (
        <Box
          key={item.id}
          sx={{
            border: 1,
            borderColor: 'divider',
            borderRadius: 2,
            px: 1.5,
            py: 0.75,
          }}
        >
          <FormControlLabel
            sx={{
              m: 0,
              width: '100%',
            }}
            control={
              <Checkbox
                checked={
                  selected.has(
                    item.id,
                  )
                }
                disabled={disabled}
                onChange={event =>
                  onToggle(
                    item.id,
                    event.target
                      .checked,
                  )
                }
              />
            }
            label={
              <Stack
                direction={{
                  xs: 'column',
                  sm: 'row',
                }}
                spacing={0.75}
                sx={{
                  alignItems: {
                    xs: 'flex-start',
                    sm: 'center',
                  },
                }}
              >
                <Typography
                  variant="body2"
                  sx={{
                    fontWeight: 700,
                  }}
                >
                  {item.name}
                </Typography>

                <Chip
                  size="small"
                  variant="outlined"
                  label={
                    sourceLabel(item)
                  }
                />
              </Stack>
            }
          />
        </Box>
      ))}
    </Stack>
  )
}

export default function ArtifactDefinitionApplicabilityEditor({
  organizationId,
  applicability,
  editable,
  canView,
  onChange,
}: Props) {
  const current =
    useMemo(
      () =>
        effectiveArtifactApplicability(
          applicability,
        ),
      [applicability],
    )

  const [
    technologies,
    setTechnologies,
  ] =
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

  const [
    settings,
    setSettings,
  ] =
    useState<
      ArtifactApplicabilitySettings |
      null
    >(null)
  const [
    loading,
    setLoading,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const validationErrors =
    useMemo(
      () =>
        validateArtifactApplicability(
          applicability,
          settings ?? undefined,
        ),
      [
        applicability,
        settings,
      ],
    )

  const loadCatalogs =
    useCallback(
      async () => {
        if (
          !organizationId ||
          !canView
        ) {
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
          setSettings(null)

          setError(
            operationError(caught),
          )
        } finally {
          setLoading(false)
        }
      },
      [
        canView,
        organizationId,
      ],
    )

  useEffect(() => {
    const timeoutId =
      window.setTimeout(
        () => {
          void loadCatalogs()
        },
        0,
      )

    return () => {
      window.clearTimeout(
        timeoutId,
      )
    }
  }, [loadCatalogs])

  function setTechnologyMode(
    mode:
      ArtifactApplicabilityMode,
  ) {
    onChange({
      ...current,
      technologyMode: mode,
      technologyDefinitionIds:
        mode === 'Restricted'
          ? current
              .technologyDefinitionIds
          : [],
    })
  }

  function setServiceAgreementMode(
    mode:
      ArtifactApplicabilityMode,
  ) {
    onChange({
      ...current,
      serviceAgreementMode:
        mode,
      serviceAgreementDefinitionIds:
        mode === 'Restricted'
          ? current
              .serviceAgreementDefinitionIds
          : [],
    })
  }

  function toggleTechnology(
    id: string,
    checked: boolean,
  ) {
    const selected =
      new Set(
        current
          .technologyDefinitionIds,
      )

    if (checked) {
      selected.add(id)
    } else {
      selected.delete(id)
    }

    onChange({
      ...current,
      technologyDefinitionIds:
        [...selected],
    })
  }

  function toggleServiceAgreement(
    id: string,
    checked: boolean,
  ) {
    const selected =
      new Set(
        current
          .serviceAgreementDefinitionIds,
      )

    if (checked) {
      selected.add(id)
    } else {
      selected.delete(id)
    }

    onChange({
      ...current,
      serviceAgreementDefinitionIds:
        [...selected],
    })
  }

  return (
    <Card>
      <CardContent sx={{ p: 3 }}>
        <Typography variant="h6">
          Applicability
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt: 0.5,
            maxWidth: 900,
          }}
        >
          Restrict this Artifact
          Definition to explicit
          in-scope technologies,
          service agreements, or
          both. Empty associations
          never imply all.
        </Typography>

        {!applicability && (
          <Alert
            severity="info"
            variant="outlined"
            sx={{ mt: 2 }}
          >
            This version has no
            explicit applicability
            metadata. The Step 174
            publication default is
            Unrestricted for both
            dimensions until an
            explicit restriction is
            configured.
          </Alert>
        )}

        {!canView && (
          <Alert
            severity="warning"
            variant="outlined"
            sx={{ mt: 2 }}
          >
            Your current security
            context does not include
            applicability catalog
            visibility. Existing
            applicability metadata
            remains part of the
            definition but catalog
            associations cannot be
            changed here.
          </Alert>
        )}

        {settings &&
          (
            settings
              .requireTechnologyAssociations ||
            settings
              .requireServiceAgreementAssociations
          ) && (
            <Alert
              severity="info"
              variant="outlined"
              sx={{ mt: 2 }}
            >
              Workspace governance requires{' '}
              {settings
                .requireTechnologyAssociations &&
              settings
                .requireServiceAgreementAssociations
                ? 'technology and service-agreement associations'
                : settings
                    .requireTechnologyAssociations
                  ? 'technology associations'
                  : 'service-agreement associations'}
              . Required dimensions must
              use Restricted mode with
              at least one explicit
              association before the
              definition can satisfy
              publication governance.
            </Alert>
          )}
        {error && (
          <Alert
            severity="error"
            sx={{ mt: 2 }}
          >
            {error}
          </Alert>
        )}

        {validationErrors.map(
          message => (
            <Alert
              key={message}
              severity="warning"
              variant="outlined"
              sx={{ mt: 1.5 }}
            >
              {message}
            </Alert>
          ),
        )}

        {loading ? (
          <Box
            sx={{
              minHeight: 160,
              display: 'grid',
              placeItems: 'center',
            }}
          >
            <CircularProgress
              size={28}
            />
          </Box>
        ) : (
          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: {
                xs: '1fr',
                xl: 'repeat(2, minmax(0, 1fr))',
              },
              gap: 2.5,
              mt: 2.5,
            }}
          >
            <Box>
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  alignItems:
                    'center',
                  mb: 1.5,
                }}
              >
                <DevicesRoundedIcon
                  color="action"
                />

                <Box>
                  <Typography
                    variant="subtitle1"
                    sx={{
                      fontWeight: 700,
                    }}
                  >
                    Technologies
                  </Typography>

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Applicability
                    categories, not
                    Technology Registry
                    inventory records.
                  </Typography>
                </Box>
              </Stack>

              <TextField
                select
                fullWidth
                size="small"
                label="Technology applicability"
                value={
                  current
                    .technologyMode
                }
                disabled={
                  !editable ||
                  !canView
                }
                onChange={event =>
                  setTechnologyMode(
                    event.target
                      .value as
                      ArtifactApplicabilityMode,
                  )
                }
              >
                <MenuItem value="Unrestricted">
                  Unrestricted
                </MenuItem>

                <MenuItem value="Restricted">
                  Restricted
                </MenuItem>
              </TextField>

              {current
                .technologyMode ===
                  'Unrestricted' ? (
                <Alert
                  severity="info"
                  variant="outlined"
                  sx={{ mt: 1.5 }}
                >
                  No technology
                  association gate is
                  applied.
                </Alert>
              ) : (
                <Box sx={{ mt: 1.5 }}>
                  <CatalogSelection
                    items={
                      technologies
                    }
                    selectedIds={
                      current
                        .technologyDefinitionIds
                    }
                    disabled={
                      !editable ||
                      !canView
                    }
                    emptyMessage="No in-scope technology definitions are available. Restricted mode cannot be published until at least one technology is available and selected."
                    onToggle={
                      toggleTechnology
                    }
                  />
                </Box>
              )}
            </Box>

            <Box>
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  alignItems:
                    'center',
                  mb: 1.5,
                }}
              >
                <HandshakeRoundedIcon
                  color="action"
                />

                <Box>
                  <Typography
                    variant="subtitle1"
                    sx={{
                      fontWeight: 700,
                    }}
                  >
                    Service agreements
                  </Typography>

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    A restricted
                    service agreement
                    is a hard
                    applicability gate.
                  </Typography>
                </Box>
              </Stack>

              <TextField
                select
                fullWidth
                size="small"
                label="Service-agreement applicability"
                value={
                  current
                    .serviceAgreementMode
                }
                disabled={
                  !editable ||
                  !canView
                }
                onChange={event =>
                  setServiceAgreementMode(
                    event.target
                      .value as
                      ArtifactApplicabilityMode,
                  )
                }
              >
                <MenuItem value="Unrestricted">
                  Unrestricted
                </MenuItem>

                <MenuItem value="Restricted">
                  Restricted
                </MenuItem>
              </TextField>

              {current
                .serviceAgreementMode ===
                  'Unrestricted' ? (
                <Alert
                  severity="info"
                  variant="outlined"
                  sx={{ mt: 1.5 }}
                >
                  No service-agreement
                  gate is applied.
                </Alert>
              ) : (
                <Box sx={{ mt: 1.5 }}>
                  <CatalogSelection
                    items={
                      serviceAgreements
                    }
                    selectedIds={
                      current
                        .serviceAgreementDefinitionIds
                    }
                    disabled={
                      !editable ||
                      !canView
                    }
                    emptyMessage="No service agreement definitions are available. Restricted mode cannot be published until at least one agreement is available and selected."
                    onToggle={
                      toggleServiceAgreement
                    }
                  />
                </Box>
              )}
            </Box>
          </Box>
        )}
      </CardContent>
    </Card>
  )
}