import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import ArrowForwardRoundedIcon from '@mui/icons-material/ArrowForwardRounded'

import type {
  OrganizationArtifactDetail,
  OrganizationArtifactObjectiveMapping,
} from '../../../../services/api/organizationArtifacts'

import type {
  ArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

type Props = {
  detail:
    OrganizationArtifactDetail
  onNavigateTab: (
    tab:
      ArtifactWorkspaceTab,
  ) => void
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

function SectionTitle(
  props: {
    title: string
    description?: string
  },
) {
  return (
    <Box>
      <Typography
        variant="h6"
        sx={{
          fontWeight:
            800,
        }}
      >
        {props.title}
      </Typography>

      {props.description && (
        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              0.35,
          }}
        >
          {props.description}
        </Typography>
      )}
    </Box>
  )
}

function EmptyText(
  props: {
    children:
      React.ReactNode
  },
) {
  return (
    <Typography
      variant="body2"
      color="text.secondary"
    >
      {props.children}
    </Typography>
  )
}

function buildMappingGroups(
  mappings:
    readonly OrganizationArtifactObjectiveMapping[],
) {
  const groups =
    new Map<
      string,
      number
    >()

  for (
    const mapping
    of mappings
  ) {
    /*
     * The current canonical projection exposes DomainTitle but
     * not a separate framework-family property. Use only the
     * persisted snapshot that exists rather than fabricating a
     * family label.
     */
    const label =
      mapping.domainTitle
        ?.trim() ||
      mapping.controlTitle
        ?.trim() ||
      'Other mappings'

    groups.set(
      label,
      (
        groups.get(
          label,
        ) ??
        0
      ) +
      1,
    )
  }

  return [
    ...groups.entries(),
  ]
    .sort(
      (
        left,
        right,
      ) =>
        right[1] -
          left[1] ||
        left[0]
          .localeCompare(
            right[0],
          ),
    )
}

