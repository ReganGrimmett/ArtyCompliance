import {
  ListItemText,
  MenuItem,
  TextField,
} from '@mui/material'

import type {
  ArtifactFrameworkOption,
} from './ArtifactObjectiveSelectorModel'

type Props = {
  value: string | null
  options:
    readonly ArtifactFrameworkOption[]
  loading?: boolean
  disabled?: boolean
  onChange: (
    frameworkId:
      string | null,
  ) => void | Promise<void>
}

export default function ArtifactFrameworkSelector(
  props: Props,
) {
  return (
    <TextField
      select
      fullWidth
      required
      label="Framework"
      value={
        props.value ??
        ''
      }
      disabled={
        props.disabled ||
        props.loading
      }
      helperText={
        props.loading
          ? 'Loading available Frameworks...'
          : 'Select the Framework whose Objectives this Artifact supports.'
      }
      onChange={event => {
        const value =
          event.target.value ||
          null

        void props.onChange(
          value,
        )
      }}
    >
      <MenuItem value="">
        Select Framework
      </MenuItem>

      {props.options.map(
        framework => (
          <MenuItem
            key={framework.id}
            value={framework.id}
            disabled={
              !framework.versionId
            }
          >
            <ListItemText
              primary={
                framework.name
              }
              secondary={
                framework.versionId
                  ? (
                      framework
                        .versionLabel ??
                      'Published version'
                    )
                  : 'No published version is available'
              }
            />
          </MenuItem>
        ),
      )}
    </TextField>
  )
}
