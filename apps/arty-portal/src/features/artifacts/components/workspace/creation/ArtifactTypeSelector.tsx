import {
  ListItemText,
  MenuItem,
  TextField,
} from '@mui/material'

import type {
  ArtifactTypeDefinition,
} from '../../../models/artifactTypeSettingsModel'

type Props = {
  value: string
  artifactTypes:
    readonly ArtifactTypeDefinition[]
  loading?: boolean
  disabled?: boolean
  onChange: (
    stableKey: string,
    artifactType:
      ArtifactTypeDefinition | null,
  ) => void
}

export default function ArtifactTypeSelector(
  props: Props,
) {
  const activeTypes =
    props.artifactTypes.filter(
      artifactType =>
        artifactType.isActive,
    )

  return (
    <TextField
      select
      fullWidth
      required
      label="Artifact Type"
      value={props.value}
      disabled={
        props.disabled ||
        props.loading
      }
      helperText={
        props.loading
          ? 'Loading governed Artifact Types...'
          : activeTypes.length ===
              0
            ? 'No active Artifact Types are available. Add one from Artifacts Settings.'
            : 'Artifact Types are managed from the Artifact workspace Settings area.'
      }
      onChange={event => {
        const stableKey =
          event.target.value

        const artifactType =
          activeTypes.find(
            candidate =>
              candidate.stableKey ===
              stableKey,
          ) ??
          null

        props.onChange(
          stableKey,
          artifactType,
        )
      }}
    >
      {activeTypes.map(
        artifactType => (
          <MenuItem
            key={artifactType.id}
            value={
              artifactType.stableKey
            }
          >
            <ListItemText
              primary={
                artifactType.name
              }
              secondary={
                `${artifactType.scope} · ${artifactType.stableKey}`
              }
            />
          </MenuItem>
        ),
      )}
    </TextField>
  )
}
