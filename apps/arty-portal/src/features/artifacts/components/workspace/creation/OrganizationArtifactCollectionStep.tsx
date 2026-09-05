import {
  Alert,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  parseExpectedFileExtensions,
} from '../../../models/organizationArtifactCreationModel'

import type {
  OrganizationArtifactCollectionMethod,
  OrganizationArtifactCreationDraft,
} from '../../../models/organizationArtifactCreationModel'

type Props = {
  draft:
    OrganizationArtifactCreationDraft
  onChange: (
    value:
      OrganizationArtifactCreationDraft,
  ) => void
}

export default function OrganizationArtifactCollectionStep(
  props: Props,
) {
  const extensions =
    parseExpectedFileExtensions(
      props.draft
        .expectedFileExtensions,
    )

  return (
    <Stack spacing={2.25}>
      <div>
        <Typography
          variant="h6"
          sx={{
            fontWeight:
              800,
          }}
        >
          Collection Configuration
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Define how evidence is expected to be collected and reviewed. Actual file uploads remain subject to Arty's server-side upload policy.
        </Typography>
      </div>

      <TextField
        select
        fullWidth
        label="Collection Method"
        value={
          props.draft
            .collectionMethod
        }
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              collectionMethod:
                event.target
                  .value as
                  OrganizationArtifactCollectionMethod,
            })
        }
      >
        <MenuItem value="Manual">
          Manual
        </MenuItem>

        <MenuItem value="Automatic">
          Automatic / Artimation
        </MenuItem>
      </TextField>

      <TextField
        fullWidth
        label="Source System"
        placeholder="Example: Microsoft 365, CrowdStrike, Intune"
        value={
          props.draft.sourceSystem
        }
        slotProps={{
          htmlInput: {
            maxLength:
              250,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.draft,
              sourceSystem:
                event.target.value,
            })
        }
      />

      <TextField
        fullWidth
        label="Expected Filename Pattern"
        placeholder="Example: access-review-*"
        value={
          props.draft
            .expectedFileNamePattern
        }
        slotProps={{
          htmlInput: {
            maxLength:
              500,
          },
        }}
        helperText="Optional collection expectation. This does not bypass upload security validation."
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              expectedFileNamePattern:
                event.target.value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={2}
        label="Expected File Extensions"
        placeholder=".pdf, .xlsx, .csv"
        value={
          props.draft
            .expectedFileExtensions
        }
        helperText={
          extensions.length ===
          0
            ? 'Optional. Separate extensions with commas, semicolons, or new lines.'
            : `${extensions.length} normalized extension${extensions.length === 1 ? '' : 's'}: ${extensions.join(', ')}`
        }
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              expectedFileExtensions:
                event.target.value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Collection Instructions"
        value={
          props.draft
            .collectionInstructions
        }
        slotProps={{
          htmlInput: {
            maxLength:
              12000,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              collectionInstructions:
                event.target.value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Reviewer Guidance"
        value={
          props.draft
            .reviewerGuidance
        }
        slotProps={{
          htmlInput: {
            maxLength:
              12000,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              reviewerGuidance:
                event.target.value,
            })
        }
      />

      {props.draft
        .collectionMethod ===
        'Automatic' && (
        <>
          <Alert severity="info">
            The Artifact will be created with Automatic collection intent. Governed Artimation recipe, version, runner, and integration bindings are managed from the Artifact Automation workspace so creation does not manufacture an automation identity.
          </Alert>

          <TextField
            fullWidth
            label="Schedule Expression"
            placeholder="Optional schedule expression"
            value={
              props.draft
                .scheduleExpression
            }
            slotProps={{
          htmlInput: {
            maxLength:
              500,
          },
        }}
            onChange={
              event =>
                props.onChange({
                  ...props.draft,

                  scheduleExpression:
                    event.target.value,
                })
            }
          />
        </>
      )}
    </Stack>
  )
}
