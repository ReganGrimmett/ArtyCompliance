import {
  Autocomplete,
  Box,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  ArtifactObjectiveOption,
} from './ArtifactObjectiveSelectorModel'

type Props = {
  value:
    readonly ArtifactObjectiveOption[]
  options:
    readonly ArtifactObjectiveOption[]
  loading?: boolean
  disabled?: boolean
  onChange: (
    value:
      ArtifactObjectiveOption[],
  ) => void
}

function searchableValue(
  option:
    ArtifactObjectiveOption,
) {
  return [
    option.code,
    option.title,
    option.controlCode,
    option.controlTitle,
    option.domainTitle,
  ]
    .filter(Boolean)
    .join(' ')
    .toLocaleLowerCase()
}

export default function ArtifactObjectiveMultiSelect(
  props: Props,
) {
  return (
    <Autocomplete
      multiple
      disableCloseOnSelect
      limitTags={4}
      value={[
        ...props.value,
      ]}
      options={[
        ...props.options,
      ]}
      loading={
        props.loading
      }
      disabled={
        props.disabled
      }
      isOptionEqualToValue={(
        option,
        value,
      ) =>
        option.id ===
        value.id
      }
      getOptionLabel={
        option =>
          option.code
            ? `${option.code} — ${option.title}`
            : option.title
      }
      filterOptions={(
        options,
        state,
      ) => {
        const query =
          state.inputValue
            .trim()
            .toLocaleLowerCase()

        if (!query) {
          return options
        }

        return options.filter(
          option =>
            searchableValue(
              option,
            ).includes(
              query,
            ),
        )
      }}
      onChange={(
        _,
        value,
      ) =>
        props.onChange(
          value,
        )
      }
      renderOption={(
        listItemProps,
        option,
      ) => (
        <li
          {...listItemProps}
        >
          <Stack
            spacing={0.25}
            sx={{
              width:
                '100%',
              minWidth:
                0,
            }}
          >
            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  700,
              }}
            >
              {option.code}
            </Typography>

            <Typography
              variant="body2"
            >
              {option.title}
            </Typography>

            <Box>
              <Typography
                component="span"
                variant="caption"
                color="text.secondary"
              >
                {[
                  option.domainTitle,
                  option.controlCode,
                  option.controlTitle,
                ]
                  .filter(Boolean)
                  .join(' · ')}
              </Typography>
            </Box>
          </Stack>
        </li>
      )}
      renderInput={
        params => (
          <TextField
            {...params}
            label="Mapped Objectives"
            required
            placeholder="Search by Objective, Control, or Domain"
            helperText={
              props.loading
                ? 'Loading Framework Objectives...'
                : props.options.length ===
                    0
                  ? 'Select a Framework with assessment Objectives.'
                  : `${props.value.length} Objective${props.value.length === 1 ? '' : 's'} selected.`
            }
          />
        )
      }
    />
  )
}
