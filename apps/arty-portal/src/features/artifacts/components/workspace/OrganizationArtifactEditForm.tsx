import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Button,
  CircularProgress,
  ListItemText,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  OrganizationArtifactDetail,
} from '../../../../services/api/organizationArtifacts'

import {
  updateOrganizationArtifact,
} from '../../../../services/api/organizationArtifacts'

import type {
  ArtifactTypeDefinition,
} from '../../models/artifactTypeSettingsModel'

import {
  parseExpectedFileExtensions,
} from '../../models/organizationArtifactCreationModel'

import {
  ArtifactTypeSettingsService,
} from '../../services/artifactTypeSettingsService'

type Props = {
  organizationId: string
  detail: OrganizationArtifactDetail
  onSaved: (
    value: OrganizationArtifactDetail,
  ) => void
  onCancel: () => void
}

function mutationMessage(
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
      'Unable to update the Artifact.'
    )
  }

  return caught instanceof
    Error
    ? caught.message
    : 'Unable to update the Artifact.'
}

export default function OrganizationArtifactEditForm(
  props: Props,
) {
  const artifact =
    props.detail.artifact

  const configuration =
    props.detail.configuration

  const [
    artifactTypes,
    setArtifactTypes,
  ] =
    useState<
      ArtifactTypeDefinition[]
    >([])

  const [
    artifactTypesLoading,
    setArtifactTypesLoading,
  ] =
    useState(false)

  const [
    name,
    setName,
  ] =
    useState(
      artifact.name,
    )

  const [
    description,
    setDescription,
  ] =
    useState(
      artifact.description ??
      '',
    )

  const [
    artifactType,
    setArtifactType,
  ] =
    useState(
      artifact.artifactType,
    )

  const [
    collectionMethod,
    setCollectionMethod,
  ] =
    useState<
      | 'Manual'
      | 'Automatic'
    >(
      artifact.collectionMethod ===
        'Automatic'
        ? 'Automatic'
        : 'Manual',
    )

  const [
    sourceSystem,
    setSourceSystem,
  ] =
    useState(
      artifact.sourceSystem ??
      '',
    )

  const [
    expectedFileNamePattern,
    setExpectedFileNamePattern,
  ] =
    useState(
      configuration
        ?.expectedFileNamePattern ??
      '',
    )

  const [
    expectedFileExtensions,
    setExpectedFileExtensions,
  ] =
    useState(
      configuration
        ?.expectedFileExtensions
        .join(', ') ??
      '',
    )

  const [
    collectionInstructions,
    setCollectionInstructions,
  ] =
    useState(
      configuration
        ?.collectionInstructions ??
      '',
    )

  const [
    reviewerGuidance,
    setReviewerGuidance,
  ] =
    useState(
      configuration
        ?.reviewerGuidance ??
      '',
    )

  const [
    busy,
    setBusy,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(null)

  useEffect(
    () => {
      if (!props.organizationId) {
        return
      }

      let cancelled =
        false

      const load =
        async () => {
          setArtifactTypesLoading(
            true,
          )

          try {
            const values =
              await ArtifactTypeSettingsService
                .listArtifactTypes(
                  props.organizationId,
                  true,
                )

            if (!cancelled) {
              setArtifactTypes(
                values,
              )
            }
          } catch (caught) {
            if (!cancelled) {
              setError(
                mutationMessage(
                  caught,
                ),
              )
            }
          } finally {
            if (!cancelled) {
              setArtifactTypesLoading(
                false,
              )
            }
          }
        }

      void load()

      return () => {
        cancelled =
          true
      }
    },
    [
      props.organizationId,
    ],
  )

  const selectableArtifactTypes =
    useMemo(
      () =>
        artifactTypes.filter(
          value =>
            value.isActive ||
            value.stableKey ===
              artifactType,
        ),
      [
        artifactType,
        artifactTypes,
      ],
    )

  async function save() {
    if (busy) {
      return
    }

    const normalizedName =
      name.trim()

    if (!normalizedName) {
      setError(
        'Artifact name is required.',
      )

      return
    }

    if (!artifactType.trim()) {
      setError(
        'Artifact Type is required.',
      )

      return
    }

    const pattern =
      expectedFileNamePattern
        .trim()

    if (
      pattern &&
      (
        pattern.includes('/') ||
        pattern.includes('\\') ||
        pattern.includes('\r') ||
        pattern.includes('\n') ||
        Array
          .from(pattern)
          .some(
            character =>
              character.charCodeAt(
                0,
              ) ===
              0,
          )
      )
    ) {
      setError(
        'Expected filename pattern cannot contain paths or control characters.',
      )

      return
    }

    const extensions =
      parseExpectedFileExtensions(
        expectedFileExtensions,
      )

    if (
      extensions.length >
      25
    ) {
      setError(
        'No more than 25 expected file extensions may be configured.',
      )

      return
    }

    if (
      extensions.some(
        extension =>
          !/^\.[a-z0-9][a-z0-9._+-]{0,30}$/i
            .test(
              extension,
            ),
      )
    ) {
      setError(
        'Expected file extensions contain an invalid value.',
      )

      return
    }

    setBusy(
      true,
    )

    setError(
      null,
    )

    try {
      const existingSourceType =
        artifact.sourceType
          .trim()

      const sourceType =
        existingSourceType ===
          'Manual' ||
        existingSourceType ===
          'Automatic'
          ? collectionMethod
          : existingSourceType ||
            collectionMethod

      const updated =
        await updateOrganizationArtifact(
          props.organizationId,
          artifact.artifactId,
          {
            name:
              normalizedName,

            description:
              description.trim() ||
              null,

            artifactType:
              artifactType.trim(),

            collectionMethod,

            sourceType,

            sourceSystem:
              sourceSystem.trim() ||
              null,

            configuration: {
              expectedFileNamePattern:
                pattern ||
                null,

              expectedFileExtensions:
                extensions,

              collectionInstructions:
                collectionInstructions
                  .trim() ||
                null,

              reviewerGuidance:
                reviewerGuidance
                  .trim() ||
                null,
            },

            expectedConcurrencyToken:
              artifact.concurrencyToken,
          },
        )

      props.onSaved(
        updated,
      )
    } catch (caught) {
      setError(
        mutationMessage(
          caught,
        ),
      )
    } finally {
      setBusy(
        false,
      )
    }
  }

  return (
    <Stack spacing={2.25}>
      {error && (
        <Alert severity="error">
          {error}
        </Alert>
      )}

      <Alert
        severity="info"
        variant="outlined"
      >
        This editor changes the canonical Artifact record and its collection expectations. Objective mappings, applicability, Assessment relationships, and Automation use their own governed workspace surfaces.
      </Alert>

      <TextField
        fullWidth
        required
        label="Artifact Name"
        value={name}
        slotProps={{
          htmlInput: {
            maxLength:
              250,
          },
        }}
        onChange={
          event =>
            setName(
              event.target.value,
            )
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={3}
        label="Description"
        value={description}
        slotProps={{
          htmlInput: {
            maxLength:
              2000,
          },
        }}
        onChange={
          event =>
            setDescription(
              event.target.value,
            )
        }
      />

      <TextField
        select
        fullWidth
        required
        label="Artifact Type"
        value={artifactType}
        disabled={
          artifactTypesLoading
        }
        onChange={
          event =>
            setArtifactType(
              event.target.value,
            )
        }
      >
        {selectableArtifactTypes
          .map(
            type => (
              <MenuItem
                key={type.id}
                value={
                  type.stableKey
                }
              >
                <ListItemText
                  primary={
                    type.name
                  }
                  secondary={
                    `${type.scope} · ${type.stableKey}${type.isActive ? '' : ' · Inactive'}`
                  }
                />
              </MenuItem>
            ),
          )}
      </TextField>

      {artifactTypesLoading && (
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems:
              'center',
          }}
        >
          <CircularProgress
            size={16}
          />

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Loading governed Artifact Types...
          </Typography>
        </Stack>
      )}

      <TextField
        select
        fullWidth
        label="Collection Method"
        value={
          collectionMethod
        }
        onChange={
          event =>
            setCollectionMethod(
              event.target
                .value as
                | 'Manual'
                | 'Automatic',
            )
        }
      >
        <MenuItem value="Manual">
          Manual
        </MenuItem>

        <MenuItem value="Automatic">
          Automatic
        </MenuItem>
      </TextField>

      {collectionMethod ===
        'Automatic' && (
        <Alert severity="info">
          Automatic collection is the Artifact's collection intent. Connector, recipe, schedule, execution steps, validation, retry behavior, and output configuration remain managed by the Artifact Automation workspace.
        </Alert>
      )}

      <TextField
        fullWidth
        label="Source System"
        value={sourceSystem}
        placeholder="Example: Microsoft 365, Intune, CrowdStrike"
        slotProps={{
          htmlInput: {
            maxLength:
              250,
          },
        }}
        onChange={
          event =>
            setSourceSystem(
              event.target.value,
            )
        }
      />

      <TextField
        fullWidth
        label="Expected Filename Pattern"
        value={
          expectedFileNamePattern
        }
        placeholder="Example: access-review-*"
        slotProps={{
          htmlInput: {
            maxLength:
              500,
          },
        }}
        onChange={
          event =>
            setExpectedFileNamePattern(
              event.target.value,
            )
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={2}
        label="Expected File Extensions"
        value={
          expectedFileExtensions
        }
        placeholder=".pdf, .xlsx, .csv"
        helperText="Separate extensions with commas, semicolons, or new lines."
        onChange={
          event =>
            setExpectedFileExtensions(
              event.target.value,
            )
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Collection Instructions"
        value={
          collectionInstructions
        }
        slotProps={{
          htmlInput: {
            maxLength:
              12000,
          },
        }}
        onChange={
          event =>
            setCollectionInstructions(
              event.target.value,
            )
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Reviewer Guidance"
        value={
          reviewerGuidance
        }
        slotProps={{
          htmlInput: {
            maxLength:
              12000,
          },
        }}
        onChange={
          event =>
            setReviewerGuidance(
              event.target.value,
            )
        }
      />

      <Stack
        direction={{
          xs:
            'column-reverse',
          sm:
            'row',
        }}
        spacing={1}
        sx={{
          justifyContent:
            'flex-end',
        }}
      >
        <Button
          disabled={busy}
          onClick={
            props.onCancel
          }
        >
          Cancel
        </Button>

        <Button
          variant="contained"
          disabled={
            busy ||
            artifactTypesLoading
          }
          startIcon={
            busy
              ? (
                  <CircularProgress
                    size={16}
                    color="inherit"
                  />
                )
              : undefined
          }
          onClick={() =>
            void save()
          }
        >
          {busy
            ? 'Saving...'
            : 'Save Changes'}
        </Button>
      </Stack>
    </Stack>
  )
}
