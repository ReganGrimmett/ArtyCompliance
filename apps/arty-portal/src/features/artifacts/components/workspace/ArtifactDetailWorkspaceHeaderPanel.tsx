import {
  Box,
  Chip,
  Paper,
  Typography,
} from '@mui/material'

import type {
  ReactNode,
} from 'react'

import type {
  OrganizationArtifactLibraryItem,
} from '../../../../services/api/organizationArtifacts'

import {
  resolveArtifactLifecyclePresentation,
} from './ArtifactInventoryLifecyclePresentation'

import ArtifactWorkspaceHeader from './ArtifactWorkspaceHeader'

type Props = {
  artifact:
    OrganizationArtifactLibraryItem
}

type ContextMetricProps = {
  label: string
  value: ReactNode
}

function ContextMetric(
  props: ContextMetricProps,
) {
  return (
    <Box
      sx={{
        minWidth:
          0,
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          fontWeight:
            750,
          letterSpacing:
            '0.025em',
          textTransform:
            'uppercase',
        }}
      >
        {props.label}
      </Typography>

      <Box
        sx={{
          mt:
            0.45,
          minHeight:
            26,
          display:
            'flex',
          alignItems:
            'center',
          minWidth:
            0,
        }}
      >
        {props.value}
      </Box>
    </Box>
  )
}

function TextValue(
  props: {
    value:
      string |
      null |
      undefined
  },
) {
  return (
    <Typography
      variant="body2"
      sx={{
        fontWeight:
          700,
        minWidth:
          0,
        overflow:
          'hidden',
        textOverflow:
          'ellipsis',
        whiteSpace:
          'nowrap',
      }}
      title={
        props.value?.trim() ||
        'Not specified'
      }
    >
      {
        props.value?.trim() ||
        'Not specified'
      }
    </Typography>
  )
}

export default function ArtifactDetailWorkspaceHeaderPanel(
  props: Props,
) {
  const {
    artifact,
  } =
    props

  const lifecycle =
    resolveArtifactLifecyclePresentation(
      artifact.status,
      artifact.isArchived,
      artifact.isDeleted,
    )

  return (
    <Paper
      component="section"
      aria-label="Artifact identity and workspace context"
      data-testid="artifact-detail-workspace-header-panel"
      variant="outlined"
      sx={{
        borderRadius:
          3,
        overflow:
          'hidden',
      }}
    >
      <Box
        sx={{
          p: {
            xs:
              2,
            md:
              2.5,
          },
        }}
      >
        <ArtifactWorkspaceHeader
          artifact={
            artifact
          }
        />
      </Box>

      <Box
        sx={{
          borderTop:
            1,
          borderColor:
            'divider',
          bgcolor:
            'action.hover',
          px: {
            xs:
              2,
            md:
              2.5,
          },
          py:
            1.75,
        }}
      >
        <Box
          sx={{
            display:
              'grid',
            gridTemplateColumns: {
              xs:
                '1fr',
              sm:
                'repeat(2,minmax(0,1fr))',
              md:
                'repeat(3,minmax(0,1fr))',
              xl:
                'repeat(6,minmax(0,1fr))',
            },
            gap: {
              xs:
                1.75,
              md:
                2.25,
            },
          }}
        >
          <ContextMetric
            label="Lifecycle"
            value={
              <Chip
                size="small"
                color={
                  lifecycle.color
                }
                variant={
                  lifecycle.variant
                }
                label={
                  lifecycle.label
                }
                aria-label={
                  `Artifact lifecycle: ${lifecycle.label}`
                }
                sx={{
                  fontWeight:
                    750,
                }}
              />
            }
          />

          <ContextMetric
            label="Type"
            value={
              <TextValue
                value={
                  artifact.artifactType
                }
              />
            }
          />

          <ContextMetric
            label="Collection"
            value={
              <TextValue
                value={
                  artifact.collectionMethod
                }
              />
            }
          />

          <ContextMetric
            label="Framework"
            value={
              <TextValue
                value={
                  artifact.frameworkName ??
                  'Not mapped'
                }
              />
            }
          />

          <ContextMetric
            label="Objective Mappings"
            value={
              <Typography
                variant="body2"
                sx={{
                  fontWeight:
                    800,
                }}
              >
                {
                  artifact
                    .objectiveMappingCount
                }
              </Typography>
            }
          />

          <ContextMetric
            label="Assessments Using"
            value={
              <Typography
                variant="body2"
                sx={{
                  fontWeight:
                    800,
                }}
              >
                {
                  artifact
                    .assessmentUseCount
                }
              </Typography>
            }
          />
        </Box>
      </Box>
    </Paper>
  )
}
