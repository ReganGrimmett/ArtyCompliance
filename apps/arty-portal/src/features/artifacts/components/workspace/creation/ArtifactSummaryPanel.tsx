import {
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Typography,
} from '@mui/material'

import type {
  ArtifactDefinitionCreationDraft,
} from '../../../models/artifactDefinitionCreationWizardModel'

import type {
  ArtifactFrameworkOption,
} from './ArtifactObjectiveSelectorModel'

type Props = {
  values:
    ArtifactDefinitionCreationDraft
  framework:
    ArtifactFrameworkOption | null
}

export default function ArtifactSummaryPanel(
  props: Props,
) {
  const {
    values,
  } = props

  return (
    <Card
      variant="outlined"
      sx={{
        position: {
          lg:
            'sticky',
        },
        top: {
          lg:
            16,
        },
      }}
    >
      <CardContent>
        <Stack spacing={1.5}>
          <Typography
            variant="overline"
            color="text.secondary"
          >
            Artifact Summary
          </Typography>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight:
                750,
            }}
          >
            {
              values.identity.name ||
              'New Organization Artifact'
            }
          </Typography>

          <Chip
            size="small"
            variant="outlined"
            label={
              values.identity
                .artifactTypeName ||
              values.identity
                .artifactTypeKey ||
              'Artifact type not selected'
            }
            sx={{
              alignSelf:
                'flex-start',
            }}
          />

          <Divider />

          <div>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Framework
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  650,
              }}
            >
              {
                props.framework
                  ?.name ??
                'Not selected'
              }
            </Typography>
          </div>

          <div>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Objectives
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  650,
              }}
            >
              {
                values.mappings
                  .objectiveMappings
                  .length
              } mapped
            </Typography>
          </div>

          <div>
            <Typography
              variant="caption"
              color="text.secondary"
            >
              Collection
            </Typography>

            <Typography
              variant="body2"
              sx={{
                fontWeight:
                  650,
              }}
            >
              {
                values.collection.mode ===
                'automatic'
                  ? 'Automatic / Artimation'
                  : 'Manual'
              }
            </Typography>
          </div>
        </Stack>
      </CardContent>
    </Card>
  )
}
