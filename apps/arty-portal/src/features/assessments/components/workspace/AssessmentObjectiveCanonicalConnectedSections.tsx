import type {
  AssessmentConfigurationResource,
} from '../../../../services/api/assessmentConfiguration'
import {
  Alert,
  Box,
  Button,
  Chip,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import type {
  AssessmentObjectiveArtifactProjection,
  AssessmentObjectiveConnectedCapabilities,
  AssessmentObjectiveConnectedSection,
  AssessmentObjectiveDiscussion,
  AssessmentObjectiveDocumentProjection,
  AssessmentObjectiveFindingProjection,
  AssessmentObjectivePoamProjection,
  AssessmentObjectiveTaskProjection,
} from '../../../../services/api/assessmentObjectiveConnected'

function formatDateTime(
  value:
    string | null,
) {
  if (!value) {
    return '—'
  }

  const date =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return value
  }

  return date.toLocaleString()
}

function formatVersion(
  value:
    number | null,
) {
  return value ===
    null
    ? '—'
    : `v${value}`
}

function EmptyState({
  children,
}: {
  children: string
}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          3,
      }}
    >
      <Typography
        variant="body2"
        color="text.secondary"
      >
        {children}
      </Typography>
    </Paper>
  )
}

function SurfaceHeader({
  title,
  description,
  count,
  children,
}: {
  title: string
  description: string
  count?: number
  children?: React.ReactNode
}) {
  return (
    <Stack
      direction={{
        xs:
          'column',
        md:
          'row',
      }}
      spacing={1.5}
      sx={{
        justifyContent:
          'space-between',
        alignItems: {
          md:
            'center',
        },
      }}
    >
      <Box>
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems:
              'center',
            flexWrap:
              'wrap',
          }}
        >
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                750,
            }}
          >
            {title}
          </Typography>

          {typeof count ===
            'number' && (
            <Chip
              size="small"
              variant="outlined"
              label={count}
            />
          )}
        </Stack>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              0.4,
            maxWidth:
              860,
          }}
        >
          {description}
        </Typography>
      </Box>

      {children && (
        <Stack
          direction="row"
          spacing={1}
          sx={{
            flexWrap:
              'wrap',
            gap:
              0.75,
          }}
        >
          {children}
        </Stack>
      )}
    </Stack>
  )
}

function Metric({
  label,
  value,
}: {
  label: string
  value:
    string | number | null
}) {
  return (
    <Box>
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          fontWeight:
            700,
        }}
      >
        {label}
      </Typography>

      <Typography
        variant="body2"
        sx={{
          mt:
            0.25,
          fontWeight:
            600,
          overflowWrap:
            'anywhere',
        }}
      >
        {value ??
          '—'}
      </Typography>
    </Box>
  )
}

function MetadataGrid({
  children,
}: {
  children: React.ReactNode
}) {
  return (
    <Box
      sx={{
        display:
          'grid',
        gridTemplateColumns: {
          xs:
            '1fr',
          sm:
            'repeat(2, minmax(0, 1fr))',
          xl:
            'repeat(4, minmax(0, 1fr))',
        },
        gap:
          1.5,
      }}
    >
      {children}
    </Box>
  )
}

