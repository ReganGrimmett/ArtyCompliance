import {
  Alert,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import type {
  ArtifactDefinitionCreationDraft,
  ArtifactObjectiveMapping,
} from '../../../models/artifactDefinitionCreationWizardModel'

import ArtifactFrameworkSelector from './ArtifactFrameworkSelector'
import ArtifactObjectiveMultiSelect from './ArtifactObjectiveMultiSelect'

import type {
  ArtifactFrameworkOption,
  ArtifactObjectiveOption,
} from './ArtifactObjectiveSelectorModel'

type Props = {
  values:
    ArtifactDefinitionCreationDraft
  frameworkOptions:
    readonly ArtifactFrameworkOption[]
  frameworkLoading: boolean
  objectiveOptions:
    readonly ArtifactObjectiveOption[]
  objectiveLoading: boolean
  objectiveLoadError:
    string | null
  onFrameworkChange: (
    frameworkId:
      string | null,
  ) => void | Promise<void>
  onChange: (
    values:
      ArtifactDefinitionCreationDraft,
  ) => void
}

function mappingToOption(
  mapping:
    ArtifactObjectiveMapping,
): ArtifactObjectiveOption {
  return {
    id:
      mapping.objectiveNodeId,
    frameworkNodeId:
      mapping.frameworkNodeId,
    frameworkVersionId:
      mapping.frameworkVersionId,
    code:
      mapping.code,
    title:
      mapping.title,
    controlCode:
      mapping.controlCode,
    controlTitle:
      mapping.controlTitle,
    domainTitle:
      mapping.domainTitle,
  }
}

export default function ArtifactMappingStep(
  props: Props,
) {
  const {
    values,
  } = props

  const selectedObjectives =
    values.mappings
      .objectiveMappings
      .map(
        mapping => {
          return (
            props.objectiveOptions
              .find(
                option =>
                  option.id ===
                  mapping.objectiveNodeId,
              ) ??
            mappingToOption(
              mapping,
            )
          )
        },
      )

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
          Framework &amp; Objective Mappings
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Select one Framework and the individual assessment Objectives this Artifact supports. Control and Domain information is shown only as context.
        </Typography>
      </div>

      <ArtifactFrameworkSelector
        value={
          values.mappings
            .frameworkId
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

      {props.objectiveLoadError && (
        <Alert severity="warning">
          {props.objectiveLoadError}
        </Alert>
      )}

      <ArtifactObjectiveMultiSelect
        value={
          selectedObjectives
        }
        options={
          props.objectiveOptions
        }
        loading={
          props.objectiveLoading
        }
        disabled={
          !values.mappings
            .frameworkId
        }
        onChange={objectives =>
          props.onChange({
            ...values,
            mappings: {
              ...values.mappings,
              objectiveMappings:
                objectives.map(
                  objective => ({
                    objectiveNodeId:
                      objective.id,
                    frameworkNodeId:
                      objective.frameworkNodeId,
                    frameworkVersionId:
                      objective.frameworkVersionId,
                    code:
                      objective.code,
                    title:
                      objective.title,
                    controlCode:
                      objective.controlCode,
                    controlTitle:
                      objective.controlTitle,
                    domainTitle:
                      objective.domainTitle,
                  }),
                ),
            },
          })
        }
      />

      {values.mappings
        .objectiveMappings
        .length > 0 && (
        <Stack
          direction="row"
          spacing={1}
          useFlexGap
          sx={{
            flexWrap:
              'wrap',
          }}
        >
          {values.mappings
            .objectiveMappings
            .map(
              objective => (
                <Chip
                  key={
                    objective
                      .objectiveNodeId
                  }
                  label={
                    objective.code
                  }
                  variant="outlined"
                />
              ),
            )}
        </Stack>
      )}
    </Stack>
  )
}
