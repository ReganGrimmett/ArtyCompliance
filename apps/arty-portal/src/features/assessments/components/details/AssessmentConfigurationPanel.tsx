import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Autocomplete,
  Box,
  Button,
  Card,
  CardContent,
  Checkbox,
  Chip,
  CircularProgress,
  Divider,
  FormControlLabel,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import BusinessRoundedIcon from '@mui/icons-material/BusinessRounded'
import GroupsRoundedIcon from '@mui/icons-material/GroupsRounded'
import SaveRoundedIcon from '@mui/icons-material/SaveRounded'

import {
  getAssessmentConfiguration,
  listAssessmentAssessorOptions,
  listAssessmentC3PaoOptions,
  replaceAssessmentAssessors,
  updateAssessmentConfiguration,
  type AssessmentC3PaoOption,
  type AssessmentConfiguration,
  type AssessmentDirectoryUser,
} from '../../../../services/api/assessmentConfiguration'

import {
  buildReplaceAssessmentAssessorsRequest,
  buildUpdateAssessmentConfigurationRequest,
  createAssessmentAssessorDrafts,
  createAssessmentConfigurationForm,
  validateAssessmentAssessorDrafts,
  validateAssessmentConfigurationForm,
  type AssessmentAssessorDraft,
  type AssessmentConfigurationFormState,
} from '../../models/assessmentConfigurationModel'

import {
  mergeAssessmentAssessorOptions,
  mergeAssessmentC3PaoOptions,
} from './AssessmentConfigurationPanel.helpers'

type Props = {
  organizationId: string
  assessmentId: string
  canManage: boolean
  isFinalized: boolean
  onChanged:
    () => void | Promise<void>
}

type SaveOperation =
  | 'configuration'
  | 'assessors'
  | null

function errorMessage(
  caught: unknown,
  fallback: string,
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
      fallback
    )
  }

  return caught instanceof Error
    ? caught.message
    : fallback
}

function selectedAssessorOptions(
  drafts: AssessmentAssessorDraft[],
  options: AssessmentDirectoryUser[],
) {
  return drafts.map(
    draft =>
      options.find(
        option =>
          option.userId ===
          draft.userId,
      ) ?? {
        userId:
          draft.userId,
        displayName:
          draft.displayName,
        email:
          draft.email,
        source:
          'CurrentAssignment',
        isActive:
          true,
      },
  )
}

