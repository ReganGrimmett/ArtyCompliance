import type {
  ReactNode,
} from 'react'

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
  ArtifactApplicabilityDefinition,
} from '../../../../../services/api/artifactApplicabilityConfiguration'

import {
  parseExpectedFileExtensions,
} from '../../../models/organizationArtifactCreationModel'

import type {
  OrganizationArtifactCreationDraft,
} from '../../../models/organizationArtifactCreationModel'

type Props = {
  draft:
    OrganizationArtifactCreationDraft
  applicabilityDefinitions:
    readonly ArtifactApplicabilityDefinition[]
}

function Row(
  props: {
    label: string
    value: ReactNode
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
            700,
          mt:
            0.25,
        }}
      >
        {props.value}
      </Typography>
    </Box>
  )
}

export default function OrganizationArtifactReviewStep(
  props: Props,
) {
  const applicability =
    props.applicabilityDefinitions
      .map(
        definition => {
          const selectedIds =
            props.draft
              .applicability[
                definition.id
              ] ??
            []

          const values =
            definition.values.filter(
              value =>
                selectedIds.includes(
                  value.id,
                ),
            )

          return {
            definition,
            values,
          }
        },
      )
      .filter(
        value =>
          value.values.length >
          0,
      )

  return (
    <Stack spacing={2}>
      <div>
        <Typography
          variant="h6"
          sx={{
            fontWeight:
              800,
          }}
        >
          Review &amp; Create
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Confirm the canonical Artifact, Objective mappings, applicability, and collection configuration.
        </Typography>
      </div>

      <Paper
        variant="outlined"
        sx={{
          p:
            2.25,
        }}
      >
        <Stack spacing={2}>
          <Row
            label="Artifact Name"
            value={
              props.draft.name
            }
          />

          <Row
            label="Artifact Type"
            value={
              props.draft
                .artifactTypeName ||
              props.draft
                .artifactTypeKey
            }
          />

          <Row
            label="Description"
            value={
              props.draft
                .description ||
              'No description'
            }
          />

          <Divider />

          <Row
            label="Framework"
            value={
              `${props.draft.frameworkName} • ${props.draft.frameworkVersionLabel}`
            }
          />

          <Box>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Objective Mappings
            </Typography>

            <Stack
              direction="row"
              spacing={0.75}
              useFlexGap
              sx={{
                flexWrap:
                  'wrap',
                mt:
                  0.75,
              }}
            >
              {props.draft
                .objectives.map(
                  objective => (
                    <Chip
                      key={
                        objective.id
                      }
                      size="small"
                      variant="outlined"
                      label={
                        objective.code
                      }
                    />
                  ),
                )}
            </Stack>
          </Box>

          <Divider />

          <Box>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Applicability
            </Typography>

            {applicability.length ===
              0 ? (
              <Typography
                variant="body2"
                sx={{
                  mt:
                    0.5,
                }}
              >
                No applicability values selected
              </Typography>
            ) : (
              <Stack
                spacing={1}
                sx={{
                  mt:
                    0.75,
                }}
              >
                {applicability.map(
                  value => (
                    <Box
                      key={
                        value.definition.id
                      }
                    >
                      <Typography
                        variant="caption"
                        sx={{
                          fontWeight:
                            700,
                        }}
                      >
                        {value.definition.name}
                      </Typography>

                      <Typography
                        variant="body2"
                      >
                        {
                          value.values
                            .map(
                              option =>
                                option.name,
                            )
                            .join(', ')
                        }
                      </Typography>
                    </Box>
                  ),
                )}
              </Stack>
            )}
          </Box>

          <Divider />

          <Row
            label="Collection Method"
            value={
              props.draft
                .collectionMethod
            }
          />

          {props.draft
            .collectionMethod ===
            'Automatic' && (
            <Row
              label="Authentication Source"
              value={
                props.draft
                  .authenticationSourceName ||
                'Set after Artifact creation'
              }
            />
          )}

          <Row
            label="Source System"
            value={
              props.draft
                .sourceSystem ||
              'Not specified'
            }
          />

          <Row
            label="Expected Filename"
            value={
              props.draft
                .expectedFileNamePattern ||
              'Not specified'
            }
          />

          <Row
            label="Expected Extensions"
            value={
              parseExpectedFileExtensions(
                props.draft
                  .expectedFileExtensions,
              ).join(', ') ||
              'Not specified'
            }
          />
        </Stack>
      </Paper>

      {props.draft
        .collectionMethod ===
        'Automatic' ? (
        <Alert severity="info">
          This Artifact will be created with Automatic collection intent. Configure its actual collection workflow in the Artifact Automation workspace after creation.
        </Alert>
      ) : (
        <Alert severity="info">
          The Artifact, Objective mappings, applicability, and collection expectations will be persisted as one canonical creation intent.
        </Alert>
      )}
    </Stack>
  )
}
