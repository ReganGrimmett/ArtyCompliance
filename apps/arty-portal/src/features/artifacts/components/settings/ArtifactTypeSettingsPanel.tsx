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
  Stack,
  Switch,
  TextField,
  Typography,
} from '@mui/material'

import AddRoundedIcon from '@mui/icons-material/AddRounded'
import EditRoundedIcon from '@mui/icons-material/EditRounded'

import {
  ArtifactTypeSettingsService,
} from '../../services/artifactTypeSettingsService'

import {
  artifactTypeScopeLabel,
  filterArtifactTypes,
} from '../../models/artifactTypeSettingsModel'

import type {
  ArtifactTypeDefinition,
} from '../../models/artifactTypeSettingsModel'

type Props = {
  organizationId: string
  canManage: boolean
  actorOrganizationId?:
    string | null
}

type EditorMode =
  | 'create'
  | 'edit'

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
      'The Artifact Type operation failed.'
    )
  }

  return caught instanceof
    Error
    ? caught.message
    : 'The Artifact Type operation failed.'
}

export default function ArtifactTypeSettingsPanel(
  props: Props,
) {
  const [
    artifactTypes,
    setArtifactTypes,
  ] =
    useState<
      ArtifactTypeDefinition[]
    >([])

  const [
    includeInactive,
    setIncludeInactive,
  ] =
    useState(true)

  const [
    loading,
    setLoading,
  ] =
    useState(false)

  const [
    busyId,
    setBusyId,
  ] =
    useState<string | null>(
      null,
    )

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const [
    editorMode,
    setEditorMode,
  ] =
    useState<
      EditorMode | null
    >(null)

  const [
    editingType,
    setEditingType,
  ] =
    useState<
      ArtifactTypeDefinition | null
    >(null)

  const [
    name,
    setName,
  ] =
    useState('')

  const [
    description,
    setDescription,
  ] =
    useState('')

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
            await ArtifactTypeSettingsService
              .listArtifactTypes(
                props.organizationId,
                true,
              )

          setArtifactTypes(
            values,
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

  function openCreate() {
    setEditorMode(
      'create',
    )

    setEditingType(
      null,
    )

    setName('')
    setDescription('')
    setError(null)
  }

  function openEdit(
    artifactType:
      ArtifactTypeDefinition,
  ) {
    setEditorMode(
      'edit',
    )

    setEditingType(
      artifactType,
    )

    setName(
      artifactType.name,
    )

    setDescription(
      artifactType.description ??
      '',
    )

    setError(null)
  }

  function canMutate(
    artifactType:
      ArtifactTypeDefinition,
  ) {
    if (
      !props.canManage
    ) {
      return false
    }

    if (
      artifactType.scope !==
      'Provider'
    ) {
      return true
    }

    if (
      !props.actorOrganizationId
    ) {
      return false
    }

    return (
      artifactType
        .ownerOrganizationId ===
      props.actorOrganizationId
    )
  }



  async function saveEditor() {
    if (
      !props.canManage ||
      !name.trim()
    ) {
      return
    }

    setError(null)

    try {
      if (
        editorMode ===
        'create'
      ) {
        setBusyId(
          'create',
        )

        await ArtifactTypeSettingsService
          .createArtifactType(
            props.organizationId,
            {
              name:
                name.trim(),
              description:
                description.trim() ||
                null,
            },
          )
      } else if (
        editorMode ===
          'edit' &&
        editingType
      ) {
        setBusyId(
          editingType.id,
        )

        await ArtifactTypeSettingsService
          .updateArtifactType(
            props.organizationId,
            editingType.id,
            {
              name:
                name.trim(),
              description:
                description.trim() ||
                null,
              expectedConcurrencyToken:
                editingType
                  .concurrencyToken,
            },
          )
      }

      setEditorMode(
        null,
      )

      setEditingType(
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
      setBusyId(null)
    }
  }

  async function toggleActive(
    artifactType:
      ArtifactTypeDefinition,
  ) {
    if (
      !canMutate(
        artifactType,
      )
    ) {
      return
    }

    setBusyId(
      artifactType.id,
    )

    setError(null)

    try {
      await ArtifactTypeSettingsService
        .setArtifactTypeActive(
          props.organizationId,
          artifactType.id,
          {
            isActive:
              !artifactType.isActive,
            expectedConcurrencyToken:
              artifactType
                .concurrencyToken,
          },
        )

      await load()
    } catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    } finally {
      setBusyId(null)
    }
  }

  const visibleTypes =
    filterArtifactTypes(
      artifactTypes,
      includeInactive,
    )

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
            Artifact Types
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Govern the Artifact categories available during Artifact creation and editing.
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
            openCreate
          }
        >
          Add Artifact Type
        </Button>
      </Stack>

      <Alert severity="info">
        Stable keys are generated automatically by Arty and remain immutable for historical integrity. New Artifact Types belong to the active Organization context.
      </Alert>

      {error && (
        <Alert severity="error">
          {error}
        </Alert>
      )}

      <FormControlLabel
        control={
          <Switch
            checked={
              includeInactive
            }
            onChange={event =>
              setIncludeInactive(
                event.target
                  .checked,
              )
            }
          />
        }
        label="Show inactive Artifact Types"
      />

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
        visibleTypes.length ===
          0 && (
        <Alert severity="info">
          No Artifact Types are configured for this Organization context.
        </Alert>
      )}

      {!loading &&
        visibleTypes.length >
          0 && (
        <Box
          sx={{
            display:
              'grid',
            gridTemplateColumns: {
              xs:
                'minmax(0, 1fr)',
              lg:
                'repeat(2, minmax(0, 1fr))',
            },
            gap:
              1.5,
          }}
        >
          {visibleTypes.map(
            artifactType => {
              const mutable =
                canMutate(
                  artifactType,
                )

              const busy =
                busyId ===
                artifactType.id

              return (
                <Card
                  key={
                    artifactType.id
                  }
                  variant="outlined"
                >
                  <CardContent>
                    <Stack spacing={1.5}>
                      <Stack
                        direction="row"
                        spacing={1}
                        useFlexGap
                        sx={{
                          flexWrap:
                            'wrap',
                          alignItems:
                            'center',
                        }}
                      >
                        <Typography
                          variant="subtitle1"
                          sx={{
                            fontWeight:
                              750,
                            flexGrow:
                              1,
                          }}
                        >
                          {
                            artifactType
                              .name
                          }
                        </Typography>

                        <Chip
                          size="small"
                          variant="outlined"
                          label={
                            artifactTypeScopeLabel(
                              artifactType.scope,
                            )
                          }
                        />

                        <Chip
                          size="small"
                          label={
                            artifactType.isActive
                              ? 'Active'
                              : 'Inactive'
                          }
                        />
                      </Stack>

                      <Typography
                        variant="body2"
                        color="text.secondary"
                      >
                        {
                          artifactType.description ||
                          'No description.'
                        }
                      </Typography>

                      <Divider />

                      <div>
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Stable Key
                        </Typography>

                        <Typography
                          variant="body2"
                          sx={{
                            fontFamily:
                              'monospace',
                            fontWeight:
                              650,
                          }}
                        >
                          {
                            artifactType
                              .stableKey
                          }
                        </Typography>
                      </div>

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
                            <EditRoundedIcon />
                          }
                          disabled={
                            busy ||
                            !mutable
                          }
                          onClick={() =>
                            openEdit(
                              artifactType,
                            )
                          }
                        >
                          Edit
                        </Button>

                        <Button
                          size="small"
                          variant="outlined"
                          disabled={
                            busy ||
                            !mutable
                          }
                          onClick={() =>
                            void toggleActive(
                              artifactType,
                            )
                          }
                        >
                          {
                            artifactType.isActive
                              ? 'Make Inactive'
                              : 'Reactivate'
                          }
                        </Button>
                      </Stack>
                    </Stack>
                  </CardContent>
                </Card>
              )
            },
          )}
        </Box>
      )}

      <Dialog
        open={
          editorMode !==
          null
        }
        onClose={
          busyId
            ? undefined
            : () =>
                setEditorMode(
                  null,
                )
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          {
            editorMode ===
            'edit'
              ? 'Edit Artifact Type'
              : 'Add Artifact Type'
          }
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              mt:
                1,
            }}
          >
            <TextField
              fullWidth
              required
              label="Name"
              value={name}
              onChange={event =>
                setName(
                  event.target.value,
                )
              }
            />

            <TextField
              fullWidth
              multiline
              minRows={4}
              label="Description"
              value={
                description
              }
              onChange={event =>
                setDescription(
                  event.target.value,
                )
              }
            />

            {editingType && (
              <Alert severity="info">
                Stable identity: {editingType.stableKey}. The key and ownership scope are immutable.
              </Alert>
            )}
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              Boolean(
                busyId,
              )
            }
            onClick={() =>
              setEditorMode(
                null,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              Boolean(
                busyId,
              ) ||
              !props.canManage ||
              !name.trim()
            }
            onClick={() =>
              void saveEditor()
            }
          >
            Save Artifact Type
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}
