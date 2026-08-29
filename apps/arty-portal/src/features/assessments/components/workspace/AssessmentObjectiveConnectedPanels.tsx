import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from '@mui/material'

import {
  isAxiosError,
} from 'axios'

import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import type {
  AssessmentObjectiveConnectedCapabilities,
  AssessmentObjectiveConnectedWorkspace,
  AssessmentObjectiveDiscussion,
  AssessmentObjectivePoamPlanOption,
  AssessmentObjectivePoamProjection,
  AssessmentObjectiveAggregateHistoryItem,
  CreateAssessmentObjectiveTaskRequest,
} from '../../../../services/api/assessmentObjectiveConnected'

import {
  createAssessmentObjectiveFinding,
  createAssessmentObjectivePoamItem,
  createAssessmentObjectiveTask,
  getAssessmentObjectiveAggregateHistory,
  getAssessmentObjectiveConnectedCapabilities,
  getAssessmentObjectiveConnectedWorkspace,
  getAssessmentObjectiveDiscussion,
  getAssessmentObjectivePoam,
  getAssessmentObjectivePoamPlanOptions,
} from '../../../../services/api/assessmentObjectiveConnected'

import type {
  AssessmentObjectiveWorkspaceTab,
} from '../../requirements/models/assessmentObjectiveWorkspaceModel'

export type AssessmentObjectiveConnectedDisplayCounts = {
  artifactCount: number
  documentCount: number
  findingCount: number
  poamCount: number
  taskCount: number
}

type Props = {
  organizationId: string
  assessmentId: string
  assessmentNodeId: string
  activeTab:
    AssessmentObjectiveWorkspaceTab
  onCountsChange: (
    counts:
      AssessmentObjectiveConnectedDisplayCounts,
  ) => void
  onOpenSection: (
    section:
      | 'evidence'
      | 'documents'
      | 'findings'
      | 'tasks',
  ) => void
}

const connectedTabs =
  new Set<
    AssessmentObjectiveWorkspaceTab
  >([
    'artifacts',
    'documentation',
    'discussion',
    'findings',
    'tasks',
    'history',
  ])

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

