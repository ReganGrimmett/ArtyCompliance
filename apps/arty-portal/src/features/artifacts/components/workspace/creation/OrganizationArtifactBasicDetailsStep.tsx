import {
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import ArtifactTypeSelector from './ArtifactTypeSelector'

import type {
  ArtifactTypeDefinition,
} from '../../../models/artifactTypeSettingsModel'

import type {
  OrganizationArtifactCreationDraft,
} from '../../../models/organizationArtifactCreationModel'

type Props = {
  draft:
    OrganizationArtifactCreationDraft
  artifactTypes:
    readonly ArtifactTypeDefinition[]
  loading: boolean
  onChange: (
    value:
      OrganizationArtifactCreationDraft,
  ) => void
}

export default function OrganizationArtifactBasicDetailsStep(
  props: Props,
) {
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
          Basic Details
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Define the Organization Artifact identity and governed Artifact Type. Organization ownership is implicit.
        </Typography>
      </div>

      <TextField
        fullWidth
        required
        label="Artifact Name"
        value={
          props.draft.name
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
              name:
                event.target.value,
            })
        }
      />

      <ArtifactTypeSelector
        value={
          props.draft
            .artifactTypeKey
        }
        artifactTypes={
          props.artifactTypes
        }
        loading={
          props.loading
        }
        onChange={(
          stableKey,
          type,
        ) =>
          props.onChange({
            ...props.draft,

            artifactTypeKey:
              stableKey,

            artifactTypeName:
              type?.name ??
              '',
          })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Description"
        value={
          props.draft.description
        }
        slotProps={{
          htmlInput: {
            maxLength:
              2000,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.draft,
              description:
                event.target.value,
            })
        }
      />
    </Stack>
  )
}
