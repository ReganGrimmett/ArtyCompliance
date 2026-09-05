import {
  Alert,
  Autocomplete,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  ArtifactApplicabilityDefinition,
  ArtifactApplicabilityValue,
} from '../../../../../services/api/artifactApplicabilityConfiguration'

import {
  setCreationApplicabilitySelection,
} from '../../../models/organizationArtifactCreationModel'

import type {
  OrganizationArtifactCreationDraft,
} from '../../../models/organizationArtifactCreationModel'

type Props = {
  draft:
    OrganizationArtifactCreationDraft
  definitions:
    readonly ArtifactApplicabilityDefinition[]
  onChange: (
    value:
      OrganizationArtifactCreationDraft,
  ) => void
}

export default function OrganizationArtifactApplicabilityStep(
  props: Props,
) {
  const definitions =
    props.definitions
      .filter(
        definition =>
          definition.isActive &&
          !definition.isArchived,
      )
      .map(
        definition => ({
          ...definition,
          values:
            definition.values
              .filter(
                value =>
                  value.isActive &&
                  !value.isArchived,
              )
              .sort(
                (
                  left,
                  right,
                ) =>
                  left.displayOrder -
                    right.displayOrder ||
                  left.name.localeCompare(
                    right.name,
                  ),
              ),
        }),
      )
      .sort(
        (
          left,
          right,
        ) =>
          left.displayOrder -
            right.displayOrder ||
          left.name.localeCompare(
            right.name,
          ),
      )

  function update(
    definitionId: string,
    valueIds:
      readonly string[],
  ) {
    props.onChange({
      ...props.draft,

      applicability:
        setCreationApplicabilitySelection(
          props.draft
            .applicability,
          definitionId,
          valueIds,
        ),
    })
  }

  if (
    definitions.length ===
    0
  ) {
    return (
      <Stack spacing={2}>
        <Typography
          variant="h6"
          sx={{
            fontWeight:
              800,
          }}
        >
          Applicability
        </Typography>

        <Alert severity="info">
          No active applicability fields are configured. This Artifact can be created without applicability metadata and configured later from Artifact Details.
        </Alert>
      </Stack>
    )
  }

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
          Applicability
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Assign reusable Organization-defined applicability metadata. Fields are generated dynamically from Artifact Settings.
        </Typography>
      </div>

      {definitions.map(
        definition => {
          const selectedIds =
            props.draft
              .applicability[
                definition.id
              ] ??
            []

          if (
            definition.selectionMode ===
            'Multiple'
          ) {
            const selectedValues =
              definition.values.filter(
                value =>
                  selectedIds.includes(
                    value.id,
                  ),
              )

            return (
              <Paper
                key={
                  definition.id
                }
                variant="outlined"
                sx={{
                  p:
                    2,
                }}
              >
                <Stack spacing={1}>
                  <Typography
                    variant="subtitle2"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    {definition.name}
                  </Typography>

                  {definition.description && (
                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      {definition.description}
                    </Typography>
                  )}

                  <Autocomplete<
                    ArtifactApplicabilityValue,
                    true,
                    false,
                    false
                  >
                    multiple
                    options={
                      definition.values
                    }
                    value={
                      selectedValues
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
                        option.name
                    }
                    onChange={(
                      _,
                      values,
                    ) =>
                      update(
                        definition.id,
                        values.map(
                          value =>
                            value.id,
                        ),
                      )
                    }
                    renderInput={
                      params => (
                        <TextField
                          {...params}
                          label={
                            definition.name
                          }
                          placeholder="Select values"
                        />
                      )
                    }
                  />
                </Stack>
              </Paper>
            )
          }

          return (
            <Paper
              key={
                definition.id
              }
              variant="outlined"
              sx={{
                p:
                  2,
              }}
            >
              <Stack spacing={1}>
                <Typography
                  variant="subtitle2"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  {definition.name}
                </Typography>

                {definition.description && (
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    {definition.description}
                  </Typography>
                )}

                <TextField
                  select
                  fullWidth
                  label={
                    definition.name
                  }
                  value={
                    selectedIds[0] ??
                    ''
                  }
                  slotProps={{
                    select: {
                      native:
                        true,
                    },
                  }}
                  onChange={
                    event =>
                      update(
                        definition.id,
                        event.target.value
                          ? [
                              event.target.value,
                            ]
                          : [],
                      )
                  }
                >
                  <option value="">
                    Not specified
                  </option>

                  {definition.values.map(
                    value => (
                      <option
                        key={
                          value.id
                        }
                        value={
                          value.id
                        }
                      >
                        {value.name}
                      </option>
                    ),
                  )}
                </TextField>
              </Stack>
            </Paper>
          )
        },
      )}
    </Stack>
  )
}