export default function ArtifactWorkspaceOverview(
  props: Props,
) {
  const artifact =
    props.detail.artifact

  const configuration =
    props.detail.configuration

  const mappings =
    props.detail
      .objectiveMappings ??
    []

  const assessmentUses =
    props.detail
      .assessmentUses ??
    []

  const applicability =
    props.detail
      .applicability ??
    []

  const mappingGroups =
    buildMappingGroups(
      mappings,
    )

  const collectionTitle =
    artifact.collectionMethod ===
      'Automatic'
      ? 'Automation Collection Instructions'
      : 'Collection Instructions'

  const activity =
    [
      artifact.restoredAtUtc
        ? {
            key:
              `restored:${artifact.restoredAtUtc}`,
            label:
              'Artifact restored',
            at:
              artifact.restoredAtUtc,
          }
        : null,

      artifact.updatedAtUtc
        ? {
            key:
              `updated:${artifact.updatedAtUtc}`,
            label:
              'Artifact updated',
            at:
              artifact.updatedAtUtc,
          }
        : null,

      {
        key:
          `created:${artifact.createdAtUtc}`,
        label:
          'Artifact created',
        at:
          artifact.createdAtUtc,
      },
    ]
      .filter(
        (
          value,
        ): value is {
          key: string
          label: string
          at: string
        } =>
          value !==
          null,
      )
      .sort(
        (
          left,
          right,
        ) =>
          new Date(
            right.at,
          ).getTime() -
          new Date(
            left.at,
          ).getTime(),
      )
      .slice(
        0,
        5,
      )

  return (
    <Stack spacing={2}>
      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            xl:
              'minmax(0,1.35fr) minmax(360px,.65fr)',
          },
          gap:
            2,
          alignItems:
            'stretch',
        }}
      >
        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <SectionTitle
                title="Description"
                description="What this Artifact represents and why it exists."
              />

              <Typography
                variant="body1"
                sx={{
                  lineHeight:
                    1.7,
                  whiteSpace:
                    'pre-wrap',
                }}
              >
                {
                  artifact.description
                    ?.trim() ||
                  'No description has been provided for this Artifact.'
                }
              </Typography>
            </Stack>
          </CardContent>
        </Card>

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <SectionTitle
                title="Version Snapshot"
                description="Derived from the canonical Artifact version relationship."
              />

              <Box
                sx={{
                  display:
                    'grid',
                  gridTemplateColumns:
                    'repeat(3,minmax(0,1fr))',
                  gap:
                    1.5,
                }}
              >
                <Box>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Versions
                  </Typography>

                  <Typography
                    variant="h5"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    {
                      artifact.versionCount
                    }
                  </Typography>
                </Box>

                <Box>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Current
                  </Typography>

                  <Typography
                    variant="body2"
                    sx={{
                      mt:
                        0.5,
                      fontWeight:
                        700,
                    }}
                  >
                    {
                      artifact.currentVersionId
                        ? 'Available'
                        : 'None'
                    }
                  </Typography>
                </Box>

                <Box>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Finalized
                  </Typography>

                  <Typography
                    variant="body2"
                    sx={{
                      mt:
                        0.5,
                      fontWeight:
                        700,
                    }}
                  >
                    {
                      artifact.currentFinalizedVersionId
                        ? 'Available'
                        : 'None'
                    }
                  </Typography>
                </Box>
              </Box>

              <Button
                size="small"
                endIcon={
                  <ArrowForwardRoundedIcon />
                }
                onClick={() =>
                  props.onNavigateTab(
                    'versions',
                  )
                }
                sx={{
                  alignSelf:
                    'flex-start',
                }}
              >
                View Versions
              </Button>
            </Stack>
          </CardContent>
        </Card>
      </Box>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            lg:
              'repeat(2,minmax(0,1fr))',
          },
          gap:
            2,
        }}
      >
        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  alignItems:
                    'center',
                  justifyContent:
                    'space-between',
                }}
              >
                <SectionTitle
                  title="Control Mappings"
                  description="Canonical Objective relationships grouped by available framework snapshots."
                />

                <Chip
                  size="small"
                  label={
                    artifact.objectiveMappingCount
                  }
                />
              </Stack>

              {mappingGroups.length ===
                0 ? (
                <EmptyText>
                  No Objective mappings are configured.
                </EmptyText>
              ) : (
                <Stack spacing={1}>
                  {mappingGroups
                    .slice(
                      0,
                      5,
                    )
                    .map(
                      (
                        [
                          label,
                          count,
                        ],
                      ) => (
                        <Stack
                          key={label}
                          direction="row"
                          spacing={1}
                          sx={{
                            alignItems:
                              'center',
                            justifyContent:
                              'space-between',
                            py:
                              0.5,
                          }}
                        >
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight:
                                650,
                              minWidth:
                                0,
                            }}
                          >
                            {label}
                          </Typography>

                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              count
                            }
                          />
                        </Stack>
                      ),
                    )}
                </Stack>
              )}

              <Button
                size="small"
                endIcon={
                  <ArrowForwardRoundedIcon />
                }
                onClick={() =>
                  props.onNavigateTab(
                    'control-mappings',
                  )
                }
                sx={{
                  alignSelf:
                    'flex-start',
                }}
              >
                View All Mappings
              </Button>
            </Stack>
          </CardContent>
        </Card>

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  alignItems:
                    'center',
                  justifyContent:
                    'space-between',
                }}
              >
                <SectionTitle
                  title="Assessments Using"
                  description="Assessment relationships derived from canonical Artifact associations."
                />

                <Chip
                  size="small"
                  label={
                    artifact.assessmentUseCount
                  }
                />
              </Stack>

              {assessmentUses.length ===
                0 ? (
                <EmptyText>
                  This Artifact is not currently associated with an Assessment.
                </EmptyText>
              ) : (
                <Stack spacing={1}>
                  {assessmentUses
                    .slice(
                      0,
                      5,
                    )
                    .map(
                      (
                        usage,
                        index,
                      ) => (
                        <Box
                          key={
                            usage.associationId
                          }
                          sx={{
                            p:
                              1.25,
                            border:
                              1,
                            borderColor:
                              'divider',
                            borderRadius:
                              1.5,
                          }}
                        >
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
                                  'center',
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
                                    750,
                                }}
                              >
                                Linked Assessment {index + 1}
                              </Typography>

                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                Linked {
                                  formatTimestamp(
                                    usage.linkedAtUtc,
                                  )
                                }
                              </Typography>
                            </Box>

                            <Chip
                              size="small"
                              variant="outlined"
                              label={
                                `${usage.assessmentFrameworkNodeIds.length} Objective reference${usage.assessmentFrameworkNodeIds.length === 1 ? '' : 's'}`
                              }
                            />
                          </Stack>
                        </Box>
                      ),
                    )}
                </Stack>
              )}

              <Button
                size="small"
                endIcon={
                  <ArrowForwardRoundedIcon />
                }
                onClick={() =>
                  props.onNavigateTab(
                    'assessments-using',
                  )
                }
                sx={{
                  alignSelf:
                    'flex-start',
                }}
              >
                View Assessment Usage
              </Button>
            </Stack>
          </CardContent>
        </Card>
      </Box>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            lg:
              'repeat(2,minmax(0,1fr))',
          },
          gap:
            2,
        }}
      >
        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <SectionTitle
                title={collectionTitle}
                description={
                  artifact.collectionMethod ===
                    'Automatic'
                    ? 'Collection intent for this Artifact. Connector and execution configuration remain governed by Automation.'
                    : 'Instructions for collecting this Artifact manually.'
                }
              />

              <Typography
                variant="body2"
                sx={{
                  lineHeight:
                    1.7,
                  whiteSpace:
                    'pre-wrap',
                }}
              >
                {
                  configuration
                    ?.collectionInstructions
                    ?.trim() ||
                  'No collection instructions are configured.'
                }
              </Typography>

              {artifact.collectionMethod ===
                'Automatic' && (
                <Button
                  size="small"
                  endIcon={
                    <ArrowForwardRoundedIcon />
                  }
                  onClick={() =>
                    props.onNavigateTab(
                      'automation',
                    )
                  }
                  sx={{
                    alignSelf:
                      'flex-start',
                  }}
                >
                  View Automation
                </Button>
              )}
            </Stack>
          </CardContent>
        </Card>

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <SectionTitle
                title="Reviewer Guidance"
                description="Guidance for validating this Artifact when it is collected or reused."
              />

              <Typography
                variant="body2"
                sx={{
                  lineHeight:
                    1.7,
                  whiteSpace:
                    'pre-wrap',
                }}
              >
                {
                  configuration
                    ?.reviewerGuidance
                    ?.trim() ||
                  'No reviewer guidance is configured.'
                }
              </Typography>
            </Stack>
          </CardContent>
        </Card>
      </Box>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            lg:
              'repeat(2,minmax(0,1fr))',
          },
          gap:
            2,
        }}
      >
        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <SectionTitle
                title="Applicability"
                description="Current governed applicability assigned to this Artifact."
              />

              {applicability.length ===
                0 ? (
                <EmptyText>
                  No applicability is assigned.
                </EmptyText>
              ) : (
                <Stack spacing={1.25}>
                  {applicability.map(
                    selection => (
                      <Box
                        key={
                          selection.definitionId
                        }
                      >
                        <Typography
                          variant="caption"
                          color="text.secondary"
                          sx={{
                            display:
                              'block',
                            mb:
                              0.5,
                            fontWeight:
                              700,
                          }}
                        >
                          {
                            selection.name
                          }
                        </Typography>

                        <Stack
                          direction="row"
                          spacing={0.75}
                          useFlexGap
                          sx={{
                            flexWrap:
                              'wrap',
                          }}
                        >
                          {selection.values.map(
                            value => (
                              <Chip
                                key={
                                  value.valueId
                                }
                                size="small"
                                variant="outlined"
                                label={
                                  value.name
                                }
                              />
                            ),
                          )}
                        </Stack>
                      </Box>
                    ),
                  )}
                </Stack>
              )}

              <Button
                size="small"
                endIcon={
                  <ArrowForwardRoundedIcon />
                }
                onClick={() =>
                  props.onNavigateTab(
                    'details',
                  )
                }
                sx={{
                  alignSelf:
                    'flex-start',
                }}
              >
                View Details
              </Button>
            </Stack>
          </CardContent>
        </Card>

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <SectionTitle
                title="Recent Activity"
                description="Derived only from canonical Artifact timestamps available in the current projection."
              />

              {activity.map(
                event => (
                  <Stack
                    key={
                      event.key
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

                    <Box>
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            700,
                        }}
                      >
                        {event.label}
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {
                          formatTimestamp(
                            event.at,
                          )
                        }
                      </Typography>
                    </Box>
                  </Stack>
                ),
              )}

              <Alert
                severity="info"
                variant="outlined"
              >
                Full immutable audit activity remains distinct from this timestamp summary and is surfaced through the History workspace.
              </Alert>

              <Button
                size="small"
                endIcon={
                  <ArrowForwardRoundedIcon />
                }
                onClick={() =>
                  props.onNavigateTab(
                    'history',
                  )
                }
                sx={{
                  alignSelf:
                    'flex-start',
                }}
              >
                View History
              </Button>
            </Stack>
          </CardContent>
        </Card>
      </Box>
    </Stack>
  )
}
