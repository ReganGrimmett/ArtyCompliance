import {
  Box,
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import type {
  OrganizationArtifactLibraryItem,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  artifact:
    OrganizationArtifactLibraryItem
}

function formatTimestamp(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return 'Not available'
  }

  const date =
    new Date(value)

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return value
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      year:
        'numeric',
      month:
        'short',
      day:
        'numeric',
      hour:
        'numeric',
      minute:
        '2-digit',
    },
  ).format(date)
}

function SummaryItem(
  props: {
    label: string
    value: string
  },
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
          mb:
            0.35,
          fontWeight:
            700,
          letterSpacing:
            0.25,
        }}
      >
        {props.label}
      </Typography>

      <Typography
        variant="body1"
        sx={{
          fontWeight:
            700,
          overflow:
            'hidden',
          textOverflow:
            'ellipsis',
          whiteSpace:
            'nowrap',
        }}
        title={
          props.value
        }
      >
        {props.value}
      </Typography>
    </Box>
  )
}

export default function ArtifactWorkspaceHeader(
  props: Props,
) {
  const artifact =
    props.artifact

  const lastUpdated =
    artifact.updatedAtUtc ??
    artifact.createdAtUtc

  return (
    <Card
      variant="outlined"
      sx={{
        overflow:
          'hidden',
      }}
    >
      <CardContent
        sx={{
          p: {
            xs:
              2.25,
            md:
              3,
          },
          '&:last-child': {
            pb: {
              xs:
                2.25,
              md:
                3,
            },
          },
        }}
      >
        <Stack spacing={2.5}>
          <Stack
            direction={{
              xs:
                'column',
              md:
                'row',
            }}
            spacing={2}
            sx={{
              alignItems: {
                xs:
                  'stretch',
                md:
                  'flex-start',
              },
              justifyContent:
                'space-between',
            }}
          >
            <Box
              sx={{
                minWidth:
                  0,
                flex:
                  1,
              }}
            >
              <Stack
                direction="row"
                spacing={1}
                useFlexGap
                sx={{
                  alignItems:
                    'center',
                  flexWrap:
                    'wrap',
                }}
              >
                <Typography
                  variant="h4"
                  sx={{
                    fontWeight:
                      850,
                    lineHeight:
                      1.15,
                    overflowWrap:
                      'anywhere',
                  }}
                >
                  {artifact.name}
                </Typography>

                <Chip
                  size="small"
                  label={
                    artifact.isArchived
                      ? 'Archived'
                      : artifact.status
                  }
                  color={
                    artifact.isArchived
                      ? 'warning'
                      : 'default'
                  }
                />
              </Stack>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt:
                    0.75,
                }}
              >
                Organization Artifact
              </Typography>
            </Box>

            <Stack
              direction="row"
              spacing={0.75}
              useFlexGap
              sx={{
                flexWrap:
                  'wrap',
              }}
            >
              <Chip
                size="small"
                variant="outlined"
                label={
                  artifact.artifactType ||
                  'Artifact'
                }
              />

              <Chip
                size="small"
                variant="outlined"
                label={
                  artifact.collectionMethod ||
                  'Collection not specified'
                }
              />
            </Stack>
          </Stack>

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                sm:
                  'repeat(2,minmax(0,1fr))',
                xl:
                  'repeat(4,minmax(0,1fr))',
              },
              gap:
                2,
              pt:
                2,
              borderTop:
                1,
              borderColor:
                'divider',
            }}
          >
            <SummaryItem
              label="Type"
              value={
                artifact.artifactType ||
                'Artifact'
              }
            />

            <SummaryItem
              label="Framework"
              value={
                artifact.frameworkName ??
                'Not mapped'
              }
            />

            <SummaryItem
              label="Collection Type"
              value={
                artifact.collectionMethod ||
                'Not specified'
              }
            />

            <SummaryItem
              label="Last Updated"
              value={
                formatTimestamp(
                  lastUpdated,
                )
              }
            />
          </Box>
        </Stack>
      </CardContent>
    </Card>
  )
}
