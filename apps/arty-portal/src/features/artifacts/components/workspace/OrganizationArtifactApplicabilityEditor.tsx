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
  Checkbox,
  Chip,
  CircularProgress,
  FormControl,
  InputLabel,
  ListItemText,
  MenuItem,
  Select,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import EditRoundedIcon from '@mui/icons-material/EditRounded'
import SaveRoundedIcon from '@mui/icons-material/SaveRounded'

import type {
  SelectChangeEvent,
} from '@mui/material/Select'

import type {
  ArtifactApplicabilityDefinition,
} from '../../../../services/api/artifactApplicabilityConfiguration'

import {
  replaceOrganizationArtifactApplicability,
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactApplicabilitySelection,
} from '../../../../services/api/organizationArtifacts'

import {
  ArtifactApplicabilitySettingsService,
} from '../../services/artifactApplicabilitySettingsService'

import {
  buildOrganizationArtifactApplicabilitySelectionInputs,
  countUnavailableArtifactApplicabilitySelections,
  createOrganizationArtifactApplicabilityDraft,
  setOrganizationArtifactApplicabilitySelection,
} from '../../models/organizationArtifactApplicabilityEditorModel'

import type {
  OrganizationArtifactApplicabilityDraft,
} from '../../models/organizationArtifactApplicabilityEditorModel'

type Props = {
  organizationId: string
  artifactId: string
  concurrencyToken: string
  applicability:
    readonly OrganizationArtifactApplicabilitySelection[]
  canManage: boolean
  onSaved:
    () =>
      void |
      Promise<void>
}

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
      'Unable to save Artifact applicability.'
    )
  }

  return caught instanceof
    Error
    ? caught.message
    : 'Unable to save Artifact applicability.'
}