export function ObjectiveArtifactsSection({
  section,
  onOpen,
  onOpenRecord,
}: {
  section:
    AssessmentObjectiveConnectedSection<
      AssessmentObjectiveArtifactProjection
    >
  onOpen:
    () => void
  onOpenRecord:
    (
      artifactId:
        string | null,
    ) => void}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p: {
          xs:
            2,
          md:
            2.5,
        },
      }}
    >
      <Stack
        spacing={2}
      >
        <SurfaceHeader
          title="Artifacts"
          description="Canonical Assessment Artifacts associated with this Objective."
          count={
            section.canView
              ? section.items.length
              : undefined
          }
        >
          {section.canView && (
            <Button
              variant="outlined"
              onClick={
                onOpen
              }
            >
              Open Assessment Artifacts
            </Button>
          )}
        </SurfaceHeader>

        {!section.canView ? (
          <Alert
            severity="info"
          >
            Artifact access is not available in the current security context.
          </Alert>
        ) : section.items.length ===
          0 ? (
          <EmptyState>
            No Artifacts are associated with this Objective.
          </EmptyState>
        ) : (
          <Stack
            spacing={1.25}
          >
            {section.items.map(
              item => (
                <Paper
                  key={
                    item.relationshipId
                  }
                  variant="outlined"
                  sx={{
                    p:
                      1.75,
                  }}
                >
                  <Stack
                    spacing={1.5}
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
                        justifyContent:
                          'space-between',
                        alignItems: {
                          sm:
                            'flex-start',
                        },
                      }}
                    >
                      <Box>
                        <Typography
                          variant="subtitle2"
                          sx={{
                            fontWeight:
                              800,
                          }}
                        >
                          {item.name}
                        </Typography>

                        <Stack
                          direction="row"
                          spacing={0.75}
                          sx={{
                            mt:
                              0.75,
                            flexWrap:
                              'wrap',
                            gap:
                              0.5,
                          }}
                        >
                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              item.artifactType
                            }
                          />

                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              item.status
                            }
                          />

                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              item.isCollected
                                ? 'Collected'
                                : 'Not Collected'
                            }
                          />
                        </Stack>
                      </Box>

                      <Button
                        size="small"
                        onClick={() =>
                          onOpenRecord(
                            item.artifactId,
                          )
                        }
                      >
                        Open in Artifacts
                      </Button>
                    </Stack>

                    <MetadataGrid>
                      <Metric
                        label="Version"
                        value={
                          formatVersion(
                            item.versionNumber,
                          )
                        }
                      />

                      <Metric
                        label="Source"
                        value={
                          item.source ??
                          item.referenceMode
                        }
                      />

                      <Metric
                        label="Created By"
                        value={
                          item.createdBy
                        }
                      />

                      <Metric
                        label="Collection Date"
                        value={
                          formatDateTime(
                            item.collectionDateUtc,
                          )
                        }
                      />

                      <Metric
                        label="Last Updated"
                        value={
                          formatDateTime(
                            item.updatedAtUtc,
                          )
                        }
                      />

                      <Metric
                        label="Objective Relationship"
                        value={
                          item.relationshipType
                        }
                      />

                      <Metric
                        label="Reference Mode"
                        value={
                          item.referenceMode
                        }
                      />
                    </MetadataGrid>
                  </Stack>
                </Paper>
              ),
            )}
          </Stack>
        )}
      </Stack>
    </Paper>
  )
}

