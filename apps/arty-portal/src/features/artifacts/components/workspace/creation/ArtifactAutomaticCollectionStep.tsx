import {
  Alert,
  Chip,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  ArtifactDefinitionCreationDraft,
} from '../../../models/artifactDefinitionCreationWizardModel'

type Props = {
  values:
    ArtifactDefinitionCreationDraft
  onChange: (
    values:
      ArtifactDefinitionCreationDraft,
  ) => void
}

export default function ArtifactAutomaticCollectionStep(
  props: Props,
) {
  const automatic =
    props.values
      .collection
      .automatic

  function update(
    patch:
      Partial<
        typeof automatic
      >,
  ) {
    props.onChange({
      ...props.values,
      collection: {
        ...props.values.collection,
        automatic: {
          ...automatic,
          ...patch,
        },
      },
    })
  }

  const hasPublishedBinding =
    Boolean(
      automatic
        .artimationDefinitionId &&
      automatic
        .artimationVersionId,
    )

  return (
    <Stack spacing={2.25}>
      <div>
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
              xs:
                'flex-start',
              sm:
                'center',
            },
          }}
        >
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                750,
            }}
          >
            Automatic Collection Setup
          </Typography>

          <Chip
            size="small"
            label={
              hasPublishedBinding
                ? 'Published Artimation bound'
                : 'Artimation binding required'
            }
            color={
              hasPublishedBinding
                ? 'success'
                : 'warning'
            }
            variant="outlined"
          />
        </Stack>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              0.5,
          }}
        >
          Define the intended Artimation collection behavior before reviewing the Artifact.
        </Typography>
      </div>

      <Alert severity="info">
        Authentication requirements may describe the expected authentication flow, but never enter passwords, tokens, client secrets, certificates, recovery codes, or other credential material here.
      </Alert>

      {!hasPublishedBinding && (
        <Alert severity="warning">
          A governed published Artimation definition and version must be bound before a new Automatic Artifact can be created. Submission remains fail-closed until that exact binding exists.
        </Alert>
      )}

      <TextField
        fullWidth
        label="Collection Target"
        value={
          automatic.target
        }
        onChange={event =>
          update({
            target:
              event.target.value,
          })
        }
        helperText="Describe the target system or application. Connection identity and credentials remain outside Artifact metadata."
      />

      <TextField
        fullWidth
        multiline
        minRows={3}
        label="Authentication Requirements"
        value={
          automatic.authentication
        }
        onChange={event =>
          update({
            authentication:
              event.target.value,
          })
        }
        helperText="Describe requirements only. Do not enter secret or credential material."
      />

      <TextField
        fullWidth
        required
        multiline
        minRows={6}
        label="Collection Instructions"
        value={
          automatic
            .playwrightInstructions
        }
        onChange={event =>
          update({
            playwrightInstructions:
              event.target.value,
          })
        }
        helperText="Describe intended navigation and collection behavior. The immutable published Artimation recipe remains the executable source of truth."
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Validation Rules"
        value={
          automatic
            .validationRules
        }
        onChange={event =>
          update({
            validationRules:
              event.target.value,
          })
        }
        helperText="Describe the expected validation outcome for the collected evidence."
      />
    </Stack>
  )
}