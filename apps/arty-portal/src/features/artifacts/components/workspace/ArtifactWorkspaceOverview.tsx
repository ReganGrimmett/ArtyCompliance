import {
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import {
  useMemo,
} from 'react'

import {
  useNavigate,
} from 'react-router-dom'
import ArrowForwardRoundedIcon from '@mui/icons-material/ArrowForwardRounded'

import type {
  OrganizationArtifactDetail,
  OrganizationArtifactObjectiveMapping,
} from '../../../../services/api/organizationArtifacts'

import type {
  ArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

import ArtifactAssessmentUsagePreview from './ArtifactAssessmentUsagePreview'
import ArtifactRecentActivityPreview from './ArtifactRecentActivityPreview'
import GovernedRichTextViewer
  from '../../../../components/richtext/GovernedRichTextViewer'

import {
  createGovernedRichTextReferenceContext,
} from '../../../../components/richtext/GovernedRichTextReferenceContext'

import {
  openGovernedRichTextReferenceTarget,
} from '../../../../components/richtext/GovernedRichTextReferenceNavigation'

type Props = {
  detail:
    OrganizationArtifactDetail
  onNavigateTab: (
    tab:
      ArtifactWorkspaceTab,
  ) => void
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

  const navigate =
    useNavigate()

  const referenceContext =
    useMemo(
      () =>
        createGovernedRichTextReferenceContext({
          organizationId:
            artifact.ownerOrganizationId,
          currentAssessmentId:
            null,
          onOpenTarget:
            target =>
              openGovernedRichTextReferenceTarget(
                navigate,
                artifact.ownerOrganizationId,
                target,
                null,
              ),
        }),
      [
        artifact.ownerOrganizationId,
        navigate,
      ],
    )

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

              <GovernedRichTextViewer
                referenceContext={referenceContext}
                imageAssets={{
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                attachmentAssets={{
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                commentContext={{
                  resourceType:
                    'ArtifactNarrative',
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                  fieldKey:
                    'Description',
                  canCollaborate:
                    false,
                  canAnchor:
                    false,
                }}
                value={
                  props.detail
                    .richText
                    ?.description ??
                  null
                }
                emptyText="No description has been provided for this Artifact."
              />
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
                  description="Canonical Objective relationships summarized by Domain / Family snapshots."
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

              <ArtifactAssessmentUsagePreview
                assessmentUses={
                  assessmentUses
                }
              />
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

              <GovernedRichTextViewer
                referenceContext={referenceContext}
                imageAssets={{
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                attachmentAssets={{
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                commentContext={{
                  resourceType:
                    'ArtifactNarrative',
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                  fieldKey:
                    'CollectionInstructions',
                  canCollaborate:
                    false,
                  canAnchor:
                    false,
                }}
                value={
                  props.detail
                    .richText
                    ?.collectionInstructions ??
                  null
                }
                emptyText="No collection instructions have been provided."
              />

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

              <GovernedRichTextViewer
                referenceContext={referenceContext}
                imageAssets={{
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                attachmentAssets={{
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                }}
                commentContext={{
                  resourceType:
                    'ArtifactNarrative',
                  organizationId:
                    artifact.ownerOrganizationId,
                  artifactId:
                    artifact.artifactId,
                  fieldKey:
                    'ReviewerGuidance',
                  canCollaborate:
                    false,
                  canAnchor:
                    false,
                }}
                value={
                  props.detail
                    .richText
                    ?.reviewerGuidance ??
                  null
                }
                emptyText="No reviewer guidance has been provided."
              />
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
                description="Recent immutable Artifact activity from the canonical governance audit stream."
              />

              <ArtifactRecentActivityPreview
                activity={
                  props.detail
                    .recentActivity ??
                  []
                }
                assessmentUses={
                  assessmentUses
                }
              />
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