export default function AssessmentConfigurationPanel({
  organizationId,
  assessmentId,
  canManage,
  isFinalized,
  onChanged,
}: Props) {
  const editable =
    canManage &&
    !isFinalized

  const [
    configuration,
    setConfiguration,
  ] =
    useState<
      AssessmentConfiguration | null
    >(null)

  const [
    form,
    setForm,
  ] =
    useState<
      AssessmentConfigurationFormState | null
    >(null)

  const [
    assessorDrafts,
    setAssessorDrafts,
  ] =
    useState<
      AssessmentAssessorDraft[]
    >([])

  const [
    c3PaoOptions,
    setC3PaoOptions,
  ] =
    useState<
      AssessmentC3PaoOption[]
    >([])

  const [
    assessorOptions,
    setAssessorOptions,
  ] =
    useState<
      AssessmentDirectoryUser[]
    >([])

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    directoryBusy,
    setDirectoryBusy,
  ] =
    useState(false)

  const [
    busy,
    setBusy,
  ] =
    useState<
      SaveOperation
    >(null)

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(null)

  const [
    directoryError,
    setDirectoryError,
  ] =
    useState<
      string | null
    >(null)

  const [
    notice,
    setNotice,
  ] =
    useState<
      string | null
    >(null)

  const refreshDirectories =
    useCallback(
      async (
        current:
          AssessmentConfiguration,
      ) => {
        setDirectoryError(
          null,
        )

        if (!editable) {
          setC3PaoOptions(
            mergeAssessmentC3PaoOptions(
              [],
              current,
            ),
          )

          setAssessorOptions(
            mergeAssessmentAssessorOptions(
              [],
              current,
            ),
          )

          return
        }

        setDirectoryBusy(
          true,
        )

        try {
          const [
            c3PaoResult,
            assessorResult,
          ] =
            await Promise.all([
              listAssessmentC3PaoOptions(
                organizationId,
                assessmentId,
              ),
              listAssessmentAssessorOptions(
                organizationId,
                assessmentId,
              ),
            ])

          setC3PaoOptions(
            mergeAssessmentC3PaoOptions(
              c3PaoResult,
              current,
            ),
          )

          setAssessorOptions(
            mergeAssessmentAssessorOptions(
              assessorResult,
              current,
            ),
          )
        }
        catch (caught) {
          setC3PaoOptions(
            mergeAssessmentC3PaoOptions(
              [],
              current,
            ),
          )

          setAssessorOptions(
            mergeAssessmentAssessorOptions(
              [],
              current,
            ),
          )

          setDirectoryError(
            errorMessage(
              caught,
              'Assessment participant directories could not be loaded.',
            ),
          )
        }
        finally {
          setDirectoryBusy(
            false,
          )
        }
      },
      [
        assessmentId,
        editable,
        organizationId,
      ],
    )

  const load =
    useCallback(
      async () => {
        setLoading(true)
        setError(null)
        setNotice(null)

        try {
          const result =
            await getAssessmentConfiguration(
              organizationId,
              assessmentId,
            )

          setConfiguration(
            result,
          )

          setForm(
            createAssessmentConfigurationForm(
              result,
            ),
          )

          setAssessorDrafts(
            createAssessmentAssessorDrafts(
              result,
            ),
          )

          await refreshDirectories(
            result,
          )
        }
        catch (caught) {
          setConfiguration(
            null,
          )

          setForm(
            null,
          )

          setError(
            errorMessage(
              caught,
              'Assessment configuration could not be loaded.',
            ),
          )
        }
        finally {
          setLoading(
            false,
          )
        }
      },
      [
        assessmentId,
        organizationId,
        refreshDirectories,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void load()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      load,
    ],
  )

  const selectedC3Pao =
    form?.c3PaoOrganizationId
      ? (
          c3PaoOptions.find(
            option =>
              option.organizationId ===
              form.c3PaoOrganizationId,
          ) ??
          null
        )
      : null

  const selectedAssessors =
    selectedAssessorOptions(
      assessorDrafts,
      assessorOptions,
    )
  const c3PaoChanged =
    Boolean(
      configuration &&
      form &&
      form.c3PaoOrganizationId !==
        (
          configuration
            .c3PaoOrganizationId ??
          ''
        ),
    )

  function updateDate(
    field:
      | 'tenantReviewDueDate'
      | 'readinessReviewDueDate'
      | 'artifactDueDate'
      | 'assessmentDate',
    value: string,
  ) {
    setForm(
      current =>
        current
          ? {
              ...current,
              [field]:
                value,
            }
          : current,
    )
  }

  async function saveConfiguration() {
    if (
      !configuration ||
      !form ||
      !editable ||
      busy
    ) {
      return
    }

    const validationError =
      validateAssessmentConfigurationForm(
        form,
      )

    if (validationError) {
      setError(
        validationError,
      )

      return
    }

    setBusy(
      'configuration',
    )
    setError(null)
    setNotice(null)

    try {
      const updated =
        await updateAssessmentConfiguration(
          organizationId,
          assessmentId,
          buildUpdateAssessmentConfigurationRequest(
            configuration,
            form,
          ),
        )

      setConfiguration(
        updated,
      )

      setForm(
        createAssessmentConfigurationForm(
          updated,
        ),
      )

      setAssessorDrafts(
        createAssessmentAssessorDrafts(
          updated,
        ),
      )

      await refreshDirectories(
        updated,
      )

      setNotice(
        'Assessment configuration saved.',
      )

      setBusy(null)

      await onChanged()
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
          'Assessment configuration could not be saved.',
        ),
      )
    }
    finally {
      setBusy(null)
    }
  }

  async function saveAssessors() {
    if (
      !configuration ||
      !editable ||
      c3PaoChanged ||
      busy
    ) {
      return
    }

    const validationError =
      validateAssessmentAssessorDrafts(
        assessorDrafts,
      )

    if (validationError) {
      setError(
        validationError,
      )

      return
    }

    setBusy(
      'assessors',
    )
    setError(null)
    setNotice(null)

    try {
      const updated =
        await replaceAssessmentAssessors(
          organizationId,
          assessmentId,
          buildReplaceAssessmentAssessorsRequest(
            configuration,
            assessorDrafts,
          ),
        )

      setConfiguration(
        updated,
      )

      setForm(
        createAssessmentConfigurationForm(
          updated,
        ),
      )

      setAssessorDrafts(
        createAssessmentAssessorDrafts(
          updated,
        ),
      )

      await refreshDirectories(
        updated,
      )

      setNotice(
        'Assessment assessor assignments saved.',
      )

      setBusy(null)

      await onChanged()
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
          'Assessment assessor assignments could not be saved.',
        ),
      )
    }
    finally {
      setBusy(null)
    }
  }

  if (loading) {
    return (
      <Card variant="outlined">
        <CardContent>
          <Box
            sx={{
              display: 'flex',
              justifyContent:
                'center',
              py: 5,
            }}
          >
            <CircularProgress
              size={28}
            />
          </Box>
        </CardContent>
      </Card>
    )
  }

  if (
    !configuration ||
    !form
  ) {
    return (
      <Card variant="outlined">
        <CardContent>
          <Alert severity="error">
            {error ??
              'Assessment configuration is unavailable.'}
          </Alert>
        </CardContent>
      </Card>
    )
  }

  return (
    <Card variant="outlined">
      <CardContent>
        <Stack spacing={3}>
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
                xs: 'flex-start',
                md: 'center',
              },
            }}
          >
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight: 700,
                }}
              >
                Assessment Configuration
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
              >
                Manage assessment milestones, C3PAO assignment, and assessor responsibilities.
              </Typography>
            </Box>

            <Stack
              direction="row"
              spacing={1}
              useFlexGap
            sx={{ flexWrap: 'wrap' }}>
              <Chip
                size="small"
                label={
                  `Version ${configuration.versionNumber}`
                }
              />

              <Chip
                size="small"
                variant="outlined"
                label={
                  configuration.status
                }
              />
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

          {directoryError && (
            <Alert
              severity="warning"
            >
              {directoryError}
            </Alert>
          )}

          {!editable && (
            <Alert severity="info">
              {isFinalized
                ? 'This assessment is finalized. Configuration and assessor assignments are read only until the assessment is reopened.'
                : 'Assessment configuration is read only in the current permission context.'}
            </Alert>
          )}

          <Box>
            <Typography
              variant="subtitle1"
              sx={{
                fontWeight: 700,
                mb: 0.5,
              }}
            >
              Assessment Milestones
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mb: 2,
              }}
            >
              Milestones follow Tenant Review, Readiness Review, Artifact Due, then Assessment Date.
            </Typography>

            <Box
              sx={{
                display: 'grid',
                gridTemplateColumns: {
                  xs:
                    'minmax(0, 1fr)',
                  md:
                    'repeat(2, minmax(0, 1fr))',
                  xl:
                    'repeat(4, minmax(0, 1fr))',
                },
                gap: 2,
              }}
            >
              <TextField
                label="Tenant Review Due Date"
                type="date"
                value={
                  form.tenantReviewDueDate
                }
                disabled={
                  !editable ||
                  busy !== null
                }
                onChange={event =>
                  updateDate(
                    'tenantReviewDueDate',
                    event.target.value,
                  )
                }
                slotProps={{
                  inputLabel: {
                    shrink: true,
                  },
                }}
              />

              <TextField
                label="Readiness Review Due Date"
                type="date"
                value={
                  form.readinessReviewDueDate
                }
                disabled={
                  !editable ||
                  busy !== null
                }
                onChange={event =>
                  updateDate(
                    'readinessReviewDueDate',
                    event.target.value,
                  )
                }
                slotProps={{
                  inputLabel: {
                    shrink: true,
                  },
                }}
              />

              <TextField
                label="Artifact Due Date"
                type="date"
                value={
                  form.artifactDueDate
                }
                disabled={
                  !editable ||
                  busy !== null
                }
                onChange={event =>
                  updateDate(
                    'artifactDueDate',
                    event.target.value,
                  )
                }
                slotProps={{
                  inputLabel: {
                    shrink: true,
                  },
                }}
              />

              <TextField
                label="Assessment Date"
                type="date"
                value={
                  form.assessmentDate
                }
                disabled={
                  !editable ||
                  busy !== null
                }
                onChange={event =>
                  updateDate(
                    'assessmentDate',
                    event.target.value,
                  )
                }
                slotProps={{
                  inputLabel: {
                    shrink: true,
                  },
                }}
              />
            </Box>
          </Box>

          <Divider />

          <Stack spacing={2}>
            <Stack
              direction="row"
              spacing={1}
              sx={{
                alignItems:
                  'center',
              }}
            >
              <BusinessRoundedIcon
                fontSize="small"
              />

              <Box>
                <Typography
                  variant="subtitle1"
                  sx={{
                    fontWeight: 700,
                  }}
                >
                  C3PAO Assignment
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  C3PAO choices are restricted to active Provider relationships for this organization.
                </Typography>
              </Box>
            </Stack>

            <Autocomplete
              options={
                c3PaoOptions
              }
              value={
                selectedC3Pao
              }
              loading={
                directoryBusy
              }
              disabled={
                !editable ||
                busy !== null
              }
              getOptionLabel={
                option =>
                  option.name
              }
              isOptionEqualToValue={(
                option,
                value,
              ) =>
                option.organizationId ===
                value.organizationId
              }
              onChange={(
                _,
                option,
              ) =>
                setForm(
                  current =>
                    current
                      ? {
                          ...current,
                          c3PaoOrganizationId:
                            option
                              ?.organizationId ??
                            '',
                        }
                      : current,
                )
              }
              renderInput={
                parameters => (
                  <TextField
                    {...parameters}
                    label="Assigned C3PAO"
                    placeholder="Select an active C3PAO relationship"
                  />
                )
              }
              sx={{
                maxWidth: 720,
              }}
            />

            {c3PaoChanged && (
              <Alert severity="warning">
                Save the C3PAO change before editing assessor assignments. The assessor directory is scoped to the currently saved C3PAO. If existing assessors are not eligible for the new C3PAO, restore the current selection, remove those assessors, save the assessor assignments, then change the C3PAO.
              </Alert>
            )}

            {editable && (
              <Box>
                <Button
                  variant="contained"
                  startIcon={
                    busy ===
                    'configuration'
                      ? (
                          <CircularProgress
                            size={16}
                            color="inherit"
                          />
                        )
                      : (
                          <SaveRoundedIcon />
                        )
                  }
                  disabled={
                    busy !== null
                  }
                  onClick={() =>
                    void saveConfiguration()
                  }
                >
                  Save Configuration
                </Button>
              </Box>
            )}
          </Stack>

          <Divider />

          <Stack spacing={2}>
            <Stack
              direction="row"
              spacing={1}
              sx={{
                alignItems:
                  'center',
              }}
            >
              <GroupsRoundedIcon
                fontSize="small"
              />

              <Box>
                <Typography
                  variant="subtitle1"
                  sx={{
                    fontWeight: 700,
                  }}
                >
                  Assessors
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Assign eligible assessors and designate at most one active Lead assessor.
                </Typography>
              </Box>
            </Stack>

            <Autocomplete
              multiple
              filterSelectedOptions
              disableCloseOnSelect
              options={
                assessorOptions
              }
              value={
                selectedAssessors
              }
              loading={
                directoryBusy
              }
              disabled={
                !editable ||
                c3PaoChanged ||
                busy !== null
              }
              getOptionLabel={
                option =>
                  option.email
                    ? `${option.displayName} (${option.email})`
                    : option.displayName
              }
              isOptionEqualToValue={(
                option,
                value,
              ) =>
                option.userId ===
                value.userId
              }
              onChange={(
                _,
                selected,
              ) => {
                setAssessorDrafts(
                  selected.map(
                    option => {
                      const existing =
                        assessorDrafts.find(
                          assessor =>
                            assessor.userId ===
                            option.userId,
                        )

                      return {
                        userId:
                          option.userId,
                        displayName:
                          option.displayName,
                        email:
                          option.email,
                        isLead:
                          existing
                            ?.isLead ??
                          false,
                      }
                    },
                  ),
                )
              }}
              renderInput={
                parameters => (
                  <TextField
                    {...parameters}
                    label="Assigned Assessors"
                    placeholder={
                      assessorDrafts.length > 0
                        ? ''
                        : 'Select eligible assessors'
                    }
                  />
                )
              }
            />

            {assessorDrafts.length ===
              0 && (
              <Alert severity="info">
                No assessors are currently assigned.
              </Alert>
            )}

            {assessorDrafts.length >
              0 && (
              <Stack spacing={1}>
                {assessorDrafts.map(
                  assessor => (
                    <Box
                      key={
                        assessor.userId
                      }
                      sx={{
                        display:
                          'flex',
                        flexDirection: {
                          xs:
                            'column',
                          sm:
                            'row',
                        },
                        gap: 1.5,
                        alignItems: {
                          xs:
                            'flex-start',
                          sm:
                            'center',
                        },
                        justifyContent:
                          'space-between',
                        border:
                          '1px solid',
                        borderColor:
                          'divider',
                        borderRadius: 1.5,
                        px: 2,
                        py: 1.5,
                      }}
                    >
                      <Box
                        sx={{
                          minWidth: 0,
                        }}
                      >
                        <Stack
                          direction="row"
                          spacing={1}
                          useFlexGap
                          sx={{ flexWrap: 'wrap', alignItems: 'center' }}
                        >
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight: 700,
                            }}
                          >
                            {
                              assessor.displayName
                            }
                          </Typography>

                          {assessor.isLead && (
                            <Chip
                              size="small"
                              label="Lead"
                            />
                          )}
                        </Stack>

                        {assessor.email && (
                          <Typography
                            variant="caption"
                            color="text.secondary"
                          >
                            {
                              assessor.email
                            }
                          </Typography>
                        )}
                      </Box>

                      <FormControlLabel
                        control={
                          <Checkbox
                            checked={
                              assessor.isLead
                            }
                            disabled={
                              !editable ||
                              c3PaoChanged ||
                              busy !== null
                            }
                            onChange={
                              event => {
                                const checked =
                                  event
                                    .target
                                    .checked

                                setAssessorDrafts(
                                  current =>
                                    current.map(
                                      item => {
                                        if (
                                          item.userId ===
                                          assessor.userId
                                        ) {
                                          return {
                                            ...item,
                                            isLead:
                                              checked,
                                          }
                                        }

                                        return checked
                                          ? {
                                              ...item,
                                              isLead:
                                                false,
                                            }
                                          : item
                                      },
                                    ),
                                )
                              }
                            }
                          />
                        }
                        label="Lead assessor"
                      />
                    </Box>
                  ),
                )}
              </Stack>
            )}

            {editable && (
              <Box>
                <Button
                  variant="contained"
                  startIcon={
                    busy ===
                    'assessors'
                      ? (
                          <CircularProgress
                            size={16}
                            color="inherit"
                          />
                        )
                      : (
                          <SaveRoundedIcon />
                        )
                  }
                  disabled={
                    busy !== null ||
                    c3PaoChanged
                  }
                  onClick={() =>
                    void saveAssessors()
                  }
                >
                  Save Assessors
                </Button>
              </Box>
            )}
          </Stack>
        </Stack>
      </CardContent>
    </Card>
  )
}