export default function OrganizationArtifactApplicabilityEditor(
  props: Props,
) {
  const [
    definitions,
    setDefinitions,
  ] =
    useState<
      ArtifactApplicabilityDefinition[]
    >([])

  const [
    loading,
    setLoading,
  ] =
    useState(false)

  const [
    loadError,
    setLoadError,
  ] =
    useState<
      string | null
    >(null)

  const [
    editing,
    setEditing,
  ] =
    useState(false)

  const [
    saving,
    setSaving,
  ] =
    useState(false)

  const [
    saveError,
    setSaveError,
  ] =
    useState<
      string | null
    >(null)

  const [
    draft,
    setDraft,
  ] =
    useState<
      OrganizationArtifactApplicabilityDraft
    >({})

  const loadDefinitions =
    useCallback(
      async () => {
        if (
          !props.organizationId
        ) {
          setDefinitions([])
          return
        }

        setLoading(true)
        setLoadError(null)

        try {
          const loaded =
            await ArtifactApplicabilitySettingsService
              .listDefinitions(
                props.organizationId,
                false,
                false,
              )

          setDefinitions(
            loaded,
          )
        } catch (caught) {
          setDefinitions([])

          setLoadError(
            errorMessage(
              caught,
            ),
          )
        } finally {
          setLoading(false)
        }
      },
      [
        props.organizationId,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void loadDefinitions()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      loadDefinitions,
    ],
  )

  const activeDefinitions =
    useMemo(
      () =>
        definitions
          .filter(
            definition =>
              definition.isActive &&
              !definition.isArchived,
          )
          .map(
            definition => ({
              ...definition,
              values:
                definition.values.filter(
                  value =>
                    value.isActive &&
                    !value.isArchived,
                ),
            }),
          )
          .sort(
            (
              left,
              right,
            ) =>
              left.displayOrder -
                right.displayOrder ||
              left.name.localeCompare(
                right.name,
              ),
          ),
      [
        definitions,
      ],
    )

  const unavailableSelectionCount =
    useMemo(
      () =>
        countUnavailableArtifactApplicabilitySelections(
          props.applicability,
          definitions,
        ),
      [
        definitions,
        props.applicability,
      ],
    )

  function beginEditing() {
    setDraft(
      createOrganizationArtifactApplicabilityDraft(
        props.applicability,
      ),
    )

    setSaveError(null)
    setEditing(true)
  }

  function cancelEditing() {
    setEditing(false)
    setSaveError(null)
  }

  function changeSelection(
    definition:
      ArtifactApplicabilityDefinition,
    valueIds:
      readonly string[],
  ) {
    const nextValues =
      definition.selectionMode ===
      'Single'
        ? valueIds.slice(
            0,
            1,
          )
        : valueIds

    setDraft(
      current =>
        setOrganizationArtifactApplicabilitySelection(
          current,
          definition.id,
          nextValues,
        ),
    )
  }

  function handleMultipleChange(
    definition:
      ArtifactApplicabilityDefinition,
    event:
      SelectChangeEvent<string[]>,
  ) {
    const value =
      event.target.value

    changeSelection(
      definition,
      typeof value ===
        'string'
        ? value
            .split(',')
            .filter(Boolean)
        : value,
    )
  }

  async function save() {
    if (
      !props.canManage ||
      saving ||
      unavailableSelectionCount >
        0
    ) {
      return
    }

    setSaving(true)
    setSaveError(null)

    try {
      await replaceOrganizationArtifactApplicability(
        props.organizationId,
        props.artifactId,
        {
          expectedConcurrencyToken:
            props.concurrencyToken,

          selections:
            buildOrganizationArtifactApplicabilitySelectionInputs(
              draft,
            ),
        },
      )

      setEditing(false)

      await props.onSaved()
    } catch (caught) {
      setSaveError(
        errorMessage(
          caught,
        ),
      )
    } finally {
      setSaving(false)
    }
  }

  return (
    <Card variant="outlined">
      <CardContent>
        <Stack spacing={2}>
          <Stack
            direction={{
              xs:
                'column',
              sm:
                'row',
            }}
            spacing={1.5}
            sx={{
              alignItems: {
                xs:
                  'stretch',
                sm:
                  'center',
              },
              justifyContent:
                'space-between',
            }}
          >
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    800,
                }}
              >
                Applicability
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
              >
                Define where this Organization Artifact applies using the reusable fields configured in Artifact Settings.
              </Typography>
            </Box>

            {!editing && (
              <Button
                variant="outlined"
                startIcon={
                  <EditRoundedIcon />
                }
                disabled={
                  !props.canManage ||
                  loading ||
                  Boolean(loadError) ||
                  unavailableSelectionCount >
                    0
                }
                onClick={
                  beginEditing
                }
              >
                Edit Applicability
              </Button>
            )}
          </Stack>

          {loading && (
            <Stack
              direction="row"
              spacing={1}
              sx={{
                alignItems:
                  'center',
              }}
            >
              <CircularProgress
                size={18}
              />

              <Typography
                variant="body2"
                color="text.secondary"
              >
                Loading applicability configuration...
              </Typography>
            </Stack>
          )}

          {loadError && (
            <Alert severity="error">
              {loadError}
            </Alert>
          )}

          {saveError && (
            <Alert severity="error">
              {saveError}
            </Alert>
          )}

          {unavailableSelectionCount >
            0 && (
            <Alert severity="warning">
              This Artifact contains {unavailableSelectionCount} historical applicability selection{unavailableSelectionCount === 1 ? '' : 's'} whose field or value is currently inactive or archived. Historical selections remain visible and cannot be changed until their configuration is reactivated.
            </Alert>
          )}

          {!editing && (
            <>
              {props.applicability.length ===
                0 ? (
                <Alert severity="info">
                  No applicability values are assigned to this Artifact.
                </Alert>
              ) : (
                <Stack spacing={1.5}>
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
                              0.75,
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
              )}
            </>
          )}

          {editing && (
            <Stack spacing={2}>
              {activeDefinitions.length ===
                0 && (
                <Alert severity="info">
                  No active applicability fields are configured. Add fields under Artifact Settings before assigning applicability.
                </Alert>
              )}

              {activeDefinitions.map(
                definition => {
                  const selected =
                    draft[
                      definition.id
                    ] ??
                    []

                  if (
                    definition.selectionMode ===
                    'Multiple'
                  ) {
                    return (
                      <FormControl
                        key={
                          definition.id
                        }
                        fullWidth
                        size="small"
                      >
                        <InputLabel
                          id={
                            `artifact-detail-applicability-${definition.id}`
                          }
                        >
                          {definition.name}
                        </InputLabel>

                        <Select<string[]>
                          labelId={
                            `artifact-detail-applicability-${definition.id}`
                          }
                          multiple
                          label={
                            definition.name
                          }
                          value={
                            selected
                          }
                          onChange={
                            event =>
                              handleMultipleChange(
                                definition,
                                event,
                              )
                          }
                          renderValue={
                            values =>
                              definition.values
                                .filter(
                                  value =>
                                    values.includes(
                                      value.id,
                                    ),
                                )
                                .map(
                                  value =>
                                    value.name,
                                )
                                .join(', ')
                          }
                        >
                          {definition.values.map(
                            value => (
                              <MenuItem
                                key={
                                  value.id
                                }
                                value={
                                  value.id
                                }
                              >
                                <Checkbox
                                  checked={
                                    selected.includes(
                                      value.id,
                                    )
                                  }
                                />

                                <ListItemText
                                  primary={
                                    value.name
                                  }
                                />
                              </MenuItem>
                            ),
                          )}
                        </Select>
                      </FormControl>
                    )
                  }

                  return (
                    <TextField
                      key={
                        definition.id
                      }
                      select
                      fullWidth
                      size="small"
                      label={
                        definition.name
                      }
                      value={
                        selected[0] ??
                        ''
                      }
                      onChange={
                        event =>
                          changeSelection(
                            definition,
                            event.target.value
                              ? [
                                  event.target
                                    .value,
                                ]
                              : [],
                          )
                      }
                    >
                      <MenuItem value="">
                        Not specified
                      </MenuItem>

                      {definition.values.map(
                        value => (
                          <MenuItem
                            key={
                              value.id
                            }
                            value={
                              value.id
                            }
                          >
                            {value.name}
                          </MenuItem>
                        ),
                      )}
                    </TextField>
                  )
                },
              )}

              <Stack
                direction="row"
                spacing={1}
                sx={{
                  justifyContent:
                    'flex-end',
                }}
              >
                <Button
                  disabled={
                    saving
                  }
                  onClick={
                    cancelEditing
                  }
                >
                  Cancel
                </Button>

                <Button
                  variant="contained"
                  startIcon={
                    saving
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
                    saving ||
                    unavailableSelectionCount >
                      0
                  }
                  onClick={() =>
                    void save()
                  }
                >
                  Save Applicability
                </Button>
              </Stack>
            </Stack>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