export function ObjectiveDocumentationSection({
  section,
  onOpen,
  onOpenRecord,
}: {
  section:
    AssessmentObjectiveConnectedSection<
      AssessmentObjectiveDocumentProjection
    >
  onOpen:
    () => void
  onOpenRecord:
    (
      managedDocumentId:
        string,
    ) => void}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p: {
          xs:
            2,
          md:
            2.5,
        },
      }}
    >
      <Stack
        spacing={2}
      >
        <SurfaceHeader
          title="Documentation"
          description="Canonical governed Documents mapped to this Objective. No Objective-local Document copy is created."
          count={
            section.canView
              ? section.items.length
              : undefined
          }
        >
          {section.canView && (
            <Button
              variant="outlined"
              onClick={
                onOpen
              }
            >
              Open Documents
            </Button>
          )}
        </SurfaceHeader>

        {!section.canView ? (
          <Alert
            severity="info"
          >
            Document access is not available in the current security context.
          </Alert>
        ) : section.items.length ===
          0 ? (
          <EmptyState>
            No Documentation is associated with this Objective.
          </EmptyState>
        ) : (
          <Stack
            spacing={1.25}
          >
            {section.items.map(
              item => (
                <Paper
                  key={
                    item.mappingId
                  }
                  variant="outlined"
                  sx={{
                    p:
                      1.75,
                  }}
                >
                  <Stack
                    spacing={1.5}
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
                        justifyContent:
                          'space-between',
                      }}
                    >
                      <Box>
                        <Typography
                          variant="subtitle2"
                          sx={{
                            fontWeight:
                              800,
                          }}
                        >
                          {item.title}
                        </Typography>

                        <Stack
                          direction="row"
                          spacing={0.75}
                          sx={{
                            mt:
                              0.75,
                            flexWrap:
                              'wrap',
                            gap:
                              0.5,
                          }}
                        >
                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              item.documentType
                            }
                          />

                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              item.workflowState
                            }
                          />
                        </Stack>
                      </Box>

                      <Button
                        size="small"
                        onClick={() =>
                          onOpenRecord(
                            item.managedDocumentId,
                          )
                        }
                      >
                        Open Document
                      </Button>
                    </Stack>

                    <MetadataGrid>
                      <Metric
                        label="Version"
                        value={
                          formatVersion(
                            item.versionNumber,
                          )
                        }
                      />

                      <Metric
                        label="Owner Organization"
                        value={
                          item.ownerOrganizationId
                        }
                      />

                      <Metric
                        label="Relationship"
                        value={
                          item.relationshipType
                        }
                      />

                      <Metric
                        label="Framework / Requirement"
                        value={
                          item.targetStableKey
                        }
                      />

                      <Metric
                        label="Section"
                        value={
                          item.sectionAnchor
                        }
                      />

                      <Metric
                        label="Pages"
                        value={
                          item.pageStart ===
                            null
                            ? '—'
                            : item.pageEnd ===
                                null
                              ? `${item.pageStart}`
                              : `${item.pageStart}-${item.pageEnd}`
                        }
                      />

                      <Metric
                        label="Binding"
                        value={
                          item.bindingMode
                        }
                      />

                      <Metric
                        label="Last Updated"
                        value={
                          formatDateTime(
                            item.updatedAtUtc,
                          )
                        }
                      />
                    </MetadataGrid>
                  </Stack>
                </Paper>
              ),
            )}
          </Stack>
        )}
      </Stack>
    </Paper>
  )
}

export function ObjectiveDiscussionSection({
  discussion,
}: {
  discussion:
    AssessmentObjectiveDiscussion | null
}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p: {
          xs:
            2,
          md:
            2.5,
        },
      }}
    >
      <Stack
        spacing={2}
      >
        <SurfaceHeader
          title="Discussion"
          description="Read-only framework source content bound to the Assessment."
        />

        <Paper
          variant="outlined"
          sx={{
            p:
              2,
          }}
        >
          <Typography
            variant="subtitle2"
            sx={{
              fontWeight:
                750,
            }}
          >
            Discussion
          </Typography>

          {discussion
            ?.discussion ? (
            <Typography
              variant="body2"
              sx={{
                mt:
                  0.75,
                whiteSpace:
                  'pre-wrap',
                lineHeight:
                  1.7,
              }}
            >
              {discussion.discussion}
            </Typography>
          ) : (
            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  0.75,
              }}
            >
              {discussion
                ?.discussionEmptyState ??
                discussion
                  ?.emptyState ??
                'No Discussion is provided for this Objective.'}
            </Typography>
          )}
        </Paper>

        <Paper
          variant="outlined"
          sx={{
            p:
              2,
          }}
        >
          <Typography
            variant="subtitle2"
            sx={{
              fontWeight:
                750,
            }}
          >
            Further Discussion
          </Typography>

          {discussion
            ?.furtherDiscussion ? (
            <Typography
              variant="body2"
              sx={{
                mt:
                  0.75,
                whiteSpace:
                  'pre-wrap',
                lineHeight:
                  1.7,
              }}
            >
              {discussion.furtherDiscussion}
            </Typography>
          ) : (
            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  0.75,
              }}
            >
              {discussion
                ?.furtherDiscussionEmptyState ??
                discussion
                  ?.emptyState ??
                'No Further Discussion is provided for this Objective.'}
            </Typography>
          )}
        </Paper>
      </Stack>
    </Paper>
  )
}

