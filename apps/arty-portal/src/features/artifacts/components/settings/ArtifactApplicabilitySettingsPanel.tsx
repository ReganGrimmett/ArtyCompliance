import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import {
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
  MenuItem,
  Stack,
  Switch,
  TextField,
  Typography,
} from '@mui/material'

import AddRoundedIcon from '@mui/icons-material/AddRounded'
import EditRoundedIcon from '@mui/icons-material/EditRounded'

import {
  ArtifactApplicabilitySettingsService,
} from '../../services/artifactApplicabilitySettingsService'

import {
  sortArtifactApplicabilityDefinitions,
} from '../../models/artifactApplicabilitySettingsModel'

import type {
  ArtifactApplicabilityDefinition,
  ArtifactApplicabilitySelectionMode,
  ArtifactApplicabilityValue,
} from '../../../../services/api/artifactApplicabilityConfiguration'

type Props = {
  organizationId: string
  canManage: boolean
}

type DefinitionEditor = {
  mode:
    | 'create'
    | 'edit'
  definition:
    ArtifactApplicabilityDefinition | null
  name: string
  description: string
  selectionMode:
    ArtifactApplicabilitySelectionMode
  displayOrder: number
  isActive: boolean
  isArchived: boolean
}

type ValueEditor = {
  mode:
    | 'create'
    | 'edit'
  definition:
    ArtifactApplicabilityDefinition
  value:
    ArtifactApplicabilityValue | null
  name: string
  description: string
  displayOrder: number
  isActive: boolean
  isArchived: boolean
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
      'The applicability configuration operation failed.'
    )
  }

  return caught instanceof
    Error
    ? caught.message
    : 'The applicability configuration operation failed.'
}

