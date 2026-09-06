import {
  Alert,
  Box,
  Button,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import OpenInNewRoundedIcon from '@mui/icons-material/OpenInNewRounded'

import {
  useNavigate,
} from 'react-router-dom'

import type {
  OrganizationArtifactAssessmentUse,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[]
}

function formatDate(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return null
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
    },
  ).format(date)
}

function formatDateTime(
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

export default function ArtifactAssessmentUsagePreview(
  props: Props,
) {
  const navigate =
    useNavigate()

  const visibleUses =
    [
      ...props.assessmentUses,
    ]
      .filter(
        usage =>
          usage.isActive,
      )
      .sort(
        (
          left,
          right,
        ) =>
          new Date(
            right.lastActivityAtUtc ??
            right.linkedAtUtc,
          ).getTime() -
          new Date(
            left.lastActivityAtUtc ??
            left.linkedAtUtc,
          ).getTime(),
      )
      .slice(
        0,
        5,
      )

  if (visibleUses.length === 0) {
    return (
      <Alert
        severity="info"
        variant="outlined"
      >
        This Artifact is not currently associated with an active Assessment.
      </Alert>
    )
  }

  return (
    <Stack spacing={1}>
      {visibleUses.map(
        usage => {
          const assessmentName =
            usage.assessmentName
              ?.trim() ||
            'Assessment'

          const artifactDueDate =
            formatDate(
              usage.artifactDueDate,
            )

          return (
            <Box
              key={
                usage.associationId
              }
              sx={{
                p:
                  1.5,
                border:
                  1,
                borderColor:
                  'divider',
                borderRadius:
                  1.5,
              }}
            >
              <Stack spacing={1.25}>
                <Stack
                  direction={{
                    xs:
                      'column',
                    sm:
                      'row',
                  }}
                  spacing={1}
                  sx={{
                    alignItems: {
                      sm:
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
                    }}
                  >
                    <Typography
                      variant="body2"
                      sx={{
                        fontWeight:
                          800,
                        overflowWrap:
                          'anywhere',
                      }}
                    >
                      {assessmentName}
                    </Typography>

                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      Last activity {
                        formatDateTime(
                          usage.lastActivityAtUtc ??
                          usage.linkedAtUtc,
                        )
                      }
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
                    {usage.assessmentType && (
                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          usage.assessmentType
                        }
                      />
                    )}

                    {usage.assessmentStatus && (
                      <Chip
                        size="small"
                        label={
                          usage.assessmentStatus
                        }
                      />
                    )}
                  </Stack>
                </Stack>

                <Stack
                  direction="row"
                  spacing={1.5}
                  useFlexGap
                  sx={{
                    flexWrap:
                      'wrap',
                    alignItems:
                      'center',
                  }}
                >
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    {
                      usage
                        .assessmentFrameworkNodeIds
                        .length
                    } Objective reference{
                      usage
                        .assessmentFrameworkNodeIds
                        .length ===
                      1
                        ? ''
                        : 's'
                    }
                  </Typography>

                  {artifactDueDate && (
                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      Artifact due {
                        artifactDueDate
                      }
                    </Typography>
                  )}
                </Stack>

                <Button
                  size="small"
                  variant="text"
                  endIcon={
                    <OpenInNewRoundedIcon />
                  }
                  onClick={() =>
                    navigate(
                      `/assessments/${encodeURIComponent(
                        usage.assessmentId,
                      )}`,
                    )
                  }
                  sx={{
                    alignSelf:
                      'flex-start',
                  }}
                >
                  View Assessment
                </Button>
              </Stack>
            </Box>
          )
        },
      )}
    </Stack>
  )
}
