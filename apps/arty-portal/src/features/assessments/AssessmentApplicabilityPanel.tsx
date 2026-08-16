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
  Checkbox,
  Chip,
  CircularProgress,
  Divider,
  FormControlLabel,
  Radio,
  RadioGroup,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import DevicesRoundedIcon from
  '@mui/icons-material/DevicesRounded'
import HandshakeRoundedIcon from
  '@mui/icons-material/HandshakeRounded'
import TuneRoundedIcon from
  '@mui/icons-material/TuneRounded'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

import {
  clearRequirementTechnologyOverride,
  getRequirementTechnologyOverride,
  listAssessmentServiceAgreementScope,
  listAssessmentTechnologyScope,
  listInScopeTechnologies,
  listServiceAgreements,
  replaceAssessmentServiceAgreementScope,
  replaceAssessmentTechnologyScope,
  setRequirementTechnologyOverride,
  type ApplicabilityCatalogEntryView,
  type AssessmentTechnologyScopeSelection,
  type RequirementTechnologyScopeSelection,
} from '../../services/api/applicability'

import type {
  AssessmentExecutionWorkspace,
} from '../../services/api/assessmentExecution'

import {
  isApplicabilityNode,
} from './assessmentApplicabilityModel'

type AssessmentExecutionNode =
  AssessmentExecutionWorkspace[
    'nodes'
  ][number]

type ScopeDraft = {
  isInScope: boolean
  scopeReason: string
}

type Props = {
  organizationId: string
  assessmentId: string
  assessmentConcurrencyToken: string
  isFinalized: boolean
  selectedNode:
    AssessmentExecutionNode |
    null
  onChanged: (
    preferredNodeId?:
      string |
      null,
  ) => Promise<void>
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
    : 'The applicability operation could not be completed.'
}

function scopeRecord(
  selections:
    readonly AssessmentTechnologyScopeSelection[],
) {
  const result:
    Record<string, ScopeDraft> = {}

  for (const selection of selections) {
    result[
      selection
        .inScopeTechnologyDefinitionId
    ] = {
      isInScope:
        selection.isInScope,
      scopeReason:
        selection.scopeReason ?? '',
    }
  }

  return result
}

function requirementScopeRecord(
  selections:
    readonly RequirementTechnologyScopeSelection[],
) {
  const result:
    Record<string, ScopeDraft> = {}

  for (const selection of selections) {
    result[
      selection
        .inScopeTechnologyDefinitionId
    ] = {
      isInScope:
        selection.isInScope,
      scopeReason:
        selection.scopeReason ?? '',
    }
  }

  return result
}

