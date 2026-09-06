import {
  Alert,
  Box,
  Stack,
  Typography,
} from '@mui/material'

import type {
  OrganizationArtifactAssessmentUse,
  OrganizationArtifactRecentActivity,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  activity:
    readonly OrganizationArtifactRecentActivity[]
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[]
}

function formatDateTime(
  value: string,
) {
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

function artifactActivityLabel(
  eventType: string,
) {
  switch (eventType) {
    case 'artifact.organization.created':
      return 'Artifact created'

    case 'artifact.organization.updated':
      return 'Artifact updated'

    case 'artifact.organization.archived':
      return 'Artifact archived'

    case 'artifact.organization.restored':
      return 'Artifact restored'

    case 'artifact.organization.deleted':
      return 'Artifact deleted'

    case 'artifact.organization.deleted_restored':
      return 'Deleted Artifact restored'

    case 'artifact.organization.duplicated':
      return 'Artifact duplicated'

    case 'artifact.applicability.replaced':
      return 'Applicability updated'

    case 'artifact.assessment.linked':
      return 'Linked to Assessment'

    default: {
      const segment =
        eventType
          .split('.')
          .filter(Boolean)
          .at(-1) ??
        'activity'

      return segment
        .replace(
          /[_-]+/g,
          ' ',
        )
        .replace(
          /\b\w/g,
          value =>
            value.toUpperCase(),
        )
    }
  }
}

export default function ArtifactRecentActivityPreview(
  props: Props,
) {
  const assessmentNameById =
    new Map(
      props.assessmentUses
        .filter(
          usage =>
            Boolean(
              usage.assessmentName
                ?.trim(),
            ),
        )
        .map(
          usage => [
            usage.assessmentId,
            usage.assessmentName!
              .trim(),
          ],
        ),
    )

  const activity =
    [
      ...props.activity,
    ]
      .sort(
        (
          left,
          right,
        ) =>
          new Date(
            right.occurredAtUtc,
          ).getTime() -
          new Date(
            left.occurredAtUtc,
          ).getTime(),
      )
      .slice(
        0,
        5,
      )

  if (activity.length === 0) {
    return (
      <Alert
        severity="info"
        variant="outlined"
      >
        No Artifact activity has been recorded yet.
      </Alert>
    )
  }

  return (
    <Stack spacing={1.5}>
      {activity.map(
        event => {
          const assessmentName =
            event.assessmentId
              ? assessmentNameById.get(
                  event.assessmentId,
                )
              : null

          const actorContext =
            event.designation
              ?.trim() ||
            event.accessPath
              ?.trim() ||
            null

          return (
            <Stack
              key={
                event.auditEventId
              }
              direction="row"
              spacing={1.5}
              sx={{
                alignItems:
                  'flex-start',
              }}
            >
              <Box
                sx={{
                  width:
                    8,
                  height:
                    8,
                  borderRadius:
                    '50%',
                  bgcolor:
                    'text.secondary',
                  mt:
                    0.75,
                  flexShrink:
                    0,
                }}
              />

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
                      750,
                  }}
                >
                  {
                    artifactActivityLabel(
                      event.eventType,
                    )
                  }
                </Typography>

                {assessmentName && (
                  <Typography
                    variant="caption"
                    color="text.secondary"
                    sx={{
                      display:
                        'block',
                    }}
                  >
                    Assessment: {
                      assessmentName
                    }
                  </Typography>
                )}

                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{
                    display:
                      'block',
                  }}
                >
                  {
                    formatDateTime(
                      event.occurredAtUtc,
                    )
                  }
                  {actorContext
                    ? ` · ${actorContext}`
                    : ''}
                </Typography>
              </Box>
            </Stack>
          )
        },
      )}
    </Stack>
  )
}
