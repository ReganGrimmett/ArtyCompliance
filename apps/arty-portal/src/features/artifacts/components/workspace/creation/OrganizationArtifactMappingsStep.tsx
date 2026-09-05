import {
  Alert,
  Autocomplete,
  Box,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import ArtifactFrameworkSelector from './ArtifactFrameworkSelector'

import type {
  ArtifactFrameworkOption,
  ArtifactObjectiveOption,
} from './ArtifactObjectiveSelectorModel'

import type {
  OrganizationArtifactCreationDraft,
  OrganizationArtifactCreationObjective,
} from '../../../models/organizationArtifactCreationModel'

type Props = {
  draft:
    OrganizationArtifactCreationDraft
  frameworkOptions:
    readonly ArtifactFrameworkOption[]
  objectiveOptions:
    readonly ArtifactObjectiveOption[]
  frameworkLoading: boolean
  objectiveLoading: boolean
  objectiveError:
    string | null
  onFrameworkChange: (
    frameworkId:
      string | null,
  ) => void | Promise<void>
  onChange: (
    value:
      OrganizationArtifactCreationDraft,
  ) => void
}

function toSelectedObjective(
  option:
    ArtifactObjectiveOption,
  current:
    readonly OrganizationArtifactCreationObjective[],
): OrganizationArtifactCreationObjective {
  const existing =
    current.find(
      value =>
        value.id ===
        option.id,
    )

  return {
    id:
      option.id,

    frameworkNodeId:
      option.frameworkNodeId,

    code:
      option.code,

    title:
      option.title,

    controlCode:
      option.controlCode,

    controlTitle:
      option.controlTitle,

    domainTitle:
      option.domainTitle,

    frameworkVersionId:
      option.frameworkVersionId,

    mappingRationale:
      existing
        ?.mappingRationale ??
      '',
  }
}
export default function OrganizationArtifactMappingsStep(
  props: Props,
) {
  const selectedOptions =
    props.objectiveOptions.filter(
      option =>
        props.draft.objectives.some(
          selected =>
            selected.id ===
            option.id,
        ),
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
          Framework &amp; Objectives
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Map this Artifact to one exact published Framework Version and the assessment Objectives it supports.
        </Typography>
      </div>

      <ArtifactFrameworkSelector
        value={
          props.draft.frameworkId
        }
        options={
          props.frameworkOptions
        }
        loading={
          props.frameworkLoading
        }
        onChange={
          props.onFrameworkChange
        }
      />

      {props.objectiveError && (
        <Alert severity="warning">
          {props.objectiveError}
        </Alert>
      )}

      <Autocomplete
        multiple
        disableCloseOnSelect
        options={
          props.objectiveOptions
        }
        value={
          selectedOptions
        }
        loading={
          props.objectiveLoading
        }
        disabled={
          !props.draft
            .frameworkVersionId ||
          props.objectiveLoading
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
            `${option.code} — ${option.title}`
        }
        onChange={(
          _,
          selected,
        ) =>
          props.onChange({
            ...props.draft,

            objectives:
              selected.map(
                option =>
                  toSelectedObjective(
                    option,
                    props.draft
                      .objectives,
                  ),
              ),
          })
        }
        renderInput={
          params => (
            <TextField
              {...params}
              label="Mapped Objectives"
              placeholder="Search Objective code or title"
              helperText={
                props.draft
                  .frameworkVersionId
                  ? `${props.objectiveOptions.length} Objective(s) available from the selected published Framework Version.`
                  : 'Select a Framework first.'
              }
            />
          )
        }
      />

      {props.draft
        .objectives.length >
        0 && (
        <Stack spacing={1.5}>
          <Typography
            variant="subtitle2"
            sx={{
              fontWeight:
                800,
            }}
          >
            Mapping Rationale
          </Typography>

          {props.draft
            .objectives.map(
              objective => (
                <Paper
                  key={
                    objective.id
                  }
                  variant="outlined"
                  sx={{
                    p:
                      2,
                  }}
                >
                  <Stack spacing={1.25}>
                    <Box>
                      <Typography
                        variant="subtitle2"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        {objective.code} — {objective.title}
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {
                          [
                            objective.domainTitle,
                            objective.controlCode,
                            objective.controlTitle,
                          ]
                            .filter(Boolean)
                            .join(' • ') ||
                          'Objective'
                        }
                      </Typography>
                    </Box>

                    <TextField
                      fullWidth
                      multiline
                      minRows={2}
                      label="Why this Artifact supports this Objective"
                      value={
                        objective
                          .mappingRationale
                      }
                      slotProps={{
          htmlInput: {
            maxLength:
              4000,
          },
        }}
                      onChange={
                        event =>
                          props.onChange({
                            ...props.draft,

                            objectives:
                              props.draft
                                .objectives
                                .map(
                                  current =>
                                    current.id ===
                                    objective.id
                                      ? {
                                          ...current,
                                          mappingRationale:
                                            event.target
                                              .value,
                                        }
                                      : current,
                                ),
                          })
                      }
                    />
                  </Stack>
                </Paper>
              ),
            )}
        </Stack>
      )}
    </Stack>
  )
}