function selectedTechnologyIds(
  catalog:
    readonly ApplicabilityCatalogEntryView[],
  scope:
    Record<string, ScopeDraft>,
) {
  return catalog
    .filter(
      item =>
        scope[item.id]
          ?.isInScope === true,
    )
    .map(item => item.id)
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

function ScopeTechnologyList({
  catalog,
  scope,
  disabled,
  onChange,
}: {
  catalog:
    readonly ApplicabilityCatalogEntryView[]
  scope:
    Record<string, ScopeDraft>
  disabled: boolean
  onChange: (
    id: string,
    patch:
      Partial<ScopeDraft>,
  ) => void
}) {
  if (catalog.length === 0) {
    return (
      <Typography
        variant="body2"
        color="text.secondary"
      >
        No in-scope technology
        definitions are available.
      </Typography>
    )
  }

  return (
    <Stack spacing={1.25}>
      {catalog.map(item => {
        const current =
          scope[item.id] ?? {
            isInScope: false,
            scopeReason: '',
          }

        return (
          <Box
            key={item.id}
            sx={{
              border: 1,
              borderColor: 'divider',
              borderRadius: 2,
              p: 1.5,
            }}
          >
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
              <FormControlLabel
                sx={{
                  flex: 1,
                  m: 0,
                }}
                control={
                  <Checkbox
                    checked={
                      current.isInScope
                    }
                    disabled={disabled}
                    onChange={event =>
                      onChange(
                        item.id,
                        {
                          isInScope:
                            event.target
                              .checked,
                          scopeReason:
                            event.target
                              .checked
                              ? current
                                  .scopeReason
                              : '',
                        },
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
                      flexWrap: 'wrap',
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

              <TextField
                size="small"
                label="Scope reason"
                value={
                  current.scopeReason
                }
                disabled={
                  disabled ||
                  !current.isInScope
                }
                onChange={event =>
                  onChange(
                    item.id,
                    {
                      scopeReason:
                        event.target.value,
                    },
                  )
                }
                sx={{
                  width: {
                    xs: '100%',
                    md: 340,
                  },
                }}
              />
            </Stack>
          </Box>
        )
      })}
    </Stack>
  )
}

export default function AssessmentApplicabilityPanel({
  organizationId,
  assessmentId,
  assessmentConcurrencyToken,
  isFinalized,
  selectedNode,
  onChanged,
}: Props) {
  const {
    context,
  } = useArtySession()

  const canView =
    hasPermission(
      context?.permissions,
      artyPermissions
        .applicabilityView,
    )

  const canManage =
    hasPermission(
      context?.permissions,
      artyPermissions
        .applicabilityScopeManage,
    ) &&
    !isFinalized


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
    technologyScope,
    setTechnologyScope,
  ] =
    useState<
      Record<string, ScopeDraft>
    >({})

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
    requirementMode,
    setRequirementMode,
  ] =
    useState<
      'inherit' |
      'override'
    >('inherit')

  const [
    serverRequirementMode,
    setServerRequirementMode,
  ] =
    useState<
      'inherit' |
      'override'
    >('inherit')

  const [
    requirementScope,
    setRequirementScope,
  ] =
    useState<
      Record<string, ScopeDraft>
    >({})

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    requirementLoading,
    setRequirementLoading,
  ] =
    useState(false)

  const [
    busy,
    setBusy,
  ] =
    useState(false)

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

  const requirementEligible =
    isApplicabilityNode(
      selectedNode,
    )

  const activeTechnologyIds =
    useMemo(
      () =>
        selectedTechnologyIds(
          technologies,
          technologyScope,
        ),
      [
        technologies,
        technologyScope,
      ],
    )

  const requirementTechnologyIds =
    useMemo(
      () =>
        selectedTechnologyIds(
          technologies,
          requirementScope,
        ),
      [
        technologies,
        requirementScope,
      ],
    )

  const loadScope =
    useCallback(
      async () => {
        if (
          !canView ||
          !organizationId ||
          !assessmentId
        ) {
          return
        }

        setLoading(true)
        setError(null)

        try {
          const [
            technologyCatalog,
            agreementCatalog,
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
            technologyCatalog,
          )

          setServiceAgreements(
            agreementCatalog,
          )

          setTechnologyScope(
            scopeRecord(
              assessmentTechnologies,
            ),
          )

          setSelectedServiceAgreements(
            new Set(
              assessmentAgreements.map(
                item =>
                  item
                    .serviceAgreementDefinitionId,
              ),
            ),
          )

          setServiceAgreementReason(
            assessmentAgreements.find(
              item =>
                Boolean(
                  item.scopeReason
                    ?.trim(),
                ),
            )?.scopeReason ?? '',
          )
        } catch (caught) {
          setError(
            operationError(caught),
          )
        } finally {
          setLoading(false)
        }
      },
      [
        assessmentId,
        canView,
        organizationId,
      ],
    )

  const loadRequirement =
    useCallback(
      async () => {
        if (
          !canView ||
          !organizationId ||
          !assessmentId ||
          !selectedNode ||
          !isApplicabilityNode(
            selectedNode,
          )
        ) {
          setRequirementMode(
            'inherit',
          )

          setServerRequirementMode(
            'inherit',
          )

          setRequirementScope({})

          return
        }

        setRequirementLoading(true)

        try {
          const override =
            await getRequirementTechnologyOverride(
              organizationId,
              assessmentId,
              selectedNode
                .assessmentFrameworkNodeId,
            )

          const mode =
            override.hasOverride
              ? 'override'
              : 'inherit'

          setRequirementMode(mode)

          setServerRequirementMode(
            mode,
          )

          setRequirementScope(
            requirementScopeRecord(
              override.technologies,
            ),
          )
        } catch (caught) {
          setError(
            operationError(caught),
          )
        } finally {
          setRequirementLoading(
            false,
          )
        }
      },
      [
        assessmentId,
        canView,
        organizationId,
        selectedNode,
      ],
    )

  useEffect(() => {
    const timeoutId =
      window.setTimeout(
        () => {
          void loadScope()
        },
        0,
      )

    return () => {
      window.clearTimeout(
        timeoutId,
      )
    }
  }, [loadScope])

  useEffect(() => {
    const timeoutId =
      window.setTimeout(
        () => {
          void loadRequirement()
        },
        0,
      )

    return () => {
      window.clearTimeout(
        timeoutId,
      )
    }
  }, [loadRequirement])

  function updateTechnology(
    id: string,
    patch:
      Partial<ScopeDraft>,
  ) {
    setTechnologyScope(
      current => ({
        ...current,
        [id]: {
          isInScope:
            current[id]
              ?.isInScope ?? false,
          scopeReason:
            current[id]
              ?.scopeReason ?? '',
          ...patch,
        },
      }),
    )
  }

  function updateRequirementTechnology(
    id: string,
    patch:
      Partial<ScopeDraft>,
  ) {
    setRequirementScope(
      current => ({
        ...current,
        [id]: {
          isInScope:
            current[id]
              ?.isInScope ?? false,
          scopeReason:
            current[id]
              ?.scopeReason ?? '',
          ...patch,
        },
      }),
    )
  }

  function toggleServiceAgreement(
    id: string,
    checked: boolean,
  ) {
    setSelectedServiceAgreements(
      current => {
        const next =
          new Set(current)

        if (checked) {
          next.add(id)
        } else {
          next.delete(id)
        }

        return next
      },
    )
  }

  async function refreshAfterMutation(
    preferredNodeId?:
      string |
      null,
  ) {

    await onChanged(
      preferredNodeId,
    )

    await loadScope()

    if (
      preferredNodeId &&
      selectedNode &&
      selectedNode
        .assessmentFrameworkNodeId ===
        preferredNodeId
    ) {
      await loadRequirement()
    }
  }

  async function saveTechnologyScope() {
    if (!canManage) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      await replaceAssessmentTechnologyScope(
          organizationId,
          assessmentId,
          {
            expectedAssessmentConcurrencyToken:
              assessmentConcurrencyToken,
            technologies:
              technologies.map(
                item => {
                  const current =
                    technologyScope[
                      item.id
                    ] ?? {
                      isInScope:
                        false,
                      scopeReason:
                        '',
                    }

                  return {
                    inScopeTechnologyDefinitionId:
                      item.id,
                    isInScope:
                      current
                        .isInScope,
                    scopeReason:
                      current
                        .isInScope
                        ? current
                            .scopeReason
                            .trim() ||
                          null
                        : null,
                  }
                },
              ),
          },
        )

      setNotice(
        'Assessment technology scope saved.',
      )

      await refreshAfterMutation(
        selectedNode
          ?.assessmentFrameworkNodeId ??
          null,
      )
    } catch (caught) {
      setError(
        operationError(caught),
      )

      await onChanged(
        selectedNode
          ?.assessmentFrameworkNodeId ??
          null,
      )

      await loadScope()
    } finally {
      setBusy(false)
    }
  }

  async function saveServiceAgreements() {
    if (!canManage) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      await replaceAssessmentServiceAgreementScope(
          organizationId,
          assessmentId,
          {
            expectedAssessmentConcurrencyToken:
              assessmentConcurrencyToken,
            serviceAgreementDefinitionIds:
              Array.from(
                selectedServiceAgreements,
              ),
            scopeReason:
              selectedServiceAgreements
                .size > 0
                ? serviceAgreementReason
                    .trim() ||
                  null
                : null,
          },
        )

      setNotice(
        'Assessment service agreement scope saved.',
      )

      await refreshAfterMutation(
        selectedNode
          ?.assessmentFrameworkNodeId ??
          null,
      )
    } catch (caught) {
      setError(
        operationError(caught),
      )

      await onChanged(
        selectedNode
          ?.assessmentFrameworkNodeId ??
          null,
      )

      await loadScope()
    } finally {
      setBusy(false)
    }
  }

  async function saveRequirementScope() {
    if (
      !canManage ||
      !selectedNode ||
      !requirementEligible
    ) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    const nodeId =
      selectedNode
        .assessmentFrameworkNodeId

    try {
      if (
        requirementMode ===
          'inherit' &&
        serverRequirementMode ===
          'override'
      ) {
        await clearRequirementTechnologyOverride(
            organizationId,
            assessmentId,
            nodeId,
            {
              expectedAssessmentConcurrencyToken:
                assessmentConcurrencyToken,
            },
          )

        setNotice(
          'Requirement technology scope now inherits the assessment baseline.',
        )

        await refreshAfterMutation(
        nodeId,
      )

        return
      }

      if (
        requirementMode ===
          'inherit'
      ) {
        setNotice(
          'Requirement already inherits the assessment technology baseline.',
        )

        return
      }

      await setRequirementTechnologyOverride(
          organizationId,
          assessmentId,
          nodeId,
          {
            expectedAssessmentConcurrencyToken:
              assessmentConcurrencyToken,
            technologies:
              technologies.map(
                item => {
                  const current =
                    requirementScope[
                      item.id
                    ] ?? {
                      isInScope:
                        false,
                      scopeReason:
                        '',
                    }

                  return {
                    inScopeTechnologyDefinitionId:
                      item.id,
                    isInScope:
                      current
                        .isInScope,
                    scopeReason:
                      current
                        .isInScope
                        ? current
                            .scopeReason
                            .trim() ||
                          null
                        : null,
                  }
                },
              ),
          },
        )

      setNotice(
        requirementTechnologyIds
          .length === 0
          ? 'Explicit empty requirement technology override saved.'
          : 'Requirement technology override saved.',
      )

      await refreshAfterMutation(
        nodeId,
      )
    } catch (caught) {
      setError(
        operationError(caught),
      )

      await onChanged(
        nodeId,
      )

      await loadScope()
      await loadRequirement()
    } finally {
      setBusy(false)
    }
  }

  if (!canView) {
    return null
  }

  return (
    <Card
      variant="outlined"
      sx={{
        borderRadius: 3,
      }}
    >
      <CardContent sx={{ p: 3 }}>
        <Stack
          direction={{
            xs: 'column',
            lg: 'row',
          }}
          spacing={2}
          sx={{
            alignItems: {
              xs: 'stretch',
              lg: 'center',
            },
          }}
        >
          <Box sx={{ flex: 1 }}>
            <Stack
              direction="row"
              spacing={1}
              sx={{
                alignItems:
                  'center',
              }}
            >
              <TuneRoundedIcon
                color="primary"
              />

              <Typography
                variant="h6"
                sx={{
                  fontWeight: 750,
                }}
              >
                Scope & applicability
              </Typography>
            </Stack>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt: 0.75,
                maxWidth: 880,
              }}
            >
              Define the assessment
              technology baseline,
              applicable service
              agreements, and any explicit
              requirement-level technology
              exceptions.
            </Typography>
          </Box>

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
                `${activeTechnologyIds.length} technologies`
              }
            />

            <Chip
              size="small"
              variant="outlined"
              label={
                `${selectedServiceAgreements.size} service agreements`
              }
            />

            {isFinalized && (
              <Chip
                size="small"
                color="default"
                label="Finalized - read only"
              />
            )}
          </Stack>
        </Stack>

        {!canManage && (
          <Alert
            severity="info"
            variant="outlined"
            sx={{ mt: 2 }}
          >
            {isFinalized
              ? 'Assessment applicability is read only because this assessment is finalized.'
              : 'Assessment applicability is read only in the current security context.'}
          </Alert>
        )}
        {error && (
          <Alert
            severity="error"
            onClose={() =>
              setError(null)
            }
            sx={{ mt: 2 }}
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
            sx={{ mt: 2 }}
          >
            {notice}
          </Alert>
        )}

        {loading ? (
          <Box
            sx={{
              minHeight: 180,
              display: 'grid',
              placeItems: 'center',
            }}
          >
            <CircularProgress
              size={28}
            />
          </Box>
        ) : (
          <Stack
            spacing={3}
            sx={{ mt: 3 }}
          >
            <Box>
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  alignItems:
                    'center',
                  mb: 1,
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
                  Assessment technology
                  baseline
                </Typography>
              </Stack>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{ mb: 2 }}
              >
                Artifact applicability
                evaluates against these
                assessment-level technology
                selections unless an
                assessable control or
                requirement has an explicit
                override.
              </Typography>

              <ScopeTechnologyList
                catalog={technologies}
                scope={technologyScope}
                disabled={
                  !canManage ||
                  busy
                }
                onChange={
                  updateTechnology
                }
              />

              {canManage && (
                <Button
                  variant="contained"
                  onClick={() =>
                    void saveTechnologyScope()
                  }
                  disabled={busy}
                  sx={{ mt: 2 }}
                >
                  Save technology scope
                </Button>
              )}
            </Box>

            <Divider />

            <Box>
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  alignItems:
                    'center',
                  mb: 1,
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
                  Assessment service
                  agreements
                </Typography>
              </Stack>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{ mb: 2 }}
              >
                When an Artifact Definition
                restricts applicability by
                service agreement, at least
                one selected assessment
                agreement must match. A
                technology match cannot
                bypass this gate.
              </Typography>

              {serviceAgreements.length ===
              0 ? (
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  No service agreement
                  definitions are available
                  for this workspace.
                </Typography>
              ) : (
                <Stack spacing={1}>
                  {serviceAgreements.map(
                    item => (
                      <FormControlLabel
                        key={item.id}
                        sx={{ m: 0 }}
                        control={
                          <Checkbox
                            checked={
                              selectedServiceAgreements
                                .has(
                                  item.id,
                                )
                            }
                            disabled={
                              !canManage ||
                              busy
                            }
                            onChange={
                              event =>
                                toggleServiceAgreement(
                                  item.id,
                                  event
                                    .target
                                    .checked,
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
                    ),
                  )}
                </Stack>
              )}

              <TextField
                label="Scope reason"
                value={
                  serviceAgreementReason
                }
                disabled={
                  !canManage ||
                  busy ||
                  selectedServiceAgreements
                    .size === 0
                }
                onChange={event =>
                  setServiceAgreementReason(
                    event.target.value,
                  )
                }
                multiline
                minRows={2}
                fullWidth
                sx={{
                  mt: 2,
                  maxWidth: 760,
                }}
              />

              {canManage && (
                <Button
                  variant="contained"
                  onClick={() =>
                    void saveServiceAgreements()
                  }
                  disabled={busy}
                  sx={{ mt: 2 }}
                >
                  Save service agreements
                </Button>
              )}
            </Box>

            <Divider />

            <Box>
              <Typography
                variant="subtitle1"
                sx={{
                  fontWeight: 700,
                }}
              >
                Requirement technology
                override
              </Typography>

              {!selectedNode && (
                <Alert
                  severity="info"
                  sx={{ mt: 1.5 }}
                >
                  Select an assessable
                  control or requirement
                  from the framework
                  hierarchy to manage its
                  technology scope.
                </Alert>
              )}

              {selectedNode &&
                !requirementEligible && (
                  <Alert
                    severity="info"
                    sx={{ mt: 1.5 }}
                  >
                    {
                      selectedNode
                        .displayType
                    }{' '}
                    nodes do not support
                    requirement-level
                    technology overrides.
                    Select an assessable
                    Control or Requirement.
                  </Alert>
                )}

              {selectedNode &&
                requirementEligible && (
                  <Stack
                    spacing={2}
                    sx={{ mt: 1.5 }}
                  >
                    <Box>
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight: 700,
                        }}
                      >
                        {selectedNode.code}
                        {' - '}
                        {selectedNode.title}
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {
                          selectedNode
                            .displayType
                        }
                      </Typography>
                    </Box>

                    {requirementLoading ? (
                      <CircularProgress
                        size={24}
                      />
                    ) : (
                      <>
                        <RadioGroup
                          value={
                            requirementMode
                          }
                          onChange={event =>
                            setRequirementMode(
                              event.target
                                .value as
                                | 'inherit'
                                | 'override',
                            )
                          }
                        >
                          <FormControlLabel
                            value="inherit"
                            disabled={
                              !canManage ||
                              busy
                            }
                            control={
                              <Radio />
                            }
                            label="Inherit assessment technology baseline"
                          />

                          <FormControlLabel
                            value="override"
                            disabled={
                              !canManage ||
                              busy
                            }
                            control={
                              <Radio />
                            }
                            label="Use requirement-specific technology scope"
                          />
                        </RadioGroup>

                        {requirementMode ===
                          'inherit' && (
                          <Alert
                            severity="info"
                            variant="outlined"
                          >
                            This node uses the
                            assessment baseline
                            of{' '}
                            <strong>
                              {
                                activeTechnologyIds
                                  .length
                              }
                            </strong>{' '}
                            selected
                            technologies.
                          </Alert>
                        )}

                        {requirementMode ===
                          'override' && (
                          <>
                            <Alert
                              severity={
                                requirementTechnologyIds
                                  .length ===
                                0
                                  ? 'warning'
                                  : 'info'
                              }
                              variant="outlined"
                            >
                              {requirementTechnologyIds
                                .length ===
                              0
                                ? 'No technologies are selected. Saving this state creates an explicit empty override; this requirement will not inherit the assessment technology baseline.'
                                : 'The selected technologies replace the assessment baseline for this requirement.'}
                            </Alert>

                            <ScopeTechnologyList
                              catalog={
                                technologies
                              }
                              scope={
                                requirementScope
                              }
                              disabled={
                                !canManage ||
                                busy
                              }
                              onChange={
                                updateRequirementTechnology
                              }
                            />
                          </>
                        )}

                        {canManage && (
                          <Button
                            variant="contained"
                            onClick={() =>
                              void saveRequirementScope()
                            }
                            disabled={busy}
                            sx={{
                              alignSelf:
                                'flex-start',
                            }}
                          >
                            Save requirement
                            scope
                          </Button>
                        )}
                      </>
                    )}
                  </Stack>
                )}

              {!canManage &&
                selectedNode &&
                requirementEligible && (
                  <Typography
                    variant="caption"
                    color="text.secondary"
                    sx={{
                      display: 'block',
                      mt: 1.5,
                    }}
                  >
                    Your current workspace
                    provides read-only
                    applicability access.
                  </Typography>
                )}
            </Box>
          </Stack>
        )}
      </CardContent>
    </Card>
  )
}