export function ObjectiveFindingsPoamSection({
  findings,
  poam,
  capabilities,
  hasPoamPlans,
  onCreateFinding,
  onCreatePoam,
  onOpen,
  onOpenRecord,
}: {
  findings:
    AssessmentObjectiveConnectedSection<
      AssessmentObjectiveFindingProjection
    >
  poam:
    AssessmentObjectivePoamProjection[]
  capabilities:
    AssessmentObjectiveConnectedCapabilities
  hasPoamPlans: boolean
  onCreateFinding:
    () => void
  onCreatePoam:
    () => void
  onOpen:
    () => void
  onOpenRecord:
    (
      findingId:
        string | null,
    ) => void}) {
  const count =
    (
      findings.canView
        ? findings.items.length
        : 0
    ) +
    (
      capabilities.canViewPoam
        ? poam.length
        : 0
    )

  return (
    <Stack
      spacing={2}
    >
      <Paper
        variant="outlined"
        sx={{
          p: {
            xs:
              2,
            md:
              2.5,
          },
        }}
      >
        <SurfaceHeader
          title="Findings / POA&M"
          description="Canonical Findings and remediation records linked to this Objective."
          count={count}
        >
          {capabilities
            .canCreateFinding && (
            <Button
              variant="contained"
              onClick={
                onCreateFinding
              }
            >
              + Create Finding
            </Button>
          )}

          {capabilities
            .canCreatePoam && (
            <Button
              variant="outlined"
              disabled={
                !hasPoamPlans
              }
              onClick={
                onCreatePoam
              }
            >
              + Create POA&M
            </Button>
          )}

          <Button
            variant="text"
            onClick={
              onOpen
            }
          >
            Open in Findings / POA&M
          </Button>
        </SurfaceHeader>

        {capabilities
          .canCreatePoam &&
          !hasPoamPlans && (
            <Alert
              severity="info"
              sx={{
                mt:
                  2,
              }}
            >
              Create a canonical Assessment POA&M plan before adding an Objective POA&M item.
            </Alert>
          )}
      </Paper>

      <Paper
        variant="outlined"
        sx={{
          p: {
            xs:
              2,
            md:
              2.5,
          },
        }}
      >
        <Stack
          spacing={1.5}
        >
          <Typography
            variant="subtitle1"
            sx={{
              fontWeight:
                750,
            }}
          >
            Findings
          </Typography>

          {!findings.canView ? (
            <Alert
              severity="info"
            >
              Finding access is not available in the current security context.
            </Alert>
          ) : findings.items.length ===
            0 ? (
            <EmptyState>
              No Findings are linked to this Objective.
            </EmptyState>
          ) : (
            findings.items.map(
              item => (
                <Paper
                  key={
                    item.findingId
                  }
                  variant="outlined"
                  sx={{
                    p:
                      1.75,
                  }}
                >
                  <Stack
                    spacing={1.25}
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
                        justifyContent:
                          'space-between',
                      }}
                    >
                      <Box>
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          {item.referenceCode}
                        </Typography>

                        <Typography
                          variant="subtitle2"
                          sx={{
                            fontWeight:
                              800,
                          }}
                        >
                          {item.title}
                        </Typography>
                      </Box>

                      <Button
                        size="small"
                        onClick={() =>
                          onOpenRecord(
                            item.findingId,
                          )
                        }
                      >
                        Open in Findings / POA&M
                      </Button>
                    </Stack>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      {item.statement}
                    </Typography>

                    <MetadataGrid>
                      <Metric
                        label="Type"
                        value={
                          item.findingTypeKey
                        }
                      />

                      <Metric
                        label="Severity"
                        value={
                          item.severityKey
                        }
                      />

                      <Metric
                        label="Status"
                        value={
                          item.lifecycleState
                        }
                      />

                      <Metric
                        label="Last Updated"
                        value={
                          formatDateTime(
                            item.updatedAtUtc ??
                            item.createdAtUtc,
                          )
                        }
                      />

                      <Metric
                        label="Resolved"
                        value={
                          formatDateTime(
                            item.resolvedAtUtc,
                          )
                        }
                      />

                      <Metric
                        label="Closed"
                        value={
                          formatDateTime(
                            item.closedAtUtc,
                          )
                        }
                      />
                    </MetadataGrid>
                  </Stack>
                </Paper>
              ),
            )
          )}
        </Stack>
      </Paper>

      {capabilities.canViewPoam && (
        <Paper
          variant="outlined"
          sx={{
            p: {
              xs:
                2,
              md:
                2.5,
            },
          }}
        >
          <Stack
            spacing={1.5}
          >
            <Typography
              variant="subtitle1"
              sx={{
                fontWeight:
                  750,
              }}
            >
              POA&M
            </Typography>

            {poam.length ===
              0 ? (
              <EmptyState>
                No POA&M items are linked to this Objective.
              </EmptyState>
            ) : (
              poam.map(
                item => (
                  <Paper
                    key={
                      item.itemId
                    }
                    variant="outlined"
                    sx={{
                      p:
                        1.75,
                    }}
                  >
                    <Stack
                      spacing={1.25}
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
                          justifyContent:
                            'space-between',
                        }}
                      >
                        <Box>
                          <Typography
                            variant="caption"
                            color="text.secondary"
                          >
                            {item.planKey}
                          </Typography>

                          <Typography
                            variant="subtitle2"
                            sx={{
                              fontWeight:
                                800,
                            }}
                          >
                            {item.title}
                          </Typography>
                        </Box>

                        <Button
                          size="small"
                          onClick={() =>
                            onOpenRecord(
                              item.findingId,
                            )
                          }
                        >
                          Open in Findings / POA&M
                        </Button>
                      </Stack>

                      <Typography
                        variant="body2"
                        color="text.secondary"
                      >
                        {item.remediationPlan}
                      </Typography>

                      <MetadataGrid>
                        <Metric
                          label="Status"
                          value={
                            item.status
                          }
                        />

                        <Metric
                          label="Eligibility"
                          value={
                            item.eligibilityState
                          }
                        />

                        <Metric
                          label="Responsible User"
                          value={
                            item.responsibleUserId
                          }
                        />

                        <Metric
                          label="Responsible Party"
                          value={
                            item.responsibleParty
                          }
                        />

                        <Metric
                          label="Due"
                          value={
                            formatDateTime(
                              item.targetCompletionDateUtc,
                            )
                          }
                        />

                        <Metric
                          label="Completed"
                          value={
                            formatDateTime(
                              item.actualCompletionDateUtc,
                            )
                          }
                        />

                        <Metric
                          label="Last Updated"
                          value={
                            formatDateTime(
                              item.updatedAtUtc,
                            )
                          }
                        />
                      </MetadataGrid>
                    </Stack>
                  </Paper>
                ),
              )
            )}
          </Stack>
        </Paper>
      )}
    </Stack>
  )
}

