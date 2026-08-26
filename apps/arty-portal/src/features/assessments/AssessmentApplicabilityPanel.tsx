import {
  useCallback,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Checkbox,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  FormControlLabel,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import SettingsRoundedIcon from '@mui/icons-material/SettingsRounded'
import DevicesRoundedIcon from '@mui/icons-material/DevicesRounded'
import HandshakeRoundedIcon from '@mui/icons-material/HandshakeRounded'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  listAssessmentServiceAgreementScope,
  listAssessmentTechnologyScope,
  listInScopeTechnologies,
  listServiceAgreements,
  replaceAssessmentServiceAgreementScope,
  replaceAssessmentTechnologyScope,
  type ApplicabilityCatalogEntryView,
} from '../../services/api/applicability'

type Props = {
  organizationId: string
  assessmentId: string
  assessmentConcurrencyToken: string
  isFinalized: boolean
  onChanged: (
    preferredNodeId?: string | null,
  ) => Promise<void>
}

type TechnologyState = {
  selected: boolean
  reason: string
}

function sourceLabel(
  item: ApplicabilityCatalogEntryView,
) {
  return item.isBuiltIn
    ? 'Arty'
    : item.sourceType
}

export default function AssessmentApplicabilityPanel(
  {
    organizationId,
    assessmentId,
    assessmentConcurrencyToken,
    isFinalized,
    onChanged,
  }: Props,
) {
  const { context } = useArtySession()

  const canView =
    hasPermission(
      context?.permissions,
      artyPermissions.applicabilityView,
    )

  const canManage =
    !isFinalized &&
    hasPermission(
      context?.permissions,
      artyPermissions.applicabilityScopeManage,
    )

  const [open, setOpen] =
    useState(false)

  const [loading, setLoading] =
    useState(false)

  const [saving, setSaving] =
    useState(false)

  const [error, setError] =
    useState<string | null>(null)

  const [message, setMessage] =
    useState<string | null>(null)

  const [technologies, setTechnologies] =
    useState<ApplicabilityCatalogEntryView[]>([])

  const [
    serviceAgreements,
    setServiceAgreements,
  ] =
    useState<ApplicabilityCatalogEntryView[]>([])

  const [
    technologyState,
    setTechnologyState,
  ] =
    useState<Record<string, TechnologyState>>({})

  const [
    selectedServiceAgreements,
    setSelectedServiceAgreements,
  ] =
    useState<Set<string>>(
      () => new Set(),
    )

  const [
    serviceAgreementReason,
    setServiceAgreementReason,
  ] =
    useState('')

  const [
    workingConcurrencyToken,
    setWorkingConcurrencyToken,
  ] =
    useState(assessmentConcurrencyToken)

const load =
    useCallback(
      async () => {
        if (!canView) {
          return
        }

        setLoading(true)
        setError(null)
        setMessage(null)

        try {
          const [
            catalogTechnologies,
            catalogServiceAgreements,
            assessmentTechnologies,
            assessmentAgreements,
          ] =
            await Promise.all([
              listInScopeTechnologies(
                organizationId,
              ),
              listServiceAgreements(
                organizationId,
              ),
              listAssessmentTechnologyScope(
                organizationId,
                assessmentId,
              ),
              listAssessmentServiceAgreementScope(
                organizationId,
                assessmentId,
              ),
            ])

          setTechnologies(
            catalogTechnologies,
          )

          setServiceAgreements(
            catalogServiceAgreements,
          )

          const technologyById:
            Record<string, TechnologyState> = {}

          for (
            const item of
              catalogTechnologies
          ) {
            const existing =
              assessmentTechnologies.find(
                value =>
                  value.inScopeTechnologyDefinitionId ===
                  item.id,
              )

            technologyById[item.id] = {
              selected:
                existing?.isInScope ??
                false,

              reason:
                existing?.scopeReason ??
                '',
            }
          }

          setTechnologyState(
            technologyById,
          )

          setSelectedServiceAgreements(
            new Set(
              assessmentAgreements.map(
                item =>
                  item.serviceAgreementDefinitionId,
              ),
            ),
          )

          setServiceAgreementReason(
            assessmentAgreements[0]
              ?.scopeReason ??
              '',
          )
        }
        catch (caught) {
          setError(
            caught instanceof Error
              ? caught.message
              : 'Scope & Service Agreements could not be loaded.',
          )
        }
        finally {
          setLoading(false)
        }
      },
      [
        assessmentId,
        canView,
        organizationId,
      ],
    )

const selectedTechnologyCount =
    useMemo(
      () =>
        Object.values(
          technologyState,
        ).filter(
          item =>
            item.selected,
        ).length,
      [
        technologyState,
      ],
    )

  function toggleTechnology(
    id: string,
    selected: boolean,
  ) {
    setTechnologyState(
      current => ({
        ...current,
        [id]: {
          selected,
          reason:
            current[id]?.reason ??
            '',
        },
      }),
    )
  }

  function updateTechnologyReason(
    id: string,
    reason: string,
  ) {
    setTechnologyState(
      current => ({
        ...current,
        [id]: {
          selected:
            current[id]?.selected ??
            false,
          reason,
        },
      }),
    )
  }

  function toggleAgreement(
    id: string,
    selected: boolean,
  ) {
    setSelectedServiceAgreements(
      current => {
        const next =
          new Set(current)

        if (selected) {
          next.add(id)
        }
        else {
          next.delete(id)
        }

        return next
      },
    )
  }

  async function save() {
    if (!canManage) {
      return
    }

    setSaving(true)
    setError(null)
    setMessage(null)

    try {
      const technologyResult =
        await replaceAssessmentTechnologyScope(
          organizationId,
          assessmentId,
          {
            expectedAssessmentConcurrencyToken:
              workingConcurrencyToken,

            technologies:
              technologies
                .filter(
                  item =>
                    technologyState[
                      item.id
                    ]?.selected,
                )
                .map(
                  item => ({
                    inScopeTechnologyDefinitionId:
                      item.id,

                    isInScope:
                      true,

                    scopeReason:
                      technologyState[
                        item.id
                      ]?.reason
                        .trim() ||
                      null,
                  }),
                ),
          },
        )

      setWorkingConcurrencyToken(
        technologyResult.concurrencyToken,
      )

      const agreementIds =
        Array.from(
          selectedServiceAgreements,
        ).sort()

      const agreementResult =
        await replaceAssessmentServiceAgreementScope(
          organizationId,
          assessmentId,
          {
            expectedAssessmentConcurrencyToken:
              technologyResult.concurrencyToken,

            serviceAgreementDefinitionIds:
              agreementIds,

            scopeReason:
              agreementIds.length > 0
                ? serviceAgreementReason
                    .trim() ||
                  null
                : null,
          },
        )

      setWorkingConcurrencyToken(
        agreementResult.concurrencyToken,
      )

      setMessage(
        'Scope & Service Agreements saved.',
      )

      await onChanged()
    }
    catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : 'Scope & Service Agreements could not be saved.',
      )
    }
    finally {
      setSaving(false)
    }
  }

  if (!canView) {
    return null
  }

  return (
    <>
      <Button
        variant="outlined"
        startIcon={
          <SettingsRoundedIcon />
        }
        onClick={() => {
          setWorkingConcurrencyToken(
            assessmentConcurrencyToken,
          )
          setOpen(true)
          void load()
        }}
      >
        Scope & Service Agreements
      </Button>

      <Dialog
        open={open}
        onClose={
          saving
            ? undefined
            : () =>
                setOpen(false)
        }
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>
          Scope & Service Agreements
        </DialogTitle>

        <DialogContent dividers>
          <Stack spacing={3}>
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight: 700,
                }}
              >
                Environment scope
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt: 0.5,
                }}
              >
                Select the technologies and
                service agreements that are
                in scope for this assessment.
                Artifact Definition
                applicability is evaluated
                against this assessment level
                environment.
              </Typography>
            </Box>

            {isFinalized && (
              <Alert
                severity="info"
                variant="outlined"
              >
                Finalized assessments are
                read only.
              </Alert>
            )}

            {error && (
              <Alert severity="error">
                {error}
              </Alert>
            )}

            {message && (
              <Alert severity="success">
                {message}
              </Alert>
            )}

            {loading ? (
              <Box
                sx={{
                  minHeight: 220,
                  display: 'grid',
                  placeItems: 'center',
                }}
              >
                <CircularProgress />
              </Box>
            ) : (
              <>
                <Box>
                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{
                      alignItems: 'center',
                      mb: 1.5,
                    }}
                  >
                    <DevicesRoundedIcon
                      color="action"
                    />

                    <Typography
                      variant="subtitle1"
                      sx={{
                        fontWeight: 700,
                      }}
                    >
                      Technologies
                    </Typography>

                    <Chip
                      size="small"
                      variant="outlined"
                      label={
                        `${selectedTechnologyCount} selected`
                      }
                    />
                  </Stack>

                  {technologies.length === 0 ? (
                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      No technology definitions
                      are available.
                    </Typography>
                  ) : (
                    <Stack spacing={1}>
                      {technologies.map(
                        item => {
                          const state =
                            technologyState[
                              item.id
                            ] ?? {
                              selected:
                                false,
                              reason: '',
                            }

                          return (
                            <Paper
                              key={item.id}
                              variant="outlined"
                              sx={{
                                p: 1.5,
                              }}
                            >
                              <FormControlLabel
                                control={
                                  <Checkbox
                                    checked={
                                      state.selected
                                    }
                                    disabled={
                                      !canManage
                                    }
                                    onChange={
                                      event =>
                                        toggleTechnology(
                                          item.id,
                                          event.target.checked,
                                        )
                                    }
                                  />
                                }
                                label={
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
                                      variant="body2"
                                      sx={{
                                        fontWeight:
                                          700,
                                      }}
                                    >
                                      {item.name}
                                    </Typography>

                                    <Chip
                                      size="small"
                                      variant="outlined"
                                      label={
                                        sourceLabel(
                                          item,
                                        )
                                      }
                                    />
                                  </Stack>
                                }
                              />

                              {state.selected && (
                                <TextField
                                  label="Scope reason"
                                  value={
                                    state.reason
                                  }
                                  disabled={
                                    !canManage
                                  }
                                  onChange={
                                    event =>
                                      updateTechnologyReason(
                                        item.id,
                                        event.target.value,
                                      )
                                  }
                                  size="small"
                                  fullWidth
                                  multiline
                                  minRows={2}
                                  sx={{
                                    mt: 1,
                                  }}
                                  slotProps={{
                                    htmlInput: {
                                      maxLength: 4000,
                                    },
                                  }}
                                />
                              )}
                            </Paper>
                          )
                        },
                      )}
                    </Stack>
                  )}
                </Box>

                <Divider />

                <Box>
                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{
                      alignItems: 'center',
                      mb: 1.5,
                    }}
                  >
                    <HandshakeRoundedIcon
                      color="action"
                    />

                    <Typography
                      variant="subtitle1"
                      sx={{
                        fontWeight: 700,
                      }}
                    >
                      Service agreements
                    </Typography>

                    <Chip
                      size="small"
                      variant="outlined"
                      label={
                        `${selectedServiceAgreements.size} selected`
                      }
                    />
                  </Stack>

                  {serviceAgreements.length ===
                  0 ? (
                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      No service agreement
                      definitions are available.
                    </Typography>
                  ) : (
                    <Stack spacing={1}>
                      {serviceAgreements.map(
                        item => (
                          <Paper
                            key={item.id}
                            variant="outlined"
                            sx={{
                              px: 1.5,
                              py: 0.75,
                            }}
                          >
                            <FormControlLabel
                              control={
                                <Checkbox
                                  checked={
                                    selectedServiceAgreements
                                      .has(
                                        item.id,
                                      )
                                  }
                                  disabled={
                                    !canManage
                                  }
                                  onChange={
                                    event =>
                                      toggleAgreement(
                                        item.id,
                                        event.target.checked,
                                      )
                                  }
                                />
                              }
                              label={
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
                                    variant="body2"
                                    sx={{
                                      fontWeight:
                                        700,
                                    }}
                                  >
                                    {item.name}
                                  </Typography>

                                  <Chip
                                    size="small"
                                    variant="outlined"
                                    label={
                                      sourceLabel(
                                        item,
                                      )
                                    }
                                  />
                                </Stack>
                              }
                            />
                          </Paper>
                        ),
                      )}
                    </Stack>
                  )}

                  {selectedServiceAgreements
                    .size > 0 && (
                    <TextField
                      label="Service agreement scope reason"
                      value={
                        serviceAgreementReason
                      }
                      disabled={
                        !canManage
                      }
                      onChange={
                        event =>
                          setServiceAgreementReason(
                            event.target.value,
                          )
                      }
                      multiline
                      minRows={2}
                      fullWidth
                      sx={{
                        mt: 2,
                      }}
                      slotProps={{
                        htmlInput: {
                          maxLength: 4000,
                        },
                      }}
                    />
                  )}
                </Box>
              </>
            )}
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            onClick={() =>
              setOpen(false)
            }
            disabled={saving}
          >
            Close
          </Button>

          {canManage && (
            <Button
              variant="contained"
              onClick={() =>
                void save()
              }
              disabled={
                loading ||
                saving
              }
            >
              {saving
                ? 'Saving...'
                : 'Save configuration'}
            </Button>
          )}
        </DialogActions>
      </Dialog>
    </>
  )
}