export default function ArtifactApplicabilitySettingsPanel(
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
    definitionEditor,
    setDefinitionEditor,
  ] =
    useState<
      DefinitionEditor | null
    >(null)

  const [
    valueEditor,
    setValueEditor,
  ] =
    useState<
      ValueEditor | null
    >(null)

  const load =
    useCallback(
      async () => {
        if (
          !props.organizationId
        ) {
          return
        }

        setLoading(true)
        setError(null)

        try {
          const values =
            await ArtifactApplicabilitySettingsService
              .listDefinitions(
                props.organizationId,
                true,
                true,
              )

          setDefinitions(
            sortArtifactApplicabilityDefinitions(
              values,
            ),
          )
        } catch (caught) {
          setError(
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

  function openCreateDefinition() {
    setDefinitionEditor({
      mode:
        'create',
      definition:
        null,
      name:
        '',
      description:
        '',
      selectionMode:
        'Single',
      displayOrder:
        definitions.length *
        10,
      isActive:
        true,
      isArchived:
        false,
    })

    setError(null)
  }

  function openEditDefinition(
    definition:
      ArtifactApplicabilityDefinition,
  ) {
    setDefinitionEditor({
      mode:
        'edit',
      definition,
      name:
        definition.name,
      description:
        definition.description ??
        '',
      selectionMode:
        definition.selectionMode,
      displayOrder:
        definition.displayOrder,
      isActive:
        definition.isActive,
      isArchived:
        definition.isArchived,
    })

    setError(null)
  }

  function openCreateValue(
    definition:
      ArtifactApplicabilityDefinition,
  ) {
    setValueEditor({
      mode:
        'create',
      definition,
      value:
        null,
      name:
        '',
      description:
        '',
      displayOrder:
        definition.values.length *
        10,
      isActive:
        true,
      isArchived:
        false,
    })

    setError(null)
  }

  function openEditValue(
    definition:
      ArtifactApplicabilityDefinition,
    value:
      ArtifactApplicabilityValue,
  ) {
    setValueEditor({
      mode:
        'edit',
      definition,
      value,
      name:
        value.name,
      description:
        value.description ??
        '',
      displayOrder:
        value.displayOrder,
      isActive:
        value.isActive,
      isArchived:
        value.isArchived,
    })

    setError(null)
  }

  async function saveDefinition() {
    if (
      !definitionEditor ||
      !definitionEditor.name
        .trim() ||
      !props.canManage
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      if (
        definitionEditor.mode ===
        'create'
      ) {
        await ArtifactApplicabilitySettingsService
          .createDefinition(
            props.organizationId,
            {
              name:
                definitionEditor.name
                  .trim(),
              description:
                definitionEditor.description
                  .trim() ||
                null,
              selectionMode:
                definitionEditor
                  .selectionMode,
              displayOrder:
                definitionEditor
                  .displayOrder,
            },
          )
      } else if (
        definitionEditor
          .definition
      ) {
        await ArtifactApplicabilitySettingsService
          .updateDefinition(
            props.organizationId,
            definitionEditor
              .definition.id,
            {
              name:
                definitionEditor.name
                  .trim(),
              description:
                definitionEditor.description
                  .trim() ||
                null,
              selectionMode:
                definitionEditor
                  .selectionMode,
              displayOrder:
                definitionEditor
                  .displayOrder,
              isActive:
                definitionEditor
                  .isArchived
                  ? false
                  : definitionEditor
                      .isActive,
              isArchived:
                definitionEditor
                  .isArchived,
              expectedConcurrencyToken:
                definitionEditor
                  .definition
                  .concurrencyToken,
            },
          )
      }

      setDefinitionEditor(
        null,
      )

      await load()
    } catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    } finally {
      setBusy(false)
    }
  }

  async function saveValue() {
    if (
      !valueEditor ||
      !valueEditor.name
        .trim() ||
      !props.canManage
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      if (
        valueEditor.mode ===
        'create'
      ) {
        await ArtifactApplicabilitySettingsService
          .createValue(
            props.organizationId,
            valueEditor
              .definition.id,
            {
              name:
                valueEditor.name
                  .trim(),
              description:
                valueEditor.description
                  .trim() ||
                null,
              displayOrder:
                valueEditor
                  .displayOrder,
            },
          )
      } else if (
        valueEditor.value
      ) {
        await ArtifactApplicabilitySettingsService
          .updateValue(
            props.organizationId,
            valueEditor
              .definition.id,
            valueEditor.value.id,
            {
              name:
                valueEditor.name
                  .trim(),
              description:
                valueEditor.description
                  .trim() ||
                null,
              displayOrder:
                valueEditor
                  .displayOrder,
              isActive:
                valueEditor
                  .isArchived
                  ? false
                  : valueEditor
                      .isActive,
              isArchived:
                valueEditor
                  .isArchived,
              expectedConcurrencyToken:
                valueEditor.value
                  .concurrencyToken,
            },
          )
      }

      setValueEditor(
        null,
      )

      await load()
    } catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <Stack spacing={2.25}>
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
        <div>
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
            Configure reusable applicability fields and governed values that can later be assigned to Organization Artifacts.
          </Typography>
        </div>

        <Button
          variant="contained"
          startIcon={
            <AddRoundedIcon />
          }
          disabled={
            !props.canManage
          }
          onClick={
            openCreateDefinition
          }
        >
          Add Applicability Field
        </Button>
      </Stack>

      <Alert severity="info">
        Arty generates immutable stable keys automatically. Each field can allow either one value or multiple values. Archived fields and values remain retained for historical integrity.
      </Alert>

      {error && (
        <Alert severity="error">
          {error}
        </Alert>
      )}

      {loading && (
        <Box
          sx={{
            display:
              'flex',
            justifyContent:
              'center',
            py:
              4,
          }}
        >
          <CircularProgress />
        </Box>
      )}

      {!loading &&
        definitions.length ===
          0 && (
        <Alert severity="info">
          No configurable Artifact applicability fields have been created.
        </Alert>
      )}

      {!loading &&
        definitions.map(
          definition => (
            <Card
              key={
                definition.id
              }
              variant="outlined"
            >
              <CardContent>
                <Stack spacing={2}>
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
                    <Box
                      sx={{
                        minWidth:
                          0,
                        flex:
                          1,
                      }}
                    >
                      <Typography
                        variant="subtitle1"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        {definition.name}
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                        sx={{
                          fontFamily:
                            'monospace',
                        }}
                      >
                        {definition.stableKey}
                      </Typography>
                    </Box>

                    <Stack
                      direction="row"
                      spacing={0.75}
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
                          definition.selectionMode ===
                          'Multiple'
                            ? 'Multiple values'
                            : 'Single value'
                        }
                      />

                      <Chip
                        size="small"
                        label={
                          definition.isArchived
                            ? 'Archived'
                            : definition.isActive
                              ? 'Active'
                              : 'Inactive'
                        }
                      />

                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          `Order ${definition.displayOrder}`
                        }
                      />
                    </Stack>
                  </Stack>

                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    {
                      definition.description ||
                      'No description.'
                    }
                  </Typography>

                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{
                      justifyContent:
                        'flex-end',
                    }}
                  >
                    <Button
                      size="small"
                      startIcon={
                        <AddRoundedIcon />
                      }
                      disabled={
                        !props.canManage ||
                        definition.isArchived
                      }
                      onClick={() =>
                        openCreateValue(
                          definition,
                        )
                      }
                    >
                      Add Value
                    </Button>

                    <Button
                      size="small"
                      startIcon={
                        <EditRoundedIcon />
                      }
                      disabled={
                        !props.canManage
                      }
                      onClick={() =>
                        openEditDefinition(
                          definition,
                        )
                      }
                    >
                      Edit Field
                    </Button>
                  </Stack>

                  <Divider />

                  {definition.values.length ===
                    0 ? (
                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      No governed values configured.
                    </Typography>
                  ) : (
                    <Stack spacing={1}>
                      {definition.values.map(
                        value => (
                          <Stack
                            key={
                              value.id
                            }
                            direction={{
                              xs:
                                'column',
                              sm:
                                'row',
                            }}
                            spacing={1}
                            sx={{
                              p:
                                1.25,
                              border:
                                1,
                              borderColor:
                                'divider',
                              borderRadius:
                                1.5,
                              alignItems: {
                                sm:
                                  'center',
                              },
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
                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                {value.name}
                              </Typography>

                              <Typography
                                variant="caption"
                                color="text.secondary"
                                sx={{
                                  fontFamily:
                                    'monospace',
                                }}
                              >
                                {value.stableKey}
                              </Typography>
                            </Box>

                            <Chip
                              size="small"
                              variant="outlined"
                              label={
                                `Order ${value.displayOrder}`
                              }
                            />

                            <Chip
                              size="small"
                              label={
                                value.isArchived
                                  ? 'Archived'
                                  : value.isActive
                                    ? 'Active'
                                    : 'Inactive'
                              }
                            />

                            <Button
                              size="small"
                              disabled={
                                !props.canManage
                              }
                              onClick={() =>
                                openEditValue(
                                  definition,
                                  value,
                                )
                              }
                            >
                              Edit
                            </Button>
                          </Stack>
                        ),
                      )}
                    </Stack>
                  )}
                </Stack>
              </CardContent>
            </Card>
          ),
        )}

      <Dialog
        open={
          Boolean(
            definitionEditor,
          )
        }
        onClose={
          busy
            ? undefined
            : () =>
                setDefinitionEditor(
                  null,
                )
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          {
            definitionEditor?.mode ===
            'edit'
              ? 'Edit Applicability Field'
              : 'Add Applicability Field'
          }
        </DialogTitle>

        <DialogContent>
          {definitionEditor && (
            <Stack
              spacing={2}
              sx={{
                mt:
                  1,
              }}
            >
              <TextField
                required
                fullWidth
                label="Name"
                value={
                  definitionEditor.name
                }
                onChange={event =>
                  setDefinitionEditor({
                    ...definitionEditor,
                    name:
                      event.target.value,
                  })
                }
              />

              <TextField
                select
                fullWidth
                label="Selection Behavior"
                value={
                  definitionEditor
                    .selectionMode
                }
                onChange={event =>
                  setDefinitionEditor({
                    ...definitionEditor,
                    selectionMode:
                      event.target
                        .value as
                        ArtifactApplicabilitySelectionMode,
                  })
                }
              >
                <MenuItem value="Single">
                  Single value
                </MenuItem>

                <MenuItem value="Multiple">
                  Multiple values
                </MenuItem>
              </TextField>

              <TextField
                fullWidth
                type="number"
                label="Display Order"
                value={
                  definitionEditor
                    .displayOrder
                }
                onChange={event =>
                  setDefinitionEditor({
                    ...definitionEditor,
                    displayOrder:
                      Math.max(
                        0,
                        Number(
                          event.target
                            .value,
                        ) ||
                          0,
                      ),
                  })
                }
              />

              <TextField
                fullWidth
                multiline
                minRows={3}
                label="Description"
                value={
                  definitionEditor
                    .description
                }
                onChange={event =>
                  setDefinitionEditor({
                    ...definitionEditor,
                    description:
                      event.target.value,
                  })
                }
              />

              {definitionEditor.mode ===
                'edit' && (
                <>
                  <FormControlLabel
                    control={
                      <Switch
                        checked={
                          definitionEditor
                            .isActive
                        }
                        disabled={
                          definitionEditor
                            .isArchived
                        }
                        onChange={event =>
                          setDefinitionEditor({
                            ...definitionEditor,
                            isActive:
                              event.target
                                .checked,
                          })
                        }
                      />
                    }
                    label="Active"
                  />

                  <FormControlLabel
                    control={
                      <Switch
                        checked={
                          definitionEditor
                            .isArchived
                        }
                        onChange={event =>
                          setDefinitionEditor({
                            ...definitionEditor,
                            isArchived:
                              event.target
                                .checked,
                            isActive:
                              event.target
                                .checked
                                ? false
                                : definitionEditor
                                    .isActive,
                          })
                        }
                      />
                    }
                    label="Archived"
                  />
                </>
              )}

              {definitionEditor
                .definition && (
                <Alert severity="info">
                  Stable identity: {definitionEditor.definition.stableKey}
                </Alert>
              )}
            </Stack>
          )}
        </DialogContent>

        <DialogActions>
          <Button
            disabled={busy}
            onClick={() =>
              setDefinitionEditor(
                null,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              busy ||
              !props.canManage ||
              !definitionEditor?.name
                .trim()
            }
            onClick={() =>
              void saveDefinition()
            }
          >
            Save Field
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={
          Boolean(
            valueEditor,
          )
        }
        onClose={
          busy
            ? undefined
            : () =>
                setValueEditor(
                  null,
                )
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          {
            valueEditor?.mode ===
            'edit'
              ? 'Edit Applicability Value'
              : 'Add Applicability Value'
          }
        </DialogTitle>

        <DialogContent>
          {valueEditor && (
            <Stack
              spacing={2}
              sx={{
                mt:
                  1,
              }}
            >
              <Alert severity="info">
                Field: {valueEditor.definition.name}
              </Alert>

              <TextField
                required
                fullWidth
                label="Value Name"
                value={
                  valueEditor.name
                }
                onChange={event =>
                  setValueEditor({
                    ...valueEditor,
                    name:
                      event.target.value,
                  })
                }
              />

              <TextField
                fullWidth
                type="number"
                label="Display Order"
                value={
                  valueEditor
                    .displayOrder
                }
                onChange={event =>
                  setValueEditor({
                    ...valueEditor,
                    displayOrder:
                      Math.max(
                        0,
                        Number(
                          event.target
                            .value,
                        ) ||
                          0,
                      ),
                  })
                }
              />

              <TextField
                fullWidth
                multiline
                minRows={3}
                label="Description"
                value={
                  valueEditor
                    .description
                }
                onChange={event =>
                  setValueEditor({
                    ...valueEditor,
                    description:
                      event.target.value,
                  })
                }
              />

              {valueEditor.mode ===
                'edit' && (
                <>
                  <FormControlLabel
                    control={
                      <Switch
                        checked={
                          valueEditor
                            .isActive
                        }
                        disabled={
                          valueEditor
                            .isArchived
                        }
                        onChange={event =>
                          setValueEditor({
                            ...valueEditor,
                            isActive:
                              event.target
                                .checked,
                          })
                        }
                      />
                    }
                    label="Active"
                  />

                  <FormControlLabel
                    control={
                      <Switch
                        checked={
                          valueEditor
                            .isArchived
                        }
                        onChange={event =>
                          setValueEditor({
                            ...valueEditor,
                            isArchived:
                              event.target
                                .checked,
                            isActive:
                              event.target
                                .checked
                                ? false
                                : valueEditor
                                    .isActive,
                          })
                        }
                      />
                    }
                    label="Archived"
                  />
                </>
              )}

              {valueEditor.value && (
                <Alert severity="info">
                  Stable identity: {valueEditor.value.stableKey}
                </Alert>
              )}
            </Stack>
          )}
        </DialogContent>

        <DialogActions>
          <Button
            disabled={busy}
            onClick={() =>
              setValueEditor(
                null,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              busy ||
              !props.canManage ||
              !valueEditor?.name
                .trim()
            }
            onClick={() =>
              void saveValue()
            }
          >
            Save Value
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}
