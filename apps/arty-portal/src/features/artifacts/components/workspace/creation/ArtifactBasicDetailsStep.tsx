import {
  Alert,
  Divider,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  ArtifactTypeDefinition,
} from '../../../models/artifactTypeSettingsModel'

import type {
  ArtifactCollectionMode,
  ArtifactDefinitionCreationDraft,
} from '../../../models/artifactDefinitionCreationWizardModel'

import ArtifactTypeSelector from './ArtifactTypeSelector'

type Props = {
  values:
    ArtifactDefinitionCreationDraft
  artifactTypes:
    readonly ArtifactTypeDefinition[]
  artifactTypesLoading: boolean
  onChange: (
    values:
      ArtifactDefinitionCreationDraft,
  ) => void
  onCollectionModeRequest: (
    mode:
      ArtifactCollectionMode,
  ) => void
}

export default function ArtifactBasicDetailsStep(
  props: Props,
) {
  const {
    values,
  } = props

  return (
    <Stack spacing={2.25}>
      <div>
        <Typography
          variant="h6"
          sx={{
            fontWeight:
              750,
          }}
        >
          Basic Details
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Define the Artifact identity, governed type, and collection approach.
        </Typography>
      </div>

      <TextField
        fullWidth
        required
        label="Artifact Name"
        value={
          values.identity.name
        }
        onChange={event =>
          props.onChange({
            ...values,
            identity: {
              ...values.identity,
              name:
                event.target.value,
            },
          })
        }
      />

      <ArtifactTypeSelector
        value={
          values.identity
            .artifactTypeKey
        }
        artifactTypes={
          props.artifactTypes
        }
        loading={
          props.artifactTypesLoading
        }
        onChange={(
          stableKey,
          artifactType,
        ) =>
          props.onChange({
            ...values,
            identity: {
              ...values.identity,
              artifactTypeKey:
                stableKey,
              artifactTypeName:
                artifactType?.name ??
                '',
            },
          })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Description"
        value={
          values.identity
            .description
        }
        onChange={event =>
          props.onChange({
            ...values,
            identity: {
              ...values.identity,
              description:
                event.target.value,
            },
          })
        }
      />

      <Divider />

      <TextField
        select
        fullWidth
        label="Collection Method"
        value={
          values.collection.mode
        }
        onChange={event =>
          props.onCollectionModeRequest(
            event.target
              .value as
              ArtifactCollectionMode,
          )
        }
      >
        <MenuItem value="manual">
          Manual
        </MenuItem>

        <MenuItem value="automatic">
          Automatic / Artimation
        </MenuItem>
      </TextField>

      {values.collection.mode ===
        'manual' && (
        <Stack spacing={2}>
          <TextField
            fullWidth
            multiline
            minRows={4}
            label="Collection Instructions"
            value={
              values.collection
                .manual
                .instructions
            }
            onChange={event =>
              props.onChange({
                ...values,
                collection: {
                  ...values.collection,
                  manual: {
                    ...values.collection
                      .manual,
                    instructions:
                      event.target.value,
                  },
                },
              })
            }
          />

          <TextField
            fullWidth
            multiline
            minRows={3}
            label="Required Metadata"
            value={
              values.collection
                .manual
                .requiredMetadata
            }
            onChange={event =>
              props.onChange({
                ...values,
                collection: {
                  ...values.collection,
                  manual: {
                    ...values.collection
                      .manual,
                    requiredMetadata:
                      event.target.value,
                  },
                },
              })
            }
          />

          <TextField
            fullWidth
            multiline
            minRows={3}
            label="Reviewer Guidance"
            value={
              values.collection
                .manual
                .reviewerGuidance
            }
            onChange={event =>
              props.onChange({
                ...values,
                collection: {
                  ...values.collection,
                  manual: {
                    ...values.collection
                      .manual,
                    reviewerGuidance:
                      event.target.value,
                  },
                },
              })
            }
          />
        </Stack>
      )}

      {values.collection.mode ===
        'automatic' && (
        <Alert severity="info">
          Automatic / Artimation adds an Automatic Collection Setup step before Review &amp; Create.
        </Alert>
      )}
    </Stack>
  )
}