function apiError(
  error: unknown,
  fallback: string,
) {
  if (
    isAxiosError(
      error,
    )
  ) {
    const data =
      error.response
        ?.data

    if (
      data &&
      typeof data ===
        'object'
    ) {
      if (
        'detail' in data &&
        typeof data.detail ===
          'string' &&
        data.detail.trim()
      ) {
        return data.detail
      }

      if (
        'error' in data &&
        typeof data.error ===
          'string' &&
        data.error.trim()
      ) {
        return data.error
      }
    }
  }

  if (
    error instanceof
      Error &&
    error.message
  ) {
    return error.message
  }

  return fallback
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

function SectionHeader({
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
              820,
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

export default function AssessmentObjectiveConnectedPanels({
  organizationId,
  assessmentId,
  assessmentNodeId,
  activeTab,
  onCountsChange,
  onOpenSection,
}: Props) {
  const [
    connected,
    setConnected,
  ] =
    useState<
      AssessmentObjectiveConnectedWorkspace | null
    >(
      null,
    )

  const [
    capabilities,
    setCapabilities,
  ] =
    useState<
      AssessmentObjectiveConnectedCapabilities | null
    >(
      null,
    )

  const [
    discussion,
    setDiscussion,
  ] =
    useState<
      AssessmentObjectiveDiscussion | null
    >(
      null,
    )

  const [
    poamPlans,
    setPoamPlans,
  ] =
    useState<
      AssessmentObjectivePoamPlanOption[]
    >(
      [],
    )

  const [
    poam,
    setPoam,
  ] =
    useState<
      AssessmentObjectivePoamProjection[]
    >(
      [],
    )

  const [
    history,
    setHistory,
  ] =
    useState<
      AssessmentObjectiveAggregateHistoryItem[]
    >(
      [],
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      true,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    findingOpen,
    setFindingOpen,
  ] =
    useState(
      false,
    )

  const [
    findingTitle,
    setFindingTitle,
  ] =
    useState(
      '',
    )

  const [
    findingStatement,
    setFindingStatement,
  ] =
    useState(
      '',
    )

  const [
    findingImpact,
    setFindingImpact,
  ] =
    useState(
      '',
    )

  const [
    findingRecommendation,
    setFindingRecommendation,
  ] =
    useState(
      '',
    )

  const [
    findingSubmitting,
    setFindingSubmitting,
  ] =
    useState(
      false,
    )

  const [
    findingError,
    setFindingError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    poamOpen,
    setPoamOpen,
  ] =
    useState(
      false,
    )

  const [
    selectedPlanId,
    setSelectedPlanId,
  ] =
    useState(
      '',
    )

  const [
    selectedFindingId,
    setSelectedFindingId,
  ] =
    useState(
      '',
    )

  const [
    poamTitle,
    setPoamTitle,
  ] =
    useState(
      '',
    )

  const [
    deficiency,
    setDeficiency,
  ] =
    useState(
      '',
    )

  const [
    remediationPlan,
    setRemediationPlan,
  ] =
    useState(
      '',
    )

  const [
    poamDueAt,
    setPoamDueAt,
  ] =
    useState(
      '',
    )

  const [
    poamSubmitting,
    setPoamSubmitting,
  ] =
    useState(
      false,
    )

  const [
    poamError,
    setPoamError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    taskOpen,
    setTaskOpen,
  ] =
    useState(
      false,
    )

  const [
    taskTitle,
    setTaskTitle,
  ] =
    useState(
      '',
    )

  const [
    taskDescription,
    setTaskDescription,
  ] =
    useState(
      '',
    )

  const [
    taskPriority,
    setTaskPriority,
  ] =
    useState<
      CreateAssessmentObjectiveTaskRequest[
        'priority'
      ]
    >(
      'Normal',
    )

  const [
    taskDueAt,
    setTaskDueAt,
  ] =
    useState(
      '',
    )

  const [
    taskSubmitting,
    setTaskSubmitting,
  ] =
    useState(
      false,
    )

  const [
    taskError,
    setTaskError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const load =
    useCallback(
      async () => {
        setLoading(
          true,
        )

        setError(
          null,
        )

        try {
          const [
            nextConnected,
            nextCapabilities,
            nextDiscussion,
          ] =
            await Promise.all([
              getAssessmentObjectiveConnectedWorkspace(
                organizationId,
                assessmentId,
                assessmentNodeId,
              ),
              getAssessmentObjectiveConnectedCapabilities(
                organizationId,
                assessmentId,
                assessmentNodeId,
              ),
              getAssessmentObjectiveDiscussion(
                organizationId,
                assessmentId,
                assessmentNodeId,
              ),
            ])

          setConnected(
            nextConnected,
          )

          setCapabilities(
            nextCapabilities,
          )

          setDiscussion(
            nextDiscussion,
          )

          let nextPoamPlans:
            AssessmentObjectivePoamPlanOption[] =
              []

          let nextPoam:
            AssessmentObjectivePoamProjection[] =
              []

          if (
            nextCapabilities
              .canViewPoam
          ) {
            [
              nextPoamPlans,
              nextPoam,
            ] =
              await Promise.all([
                getAssessmentObjectivePoamPlanOptions(
                  organizationId,
                  assessmentId,
                  assessmentNodeId,
                ),
                getAssessmentObjectivePoam(
                  organizationId,
                  assessmentId,
                  assessmentNodeId,
                ),
              ])
          }

          setPoamPlans(
            nextPoamPlans,
          )

          setPoam(
            nextPoam,
          )

          setSelectedPlanId(
            current =>
              current &&
              nextPoamPlans.some(
                plan =>
                  plan.planId ===
                  current,
              )
                ? current
                : nextPoamPlans[0]
                    ?.planId ??
                  '',
          )

          let nextHistory:
            AssessmentObjectiveAggregateHistoryItem[] =
              []

          if (
            nextCapabilities
              .canViewHistory
          ) {
            nextHistory =
              await getAssessmentObjectiveAggregateHistory(
                organizationId,
                assessmentId,
                assessmentNodeId,
              )
          }

          setHistory(
            nextHistory,
          )

          onCountsChange({
            artifactCount:
              nextConnected
                .artifacts
                .canView
                ? nextConnected
                    .counts
                    .artifactCount
                : 0,

            documentCount:
              nextConnected
                .documentation
                .canView
                ? nextConnected
                    .counts
                    .documentCount
                : 0,

            findingCount:
              nextConnected
                .findings
                .canView
                ? nextConnected
                    .counts
                    .findingCount
                : 0,

            poamCount:
              nextCapabilities
                .canViewPoam
                ? nextPoam.length
                : 0,

            taskCount:
              nextConnected
                .tasks
                .canView
                ? nextConnected
                    .counts
                    .taskCount
                : 0,
          })
        } catch (
          caught
        ) {
          setError(
            apiError(
              caught,
              'Connected Objective data could not be loaded.',
            ),
          )
        } finally {
          setLoading(
            false,
          )
        }
      },
      [
        assessmentId,
        assessmentNodeId,
        onCountsChange,
        organizationId,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void load()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      load,
    ],
  )

  async function submitFinding() {
    if (
      !findingTitle.trim() ||
      !findingStatement.trim()
    ) {
      setFindingError(
        'Title and statement are required.',
      )

      return
    }

    setFindingSubmitting(
      true,
    )

    setFindingError(
      null,
    )

    try {
      await createAssessmentObjectiveFinding(
        organizationId,
        assessmentId,
        assessmentNodeId,
        {
          referenceCode:
            null,
          findingTypeKey:
            'Gap',
          title:
            findingTitle.trim(),
          statement:
            findingStatement.trim(),
          impact:
            findingImpact.trim() ||
            null,
          recommendation:
            findingRecommendation.trim() ||
            null,
          severityKey:
            null,
          sourceType:
            'Manual',
          sourceReference:
            null,
        },
      )

      setFindingOpen(
        false,
      )

      setFindingTitle(
        '',
      )

      setFindingStatement(
        '',
      )

      setFindingImpact(
        '',
      )

      setFindingRecommendation(
        '',
      )

      await load()
    } catch (
      caught
    ) {
      setFindingError(
        apiError(
          caught,
          'Finding could not be created.',
        ),
      )
    } finally {
      setFindingSubmitting(
        false,
      )
    }
  }

  async function submitPoam() {
    const selectedPlan =
      poamPlans.find(
        plan =>
          plan.planId ===
          selectedPlanId,
      )

    if (!selectedPlan) {
      setPoamError(
        'Select an available POA&M plan.',
      )

      return
    }

    if (
      !poamTitle.trim() ||
      !deficiency.trim() ||
      !remediationPlan.trim()
    ) {
      setPoamError(
        'Title, deficiency, and remediation plan are required.',
      )

      return
    }

    setPoamSubmitting(
      true,
    )

    setPoamError(
      null,
    )

    try {
      await createAssessmentObjectivePoamItem(
        organizationId,
        assessmentId,
        assessmentNodeId,
        selectedPlan.planId,
        {
          expectedPlanConcurrencyToken:
            selectedPlan
              .concurrencyToken,
          findingId:
            selectedFindingId ||
            null,
          title:
            poamTitle.trim(),
          deficiency:
            deficiency.trim(),
          remediationPlan:
            remediationPlan.trim(),
          responsibleUserId:
            null,
          responsibleParty:
            null,
          targetCompletionDateUtc:
            poamDueAt
              ? new Date(
                  poamDueAt,
                ).toISOString()
              : null,
          sortOrder:
            0,
        },
      )

      setPoamOpen(
        false,
      )

      setPoamTitle(
        '',
      )

      setDeficiency(
        '',
      )

      setRemediationPlan(
        '',
      )

      setPoamDueAt(
        '',
      )

      setSelectedFindingId(
        '',
      )

      await load()
    } catch (
      caught
    ) {
      setPoamError(
        apiError(
          caught,
          'POA&M item could not be created.',
        ),
      )
    } finally {
      setPoamSubmitting(
        false,
      )
    }
  }

  async function submitTask() {
    if (!taskTitle.trim()) {
      setTaskError(
        'Task title is required.',
      )

      return
    }

    setTaskSubmitting(
      true,
    )

    setTaskError(
      null,
    )

    try {
      await createAssessmentObjectiveTask(
        organizationId,
        assessmentId,
        assessmentNodeId,
        {
          workItemKey:
            null,
          title:
            taskTitle.trim(),
          description:
            taskDescription.trim() ||
            null,
          priority:
            taskPriority,
          ownerUserId:
            null,
          ownerResourceRoleDefinitionId:
            null,
          startAtUtc:
            null,
          dueAtUtc:
            taskDueAt
              ? new Date(
                  taskDueAt,
                ).toISOString()
              : null,
        },
      )

      setTaskOpen(
        false,
      )

      setTaskTitle(
        '',
      )

      setTaskDescription(
        '',
      )

      setTaskPriority(
        'Normal',
      )

      setTaskDueAt(
        '',
      )

      await load()
    } catch (
      caught
    ) {
      setTaskError(
        apiError(
          caught,
          'Task could not be created.',
        ),
      )
    } finally {
      setTaskSubmitting(
        false,
      )
    }
  }

  if (
    !connectedTabs.has(
      activeTab,
    )
  ) {
    return null
  }

  if (
    loading &&
    !connected
  ) {
    return (
      <Box
        sx={{
          display:
            'flex',
          justifyContent:
            'center',
          py:
            5,
        }}
      >
        <CircularProgress
          size={30}
        />
      </Box>
    )
  }

  if (
    error &&
    !connected
  ) {
    return (
      <Alert
        severity="error"
        action={
          <Button
            color="inherit"
            onClick={() =>
              void load()
            }
          >
            Retry
          </Button>
        }
      >
        {error}
      </Alert>
    )
  }

  if (
    !connected ||
    !capabilities
  ) {
    return null
  }

  return (
    <>
      {error && (
        <Alert
          severity="warning"
        >
          {error}
        </Alert>
      )}

      {activeTab ===
        'artifacts' && (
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
            <SectionHeader
              title="Artifacts"
              description="Canonical Assessment Artifacts associated with this Objective."
              count={
                connected
                  .artifacts
                  .canView
                  ? connected
                      .artifacts
                      .items
                      .length
                  : undefined
              }
            >
              {capabilities
                .canViewArtifacts && (
                <Button
                  variant="outlined"
                  onClick={() =>
                    onOpenSection(
                      'evidence',
                    )
                  }
                >
                  Open Assessment Artifacts
                </Button>
              )}
            </SectionHeader>

            {!connected
              .artifacts
              .canView ? (
              <Alert
                severity="info"
              >
                Artifact access is not available in the current security context.
              </Alert>
            ) : connected
                .artifacts
                .items
                .length ===
              0 ? (
              <EmptyState>
                No Artifacts are associated with this Objective.
              </EmptyState>
            ) : (
              <TableContainer>
                <Table
                  size="small"
                >
                  <TableHead>
                    <TableRow>
                      <TableCell>
                        Artifact
                      </TableCell>

                      <TableCell>
                        Type
                      </TableCell>

                      <TableCell>
                        Relationship
                      </TableCell>

                      <TableCell>
                        Reference
                      </TableCell>

                      <TableCell>
                        Collection
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {connected
                      .artifacts
                      .items
                      .map(
                        item => (
                          <TableRow
                            key={
                              item.relationshipId
                            }
                            hover
                          >
                            <TableCell>
                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                {item.name}
                              </Typography>
                            </TableCell>

                            <TableCell>
                              {item.artifactType}
                            </TableCell>

                            <TableCell>
                              {item.relationshipType}
                            </TableCell>

                            <TableCell>
                              {item.referenceMode}
                            </TableCell>

                            <TableCell>
                              <Chip
                                size="small"
                                variant="outlined"
                                label={
                                  item.isCollected
                                    ? 'Collected'
                                    : 'Not Collected'
                                }
                              />
                            </TableCell>
                          </TableRow>
                        ),
                      )}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </Stack>
        </Paper>
      )}

      {activeTab ===
        'documentation' && (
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
            <SectionHeader
              title="Documentation"
              description="Canonical governed Documents mapped to this Objective. No Objective-local Document copy is created."
              count={
                connected
                  .documentation
                  .canView
                  ? connected
                      .documentation
                      .items
                      .length
                  : undefined
              }
            >
              {capabilities
                .canViewDocumentation && (
                <Button
                  variant="outlined"
                  onClick={() =>
                    onOpenSection(
                      'documents',
                    )
                  }
                >
                  Open Assessment Documents
                </Button>
              )}
            </SectionHeader>

            {!connected
              .documentation
              .canView ? (
              <Alert
                severity="info"
              >
                Document access is not available in the current security context.
              </Alert>
            ) : connected
                .documentation
                .items
                .length ===
              0 ? (
              <EmptyState>
                No Documentation is associated with this Objective.
              </EmptyState>
            ) : (
              <TableContainer>
                <Table
                  size="small"
                >
                  <TableHead>
                    <TableRow>
                      <TableCell>
                        Document
                      </TableCell>

                      <TableCell>
                        State
                      </TableCell>

                      <TableCell>
                        Relationship
                      </TableCell>

                      <TableCell>
                        Page
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {connected
                      .documentation
                      .items
                      .map(
                        item => (
                          <TableRow
                            key={
                              item.mappingId
                            }
                            hover
                          >
                            <TableCell>
                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                {item.title}
                              </Typography>
                            </TableCell>

                            <TableCell>
                              <Chip
                                size="small"
                                variant="outlined"
                                label={
                                  item.workflowState
                                }
                              />
                            </TableCell>

                            <TableCell>
                              {item.relationshipType}
                            </TableCell>

                            <TableCell>
                              {item.pageStart ??
                                '—'}
                            </TableCell>
                          </TableRow>
                        ),
                      )}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </Stack>
        </Paper>
      )}

      {activeTab ===
        'discussion' && (
        <Paper
          variant="outlined"
          sx={{
            p: {
              xs:
                2,
              md:
                3,
            },
          }}
        >
          <Stack
            spacing={2}
          >
            <SectionHeader
              title="Discussion"
              description="Authoritative framework Discussion and Further Discussion source material."
            />

            {!discussion ||
            !discussion
              .sourceAvailable ? (
              <EmptyState>
                {discussion
                  ?.emptyState ??
                  'No Further Discussion is provided for this Objective.'}
              </EmptyState>
            ) : (
              <>
                {discussion
                  .discussion && (
                  <Box>
                    <Typography
                      variant="subtitle2"
                      sx={{
                        fontWeight:
                          750,
                      }}
                    >
                      Discussion
                    </Typography>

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
                  </Box>
                )}

                {discussion
                  .furtherDiscussion && (
                  <Box>
                    <Typography
                      variant="subtitle2"
                      sx={{
                        fontWeight:
                          750,
                      }}
                    >
                      Further Discussion
                    </Typography>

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
                  </Box>
                )}
              </>
            )}
          </Stack>
        </Paper>
      )}

      {activeTab ===
        'findings' && (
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
            <Stack
              spacing={2}
            >
              <SectionHeader
                title="Findings / POA&M"
                description="Canonical Findings and remediation records linked to this Objective."
                count={
                  (
                    connected
                      .findings
                      .canView
                      ? connected
                          .findings
                          .items
                          .length
                      : 0
                  ) +
                  (
                    capabilities
                      .canViewPoam
                      ? poam.length
                      : 0
                  )
                }
              >
                {capabilities
                  .canCreateFinding && (
                  <Button
                    variant="contained"
                    onClick={() =>
                      setFindingOpen(
                        true,
                      )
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
                      poamPlans.length ===
                      0
                    }
                    onClick={() =>
                      setPoamOpen(
                        true,
                      )
                    }
                  >
                    + Create POA&M
                  </Button>
                )}

                <Button
                  variant="text"
                  onClick={() =>
                    onOpenSection(
                      'findings',
                    )
                  }
                >
                  Open Workspace
                </Button>
              </SectionHeader>

              {capabilities
                .canCreatePoam &&
                poamPlans.length ===
                  0 && (
                  <Alert
                    severity="info"
                  >
                    Create a canonical Assessment POA&M plan before adding an Objective POA&M item.
                  </Alert>
                )}
            </Stack>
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

              {!connected
                .findings
                .canView ? (
                <Alert
                  severity="info"
                >
                  Finding access is not available in the current security context.
                </Alert>
              ) : connected
                  .findings
                  .items
                  .length ===
                0 ? (
                <EmptyState>
                  No Findings are linked to this Objective.
                </EmptyState>
              ) : (
                <TableContainer>
                  <Table
                    size="small"
                  >
                    <TableHead>
                      <TableRow>
                        <TableCell>
                          Reference
                        </TableCell>

                        <TableCell>
                          Title
                        </TableCell>

                        <TableCell>
                          Type
                        </TableCell>

                        <TableCell>
                          Severity
                        </TableCell>

                        <TableCell>
                          State
                        </TableCell>
                      </TableRow>
                    </TableHead>

                    <TableBody>
                      {connected
                        .findings
                        .items
                        .map(
                          item => (
                            <TableRow
                              key={
                                item.findingId
                              }
                              hover
                            >
                              <TableCell>
                                {item.referenceCode}
                              </TableCell>

                              <TableCell>
                                <Typography
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      700,
                                  }}
                                >
                                  {item.title}
                                </Typography>
                              </TableCell>

                              <TableCell>
                                {item.findingTypeKey}
                              </TableCell>

                              <TableCell>
                                {item.severityKey ??
                                  '—'}
                              </TableCell>

                              <TableCell>
                                <Chip
                                  size="small"
                                  variant="outlined"
                                  label={
                                    item.lifecycleState
                                  }
                                />
                              </TableCell>
                            </TableRow>
                          ),
                        )}
                    </TableBody>
                  </Table>
                </TableContainer>
              )}
            </Stack>
          </Paper>

          {capabilities
            .canViewPoam && (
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
                  <TableContainer>
                    <Table
                      size="small"
                    >
                      <TableHead>
                        <TableRow>
                          <TableCell>
                            Plan
                          </TableCell>

                          <TableCell>
                            Item
                          </TableCell>

                          <TableCell>
                            Status
                          </TableCell>

                          <TableCell>
                            Eligibility
                          </TableCell>

                          <TableCell>
                            Target
                          </TableCell>
                        </TableRow>
                      </TableHead>

                      <TableBody>
                        {poam.map(
                          item => (
                            <TableRow
                              key={
                                item.itemId
                              }
                              hover
                            >
                              <TableCell>
                                {item.planKey}
                              </TableCell>

                              <TableCell>
                                <Typography
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      700,
                                  }}
                                >
                                  {item.title}
                                </Typography>
                              </TableCell>

                              <TableCell>
                                <Chip
                                  size="small"
                                  variant="outlined"
                                  label={
                                    item.status
                                  }
                                />
                              </TableCell>

                              <TableCell>
                                {item.eligibilityState}
                              </TableCell>

                              <TableCell>
                                {formatDateTime(
                                  item.targetCompletionDateUtc,
                                )}
                              </TableCell>
                            </TableRow>
                          ),
                        )}
                      </TableBody>
                    </Table>
                  </TableContainer>
                )}
              </Stack>
            </Paper>
          )}
        </Stack>
      )}

      {activeTab ===
        'tasks' && (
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
            <SectionHeader
              title="Tasks"
              description="Canonical Work Items linked to this Assessment Objective."
              count={
                connected
                  .tasks
                  .canView
                  ? connected
                      .tasks
                      .items
                      .length
                  : undefined
              }
            >
              {capabilities
                .canCreateTask && (
                <Button
                  variant="contained"
                  onClick={() =>
                    setTaskOpen(
                      true,
                    )
                  }
                >
                  + Create Task
                </Button>
              )}

              <Button
                variant="text"
                onClick={() =>
                  onOpenSection(
                    'tasks',
                  )
                }
              >
                Open Tasks
              </Button>
            </SectionHeader>

            {!connected
              .tasks
              .canView ? (
              <Alert
                severity="info"
              >
                Task access is not available in the current security context.
              </Alert>
            ) : connected
                .tasks
                .items
                .length ===
              0 ? (
              <EmptyState>
                No Tasks are linked to this Objective.
              </EmptyState>
            ) : (
              <TableContainer>
                <Table
                  size="small"
                >
                  <TableHead>
                    <TableRow>
                      <TableCell>
                        Task
                      </TableCell>

                      <TableCell>
                        Status
                      </TableCell>

                      <TableCell>
                        Priority
                      </TableCell>

                      <TableCell>
                        Owner
                      </TableCell>

                      <TableCell>
                        Due
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {connected
                      .tasks
                      .items
                      .map(
                        item => (
                          <TableRow
                            key={
                              item.workItemId
                            }
                            hover
                          >
                            <TableCell>
                              <Stack
                                spacing={0.25}
                              >
                                <Typography
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      700,
                                  }}
                                >
                                  {item.title}
                                </Typography>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {item.workItemKey}
                                </Typography>
                              </Stack>
                            </TableCell>

                            <TableCell>
                              <Chip
                                size="small"
                                variant="outlined"
                                label={
                                  item.status
                                }
                              />
                            </TableCell>

                            <TableCell>
                              {item.priority}
                            </TableCell>

                            <TableCell>
                              {item.ownerUserId ??
                                'Unassigned'}
                            </TableCell>

                            <TableCell>
                              {formatDateTime(
                                item.dueAtUtc,
                              )}
                            </TableCell>
                          </TableRow>
                        ),
                      )}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </Stack>
        </Paper>
      )}

      {activeTab ===
        'history' && (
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
            <SectionHeader
              title="History"
              description="Authoritative Objective activity aggregated from operational state and canonical connected records."
              count={
                capabilities
                  .canViewHistory
                  ? history.length
                  : undefined
              }
            />

            {!capabilities
              .canViewHistory ? (
              <Alert
                severity="info"
              >
                Objective History is not available in the current security context.
              </Alert>
            ) : history.length ===
              0 ? (
              <EmptyState>
                No Objective activity has been recorded.
              </EmptyState>
            ) : (
              <Stack
                spacing={1}
              >
                {history.map(
                  item => (
                    <Paper
                      key={
                        item.id
                      }
                      variant="outlined"
                      sx={{
                        p:
                          1.75,
                      }}
                    >
                      <Stack
                        spacing={0.75}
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
                            <Stack
                              direction="row"
                              spacing={0.75}
                              sx={{
                                alignItems:
                                  'center',
                                flexWrap:
                                  'wrap',
                              }}
                            >
                              <Chip
                                size="small"
                                label={
                                  item.source
                                }
                              />

                              <Typography
                                variant="body2"
                                sx={{
                                  fontWeight:
                                    750,
                                }}
                              >
                                {item.action}
                              </Typography>
                            </Stack>

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              {item.entityType} · {item.entityId}
                            </Typography>
                          </Box>

                          <Typography
                            variant="caption"
                            color="text.secondary"
                          >
                            {formatDateTime(
                              item.occurredAtUtc,
                            )}
                          </Typography>
                        </Stack>

                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Actor: {item.actorUserId ?? '—'} · Actor Organization: {item.actorOrganizationId ?? '—'} · Target Organization: {item.targetOrganizationId ?? '—'} · Access Path: {item.accessPath ?? '—'}
                        </Typography>

                        {(item.beforeJson ||
                          item.afterJson ||
                          item.detailJson) && (
                          <Box
                            component="details"
                            sx={{
                              mt:
                                0.5,
                            }}
                          >
                            <Typography
                              component="summary"
                              variant="caption"
                              sx={{
                                cursor:
                                  'pointer',
                                fontWeight:
                                  700,
                              }}
                            >
                              Change details
                            </Typography>

                            <Box
                              component="pre"
                              sx={{
                                mt:
                                  1,
                                mb:
                                  0,
                                p:
                                  1.25,
                                overflow:
                                  'auto',
                                bgcolor:
                                  'action.hover',
                                borderRadius:
                                  1,
                                fontSize:
                                  '0.75rem',
                                whiteSpace:
                                  'pre-wrap',
                                overflowWrap:
                                  'anywhere',
                              }}
                            >
                              {JSON.stringify(
                                {
                                  before:
                                    item.beforeJson,
                                  after:
                                    item.afterJson,
                                  detail:
                                    item.detailJson,
                                  designation:
                                    item.designation,
                                  accessGrantId:
                                    item.accessGrantId,
                                },
                                null,
                                2,
                              )}
                            </Box>
                          </Box>
                        )}
                      </Stack>
                    </Paper>
                  ),
                )}
              </Stack>
            )}
          </Stack>
        </Paper>
      )}

      <Dialog
        open={
          findingOpen
        }
        onClose={() => {
          if (
            !findingSubmitting
          ) {
            setFindingOpen(
              false,
            )
          }
        }}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Create Finding
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            {findingError && (
              <Alert
                severity="error"
              >
                {findingError}
              </Alert>
            )}

            <Box>
              <Typography
                variant="caption"
                color="text.secondary"
              >
                Finding Type
              </Typography>

              <Box
                sx={{
                  mt:
                    0.5,
                }}
              >
                <Chip
                  size="small"
                  label="Gap"
                />
              </Box>
            </Box>

            <TextField
              autoFocus
              required
              label="Title"
              value={
                findingTitle
              }
              onChange={
                event =>
                  setFindingTitle(
                    event.target.value,
                  )
              }
            />

            <TextField
              required
              multiline
              minRows={4}
              label="Statement"
              value={
                findingStatement
              }
              onChange={
                event =>
                  setFindingStatement(
                    event.target.value,
                  )
              }
            />

            <TextField
              multiline
              minRows={2}
              label="Impact"
              value={
                findingImpact
              }
              onChange={
                event =>
                  setFindingImpact(
                    event.target.value,
                  )
              }
            />

            <TextField
              multiline
              minRows={2}
              label="Recommendation"
              value={
                findingRecommendation
              }
              onChange={
                event =>
                  setFindingRecommendation(
                    event.target.value,
                  )
              }
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              findingSubmitting
            }
            onClick={() =>
              setFindingOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              findingSubmitting
            }
            onClick={() =>
              void submitFinding()
            }
          >
            {findingSubmitting
              ? 'Creating…'
              : 'Create Finding'}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={
          poamOpen
        }
        onClose={() => {
          if (
            !poamSubmitting
          ) {
            setPoamOpen(
              false,
            )
          }
        }}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Create POA&M Item
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            {poamError && (
              <Alert
                severity="error"
              >
                {poamError}
              </Alert>
            )}

            <TextField
              select
              required
              label="POA&M Plan"
              value={
                selectedPlanId
              }
              onChange={
                event =>
                  setSelectedPlanId(
                    event.target.value,
                  )
              }
            >
              {poamPlans.map(
                plan => (
                  <MenuItem
                    key={
                      plan.planId
                    }
                    value={
                      plan.planId
                    }
                  >
                    {plan.planKey} — {plan.title}
                  </MenuItem>
                ),
              )}
            </TextField>

            <TextField
              select
              label="Related Finding"
              value={
                selectedFindingId
              }
              onChange={
                event =>
                  setSelectedFindingId(
                    event.target.value,
                  )
              }
            >
              <MenuItem
                value=""
              >
                None
              </MenuItem>

              {connected
                .findings
                .items
                .map(
                  finding => (
                    <MenuItem
                      key={
                        finding.findingId
                      }
                      value={
                        finding.findingId
                      }
                    >
                      {finding.referenceCode} — {finding.title}
                    </MenuItem>
                  ),
                )}
            </TextField>

            <TextField
              required
              label="Title"
              value={
                poamTitle
              }
              onChange={
                event =>
                  setPoamTitle(
                    event.target.value,
                  )
              }
            />

            <TextField
              required
              multiline
              minRows={3}
              label="Deficiency"
              value={
                deficiency
              }
              onChange={
                event =>
                  setDeficiency(
                    event.target.value,
                  )
              }
            />

            <TextField
              required
              multiline
              minRows={4}
              label="Remediation Plan"
              value={
                remediationPlan
              }
              onChange={
                event =>
                  setRemediationPlan(
                    event.target.value,
                  )
              }
            />

            <TextField
              type="datetime-local"
              label="Target Completion"
              value={
                poamDueAt
              }
              onChange={
                event =>
                  setPoamDueAt(
                    event.target.value,
                  )
              }
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              poamSubmitting
            }
            onClick={() =>
              setPoamOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              poamSubmitting
            }
            onClick={() =>
              void submitPoam()
            }
          >
            {poamSubmitting
              ? 'Creating…'
              : 'Create POA&M'}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={
          taskOpen
        }
        onClose={() => {
          if (
            !taskSubmitting
          ) {
            setTaskOpen(
              false,
            )
          }
        }}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Create Task
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            {taskError && (
              <Alert
                severity="error"
              >
                {taskError}
              </Alert>
            )}

            <TextField
              autoFocus
              required
              label="Task Name"
              value={
                taskTitle
              }
              onChange={
                event =>
                  setTaskTitle(
                    event.target.value,
                  )
              }
            />

            <TextField
              multiline
              minRows={3}
              label="Description"
              value={
                taskDescription
              }
              onChange={
                event =>
                  setTaskDescription(
                    event.target.value,
                  )
              }
            />

            <TextField
              select
              label="Priority"
              value={
                taskPriority
              }
              onChange={
                event =>
                  setTaskPriority(
                    event.target
                      .value as
                      CreateAssessmentObjectiveTaskRequest[
                        'priority'
                      ],
                  )
              }
            >
              {[
                'Low',
                'Normal',
                'High',
                'Critical',
              ].map(
                priority => (
                  <MenuItem
                    key={
                      priority
                    }
                    value={
                      priority
                    }
                  >
                    {priority}
                  </MenuItem>
                ),
              )}
            </TextField>

            <TextField
              type="datetime-local"
              label="Due Date"
              value={
                taskDueAt
              }
              onChange={
                event =>
                  setTaskDueAt(
                    event.target.value,
                  )
              }
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              taskSubmitting
            }
            onClick={() =>
              setTaskOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              taskSubmitting
            }
            onClick={() =>
              void submitTask()
            }
          >
            {taskSubmitting
              ? 'Creating…'
              : 'Create Task'}
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}