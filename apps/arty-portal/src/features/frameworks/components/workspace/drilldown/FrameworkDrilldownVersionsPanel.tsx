import HistoryRoundedIcon from '@mui/icons-material/HistoryRounded'
import VerifiedRoundedIcon from '@mui/icons-material/VerifiedRounded'

import {
  Alert,
  Box,
  Card,
  CardActionArea,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import type {
  FrameworkDetail,
  FrameworkVersionSummary,
} from '../../../../../services/api/frameworks'

import {
  orderedFrameworkVersionPresentations,
  type FrameworkVersionPresentationState,
} from './frameworkVersionPresentation'

type Props = {
  framework: FrameworkDetail
  selectedVersionId: string | null
  onSelectVersion: (
    versionId: string,
  ) => void
}

function dateLabel(
  version: FrameworkVersionSummary,
) {
  const raw =
    version.publishedAtUtc ??
    version.createdAtUtc

  const date =
    new Date(raw)

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return 'Date unavailable'
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
    },
  ).format(date)
}

function lifecycleColor(
  state: FrameworkVersionPresentationState,
):
  | 'success'
  | 'info'
  | 'warning'
  | 'default' {
  switch (state) {
    case 'Current':
      return 'success'

    case 'Superseded':
      return 'warning'

    case 'Draft':
      return 'info'

    default:
      return 'default'
  }
}

export default function FrameworkDrilldownVersionsPanel(
  {
    framework,
    selectedVersionId,
    onSelectVersion,
  }: Props,
) {
  const versions =
    orderedFrameworkVersionPresentations(
      framework,
    )

  return (
    <Stack
      spacing={2}
      data-testid="framework-version-history"
    >
      <Alert
        severity="info"
        icon={<HistoryRoundedIcon />}
      >
        Current, Superseded, and Historical are derived presentation states.
        Published remains the immutable persistence lifecycle. Superseded and
        Historical versions are retained for pinned Assessments, auditability,
        and exact-version historical reproduction.
      </Alert>

      <Stack spacing={1.5}>
        {versions.map(
          ({
            version,
            presentation,
          }) => {
            const selected =
              selectedVersionId ===
              version.id

            return (
              <Card
                key={version.id}
                variant="outlined"
                data-testid="framework-version-row"
                sx={{
                  borderWidth:
                    selected
                      ? 2
                      : 1,
                }}
              >
                <CardActionArea
                  onClick={() =>
                    onSelectVersion(
                      version.id,
                    )
                  }
                  aria-pressed={
                    selected
                  }
                  aria-current={
                    presentation.state ===
                    'Current'
                      ? 'true'
                      : undefined
                  }
                >
                  <CardContent>
                    <Stack
                      direction={{
                        xs: 'column',
                        sm: 'row',
                      }}
                      spacing={1.5}
                      sx={{
                        justifyContent:
                          'space-between',
                        alignItems: {
                          xs: 'flex-start',
                          sm: 'center',
                        },
                      }}
                    >
                      <Box
                        sx={{
                          minWidth: 0,
                          flex: 1,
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
                            variant="subtitle1"
                            sx={{
                              fontWeight:
                                700,
                            }}
                          >
                            {version.versionLabel}
                          </Typography>

                          <Chip
                            size="small"
                            color={lifecycleColor(
                              presentation.state,
                            )}
                            label={
                              presentation.label
                            }
                            icon={
                              presentation.state ===
                                'Current'
                                ? (
                                  <VerifiedRoundedIcon />
                                )
                                : undefined
                            }
                          />

                          {selected && (
                            <Chip
                              size="small"
                              variant="outlined"
                              label="Selected"
                            />
                          )}
                        </Stack>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                          sx={{
                            mt: 0.75,
                          }}
                        >
                          {presentation.description}
                        </Typography>
                      </Box>

                      <Stack
                        spacing={0.4}
                        sx={{
                          minWidth: {
                            sm: 210,
                          },
                        }}
                      >
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Persistence lifecycle
                        </Typography>

                        <Typography
                          variant="body2"
                          sx={{
                            fontWeight:
                              600,
                          }}
                        >
                          {presentation.persistenceStatus}
                        </Typography>

                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          {dateLabel(
                            version,
                          )}
                        </Typography>
                      </Stack>
                    </Stack>

                    <Stack
                      direction="row"
                      spacing={2}
                      useFlexGap
                      sx={{
                        mt: 1.5,
                        flexWrap:
                          'wrap',
                      }}
                    >
                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        Revision: {version.revision}
                      </Typography>

                      {version.level && (
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Level: {version.level}
                        </Typography>
                      )}

                      {version.profile && (
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Profile: {version.profile}
                        </Typography>
                      )}
                    </Stack>
                  </CardContent>
                </CardActionArea>
              </Card>
            )
          },
        )}
      </Stack>
    </Stack>
  )
}