function resolveTaskResource(
  item:
    AssessmentObjectiveTaskProjection,
  resources:
    AssessmentConfigurationResource[],
) {
  if (
    !item.ownerUserId ||
    !item.ownerResourceRoleDefinitionId
  ) {
    return null
  }

  return (
    resources.find(
      resource =>
        resource.userId ===
          item.ownerUserId &&
        resource.resourceRoleDefinitionId ===
          item.ownerResourceRoleDefinitionId,
    ) ??
    null
  )
}

function taskOwnerName(
  item:
    AssessmentObjectiveTaskProjection,
  resources:
    AssessmentConfigurationResource[],
) {
  const resource =
    resolveTaskResource(
      item,
      resources,
    )

  if (resource) {
    return resource.displayName
  }

  return item.ownerUserId
    ? 'Assigned resource'
    : 'Unassigned'
}

function taskOwnerRoleName(
  item:
    AssessmentObjectiveTaskProjection,
  resources:
    AssessmentConfigurationResource[],
) {
  const resource =
    resolveTaskResource(
      item,
      resources,
    )

  if (resource) {
    return resource.roleName
  }

  return item.ownerResourceRoleDefinitionId
    ? 'Assigned role'
    : 'Not assigned'
}

export function ObjectiveTasksSection({
  section,
  resources,
  capabilities,
  onCreateTask,
  onOpen,
}: {
  section:
    AssessmentObjectiveConnectedSection<
      AssessmentObjectiveTaskProjection
    >
  resources:
    AssessmentConfigurationResource[]
  capabilities:
    AssessmentObjectiveConnectedCapabilities
  onCreateTask:
    () => void
  onOpen:
    () => void
}) {
  return (
    <Paper
      variant="outlined"
      sx={{
        p: {
          xs:
            2,
          md:
            2.5,
        },
      }}
    >
      <Stack
        spacing={2}
      >
        <SurfaceHeader
          title="Tasks"
          description="Canonical Work Items linked to this Assessment Objective."
          count={
            section.canView
              ? section.items.length
              : undefined
          }
        >
          {capabilities
            .canCreateTask && (
            <Button
              variant="contained"
              onClick={
                onCreateTask
              }
            >
              + Create Task
            </Button>
          )}

          <Button
            variant="text"
            onClick={
              onOpen
            }
          >
            Open Tasks
          </Button>
        </SurfaceHeader>

        {!section.canView ? (
          <Alert
            severity="info"
          >
            Task access is not available in the current security context.
          </Alert>
        ) : section.items.length ===
          0 ? (
          <EmptyState>
            No Tasks are linked to this Objective.
          </EmptyState>
        ) : (
          <Stack
            spacing={1.25}
          >
            {section.items.map(
              item => (
                <Paper
                  key={
                    item.workItemId
                  }
                  variant="outlined"
                  sx={{
                    p:
                      1.75,
                  }}
                >
                  <Stack
                    spacing={1.25}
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
                        justifyContent:
                          'space-between',
                      }}
                    >
                      <Box>
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          {item.workItemKey}
                        </Typography>

                        <Typography
                          variant="subtitle2"
                          sx={{
                            fontWeight:
                              800,
                          }}
                        >
                          {item.title}
                        </Typography>
                      </Box>

                      <Button
                        size="small"
                        onClick={
                          onOpen
                        }
                      >
                        Open Task
                      </Button>
                    </Stack>

                    {item.description && (
                      <Typography
                        variant="body2"
                        color="text.secondary"
                      >
                        {item.description}
                      </Typography>
                    )}

                    <MetadataGrid>
                      <Metric
                        label="Status"
                        value={
                          item.status
                        }
                      />

                      <Metric
                        label="Priority"
                        value={
                          item.priority
                        }
                      />

                      <Metric
                        label="Owner"
                        value={
                          taskOwnerName(
                            item,
                            resources,
                          )
                        }
                      />

                      <Metric
                        label="Owner Role"
                        value={
                          taskOwnerRoleName(
                            item,
                            resources,
                          )
                        }
                      />

                      <Metric
                        label="Start"
                        value={
                          formatDateTime(
                            item.startAtUtc,
                          )
                        }
                      />

                      <Metric
                        label="Due"
                        value={
                          formatDateTime(
                            item.dueAtUtc,
                          )
                        }
                      />

                      <Metric
                        label="Completed"
                        value={
                          formatDateTime(
                            item.completedAtUtc,
                          )
                        }
                      />

                      <Metric
                        label="Last Updated"
                        value={
                          formatDateTime(
                            item.updatedAtUtc ??
                            item.createdAtUtc,
                          )
                        }
                      />
                    </MetadataGrid>
                  </Stack>
                </Paper>
              ),
            )}
          </Stack>
        )}
      </Stack>
    </Paper>
  )
}
