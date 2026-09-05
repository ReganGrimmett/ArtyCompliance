import {
  Alert,
  Box,
  Chip,
  Divider,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import type {
  ArtifactDefinitionCreationDraft,
} from '../../../models/artifactDefinitionCreationWizardModel'

import {
  automaticCollectionCreationBlocker,
} from '../../../models/artifactDefinitionCreationWizardModel'

import type {
  ArtifactTypeDefinition,
} from '../../../models/artifactTypeSettingsModel'

import type {
  ArtifactFrameworkOption,
} from './ArtifactObjectiveSelectorModel'

type Props = {
  values:
    ArtifactDefinitionCreationDraft
  artifactType:
    ArtifactTypeDefinition | null
  framework:
    ArtifactFrameworkOption | null
}

function ReviewRow(
  props: {
    label: string
    value: string
  },
) {
  return (
    <Box>
      <Typography
        variant="caption"
        color="text.secondary"
      >
        {props.label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          fontWeight:
            650,
          mt:
            0.25,
        }}
      >
        {props.value}
      </Typography>
    </Box>
  )
}

export default function ArtifactReviewCreateStep(
  props: Props,
) {
  const {
    values,
  } = props

  return (
    <Stack spacing={2}>
      <div>
        <Typography
          variant="h6"
          sx={{
            fontWeight:
              750,
          }}
        >
          Review &amp; Create
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Review the Organization Artifact definition before creating its governed draft.
        </Typography>
      </div>

      {values.collection.mode ===
        'automatic' && (
        <Alert severity="warning">
          {automaticCollectionCreationBlocker}
        </Alert>
      )}

      <Paper
        variant="outlined"
        sx={{
          p:
            2.25,
        }}
      >
        <Stack spacing={2}>
          <ReviewRow
            label="Artifact Name"
            value={
              values.identity.name ||
              'Not set'
            }
          />

          <ReviewRow
            label="Artifact Type"
            value={
              props.artifactType
                ? `${props.artifactType.name} (${props.artifactType.stableKey})`
                : (
                    values.identity
                      .artifactTypeName ||
                    values.identity
                      .artifactTypeKey ||
                    'Not set'
                  )
            }
          />

          <ReviewRow
            label="Description"
            value={
              values.identity
                .description ||
              'No description'
            }
          />

          <Divider />

          <ReviewRow
            label="Framework"
            value={
              props.framework
                ? (
                    props.framework
                      .versionLabel
                      ? `${props.framework.name} · ${props.framework.versionLabel}`
                      : props.framework
                          .name
                  )
                : 'Not selected'
            }
          />

          <Box>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Mapped Objectives
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  650,
                mt:
                  0.25,
              }}
            >
              {
                values.mappings
                  .objectiveMappings
                  .length
              } selected
            </Typography>

            <Stack
              direction="row"
              spacing={1}
              useFlexGap
              sx={{
                flexWrap:
                  'wrap',
                mt:
                  1,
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
          </Box>

          <Divider />

          <ReviewRow
            label="Collection Method"
            value={
              values.collection.mode ===
              'automatic'
                ? 'Automatic / Artimation'
                : 'Manual'
            }
          />

          {values.collection.mode ===
            'automatic' && (
            <>
              <ReviewRow
                label="Collection Target"
                value={
                  values.collection
                    .automatic
                    .target ||
                  'Not configured'
                }
              />

              <ReviewRow
                label="Collection Instructions"
                value={
                  values.collection
                    .automatic
                    .playwrightInstructions ||
                  'Not configured'
                }
              />
            </>
          )}

          {values.collection.mode ===
            'manual' && (
            <ReviewRow
              label="Collection Instructions"
              value={
                values.collection
                  .manual
                  .instructions ||
                'No instructions'
              }
            />
          )}
        </Stack>
      </Paper>
    </Stack>
  )
}
