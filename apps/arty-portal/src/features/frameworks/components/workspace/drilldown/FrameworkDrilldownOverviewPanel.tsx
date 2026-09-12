import {
  Box,
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import type {
  FrameworkDrilldownOverview,
} from '../../../../../services/api/frameworks'

type Props = {
  overview: FrameworkDrilldownOverview
}

function MetricCard(
  props: {
    label: string
    value: number | string
    detail: string
  },
) {
  return (
    <Card
      variant="outlined"
      sx={{
        height: '100%',
      }}
    >
      <CardContent>
        <Typography
          variant="overline"
          color="text.secondary"
        >
          {props.label}
        </Typography>

        <Typography
          variant="h4"
          sx={{
            mt: 0.5,
            fontWeight: 800,
          }}
        >
          {props.value}
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt: 0.75,
          }}
        >
          {props.detail}
        </Typography>
      </CardContent>
    </Card>
  )
}

export default function FrameworkDrilldownOverviewPanel(
  props: Props,
) {
  const {
    overview,
  } = props

  return (
    <Stack spacing={2.5}>
      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            sm:
              'repeat(2,minmax(0,1fr))',
            xl:
              'repeat(5,minmax(0,1fr))',
          },
          gap: 1.5,
        }}
      >
        <MetricCard
          label="Domains"
          value={overview.domainCount}
          detail="Canonical Domain / Family nodes"
        />

        <MetricCard
          label="Controls"
          value={overview.controlCount}
          detail="Control / Requirement nodes"
        />

        <MetricCard
          label="Objectives"
          value={overview.objectiveCount}
          detail="Assessment Objectives"
        />

        <MetricCard
          label="Assessments"
          value={
            overview.relationships
              .assessmentCount
          }
          detail="Exact-version Assessment usage"
        />

        <MetricCard
          label="Mapped Artifacts"
          value={
            overview.relationships
              .organizationArtifactMappingCount
          }
          detail="Organization Artifact mappings"
        />
      </Box>

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            lg:
              'minmax(0,1.3fr) minmax(320px,.7fr)',
          },
          gap: 2,
        }}
      >
        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.75}>
              <Stack
                direction={{
                  xs:
                    'column',
                  sm:
                    'row',
                }}
                spacing={1}
                sx={{
                  justifyContent:
                    'space-between',
                  alignItems: {
                    sm:
                      'center',
                  },
                }}
              >
                <Box>
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight: 800,
                    }}
                  >
                    Framework Metadata
                  </Typography>

                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    Canonical source and lifecycle metadata for the selected version.
                  </Typography>
                </Box>

                {overview.version && (
                  <Chip
                    label={
                      overview.version
                        .isCurrentPublished
                        ? 'Current'
                        : overview.version
                            .status
                    }
                    color={
                      overview.version
                        .isCurrentPublished
                        ? 'success'
                        : 'default'
                    }
                    variant="outlined"
                  />
                )}
              </Stack>

              <Box
                sx={{
                  display: 'grid',
                  gridTemplateColumns: {
                    xs:
                      '1fr',
                    sm:
                      'repeat(2,minmax(0,1fr))',
                  },
                  gap: 1.25,
                }}
              >
                {[
                  [
                    'Framework',
                    overview.name,
                  ],
                  [
                    'Code',
                    overview.code,
                  ],
                  [
                    'Layer',
                    overview.layer,
                  ],
                  [
                    'Version',
                    overview.version
                      ?.versionLabel ??
                      'No version',
                  ],
                  [
                    'Revision',
                    overview.version
                      ?.revision ??
                      'Not available',
                  ],
                  [
                    'Level',
                    overview.version
                      ?.level ??
                      'Not specified',
                  ],
                ].map(
                  ([
                    label,
                    value,
                  ]) => (
                    <Box
                      key={label}
                      sx={{
                        p: 1.5,
                        border: 1,
                        borderColor:
                          'divider',
                        borderRadius: 1.5,
                      }}
                    >
                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {label}
                      </Typography>

                      <Typography
                        variant="body2"
                        sx={{
                          mt: 0.25,
                          fontWeight: 700,
                        }}
                      >
                        {value}
                      </Typography>
                    </Box>
                  ),
                )}
              </Box>

              <Typography
                variant="body2"
                color="text.secondary"
              >
                {overview.description ??
                  'No Framework description is available.'}
              </Typography>
            </Stack>
          </CardContent>
        </Card>

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <Typography
                variant="h6"
                sx={{
                  fontWeight: 800,
                }}
              >
                Scoring
              </Typography>

              {overview.scoring ? (
                <>
                  <Typography
                    sx={{
                      fontWeight: 700,
                    }}
                  >
                    {overview.scoring.name}
                  </Typography>

                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    Method: {overview.scoring.method}
                  </Typography>

                  <Typography
                    variant="body2"
                  >
                    Initial Score:{' '}
                    <strong>
                      {overview.scoring.initialScore}
                    </strong>
                  </Typography>

                  <Typography
                    variant="body2"
                  >
                    Maximum Score:{' '}
                    <strong>
                      {overview.scoring.maximumScore ??
                        'Not bounded'}
                    </strong>
                  </Typography>

                  <Typography
                    variant="body2"
                  >
                    Scoring Rules:{' '}
                    <strong>
                      {overview.scoring.ruleCount}
                    </strong>
                  </Typography>

                  <Typography
                    variant="body2"
                  >
                    Score-Bearing Nodes:{' '}
                    <strong>
                      {overview.scoring.scoreBearingNodeCount}
                    </strong>
                  </Typography>
                </>
              ) : (
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  No scoring profile is configured for this Framework Version.
                </Typography>
              )}
            </Stack>
          </CardContent>
        </Card>
      </Box>
    </Stack>
  )
}