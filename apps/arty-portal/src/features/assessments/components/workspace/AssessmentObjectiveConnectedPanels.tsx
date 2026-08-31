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
  TextField,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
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

import {
  getAssessmentConfiguration,
  type AssessmentConfigurationResource,
} from '../../../../services/api/assessmentConfiguration'
import {
  ObjectiveArtifactsSection,
  ObjectiveDiscussionSection,
  ObjectiveDocumentationSection,
  ObjectiveFindingsPoamSection,
  ObjectiveTasksSection,
} from './AssessmentObjectiveCanonicalConnectedSections'

import AssessmentObjectiveArtifactActions
  from './AssessmentObjectiveArtifactActions'
import {
  objectiveHistoryActionLabel,
  objectiveHistoryActorLabel,
  objectiveHistoryChangeRows,
  objectiveHistoryDetailLabel,
  objectiveHistoryLabelToken,
  objectiveHistoryOrganizationLabel,
  objectiveHistoryRawPayload,
} from './assessmentObjectiveHistoryPresentation'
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
  requirementNodeId: string | null
  objectiveCode: string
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
      recordId?:
      string | null,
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
  requirementNodeId,
  objectiveCode,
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
    resources,
    setResources,
  ] =
    useState<
      AssessmentConfigurationResource[]
    >(
      [],
    )

  const [
    taskOwnerAssignmentId,
    setTaskOwnerAssignmentId,
  ] =
    useState(
      '',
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

  useEffect(
    () => {
      let cancelled =
        false

      const loadAssessmentResources =
        async () => {
          try {
            const configuration =
              await getAssessmentConfiguration(
                organizationId,
                assessmentId,
              )

            if (cancelled) {
              return
            }

            setResources(
              configuration.resources,
            )

            setTaskOwnerAssignmentId(
              current =>
                current &&
                configuration.resources.some(
                  resource =>
                    resource.assignmentId ===
                    current,
                )
                  ? current
                  : '',
            )
          } catch {
            if (cancelled) {
              return
            }

            setResources(
              [],
            )

            setTaskOwnerAssignmentId(
              '',
            )
          }
        }

      void loadAssessmentResources()

      return () => {
        cancelled =
          true
      }
    },
    [
      organizationId,
      assessmentId,
    ],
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

    const taskOwner =
      taskOwnerAssignmentId
        ? resources.find(
            resource =>
              resource.assignmentId ===
              taskOwnerAssignmentId,
          ) ??
          null
        : null

    if (
      taskOwnerAssignmentId &&
      !taskOwner
    ) {
      setTaskError(
        'The selected assignee is no longer assigned to this Assessment. Select another assignee or leave the Task unassigned.',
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
            taskOwner?.userId ??
            null,
          ownerResourceRoleDefinitionId:
            taskOwner
              ?.resourceRoleDefinitionId ??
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


      setTaskOwnerAssignmentId(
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
        <Stack
          spacing={2}
        >
          <AssessmentObjectiveArtifactActions
            organizationId={
              organizationId
            }
            assessmentId={
              assessmentId
            }
            requirementNodeId={
              requirementNodeId
            }
            objectiveNodeId={
              assessmentNodeId
            }
            objectiveCode={
              objectiveCode
            }
            canView={
              connected.artifacts
                .canView
            }
            onChanged={
              load
            }
          />

          <ObjectiveArtifactsSection
            section={
              connected.artifacts
            }
            onOpen={() =>
              onOpenSection(
                'evidence',
              )
            }
            onOpenRecord={
              artifactId =>
                onOpenSection(
                  'evidence',
                  artifactId,
                )
            }
          />
        </Stack>
      )}
      {activeTab ===
        'documentation' && (
        <ObjectiveDocumentationSection
          section={
            connected.documentation
          }
          onOpen={() =>
            onOpenSection(
              'documents',
            )
          }
          onOpenRecord={
            managedDocumentId =>
              onOpenSection(
                'documents',
                managedDocumentId,
              )
          }        />
      )}
      {activeTab ===
        'discussion' && (
        <ObjectiveDiscussionSection
          discussion={
            discussion
          }
        />
      )}
      {activeTab ===
        'findings' && (
        <ObjectiveFindingsPoamSection
          findings={
            connected.findings
          }
          poam={
            poam
          }
          capabilities={
            capabilities
          }
          hasPoamPlans={
            poamPlans.length >
            0
          }
          onCreateFinding={() =>
            setFindingOpen(
              true,
            )
          }
          onCreatePoam={() =>
            setPoamOpen(
              true,
            )
          }
          onOpen={() =>
            onOpenSection(
              'findings',
            )
          }
          onOpenRecord={
            findingId =>
              onOpenSection(
                'findings',
                findingId,
              )
          }        />
      )}
      {activeTab ===
        'tasks' && (
        <ObjectiveTasksSection
          section={
            connected.tasks
          }
          capabilities={
            capabilities
          }
          resources={
            resources
          }          onCreateTask={() =>
            setTaskOpen(
              true,
            )
          }
          onOpen={() =>
            onOpenSection(
              'tasks',
            )
          }
        />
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
                  item => {
                    const changes =
                      objectiveHistoryChangeRows(
                        item,
                      )

                    return (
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
                              gap:
                                1,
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
                                  {objectiveHistoryActionLabel(
                                    item.action,
                                  )}
                                </Typography>
                              </Stack>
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

                          <Stack
                            direction={{
                              xs:
                                'column',
                              lg:
                                'row',
                            }}
                            spacing={{
                              xs:
                                0.5,
                              lg:
                                2,
                            }}
                            sx={{
                              flexWrap:
                                'wrap',
                            }}
                          >
                            <Typography
                              variant="body2"
                            >
                              <Box
                                component="span"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                Actor:
                              </Box>{' '}
                              {objectiveHistoryActorLabel(
                                item,
                              )}
                            </Typography>

                            <Typography
                              variant="body2"
                            >
                              <Box
                                component="span"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                Actor Organization:
                              </Box>{' '}
                              {objectiveHistoryOrganizationLabel(
                                item.actorOrganizationName,
                                item.actorOrganizationId,
                              )}
                            </Typography>

                            <Typography
                              variant="body2"
                            >
                              <Box
                                component="span"
                                sx={{
                                  fontWeight:
                                    700,
                                }}
                              >
                                Target Organization:
                              </Box>{' '}
                              {objectiveHistoryOrganizationLabel(
                                item.targetOrganizationName,
                                item.targetOrganizationId,
                              )}
                            </Typography>
                          </Stack>

                          {(item.accessPath ||
                            item.designation) && (
                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              Access Path:{' '}
                              {item.accessPath
                                ? objectiveHistoryLabelToken(
                                    item.accessPath,
                                  )
                                : '—'}
                              {' · '}
                              Designation:{' '}
                              {item.designation
                                ? objectiveHistoryLabelToken(
                                    item.designation,
                                  )
                                : '—'}
                            </Typography>
                          )}

                          {changes.length >
                            0 && (
                            <TableContainer
                              sx={{
                                border:
                                  1,
                                borderColor:
                                  'divider',
                                borderRadius:
                                  1,
                              }}
                            >
                              <Table
                                size="small"
                                aria-label="Objective History changes"
                              >
                                <TableHead>
                                  <TableRow>
                                    <TableCell>
                                      Field
                                    </TableCell>

                                    <TableCell>
                                      Previous
                                    </TableCell>

                                    <TableCell>
                                      New
                                    </TableCell>
                                  </TableRow>
                                </TableHead>

                                <TableBody>
                                  {changes.map(
                                    (
                                      change,
                                      index,
                                    ) => (
                                      <TableRow
                                        key={`${item.id}-${change.field}-${index}`}
                                      >
                                        <TableCell
                                          sx={{
                                            fontWeight:
                                              700,
                                            verticalAlign:
                                              'top',
                                            width:
                                              '26%',
                                          }}
                                        >
                                          {change.field}
                                        </TableCell>

                                        <TableCell
                                          sx={{
                                            verticalAlign:
                                              'top',
                                            overflowWrap:
                                              'anywhere',
                                          }}
                                        >
                                          {change.previous}
                                        </TableCell>

                                        <TableCell
                                          sx={{
                                            verticalAlign:
                                              'top',
                                            overflowWrap:
                                              'anywhere',
                                          }}
                                        >
                                          {change.next}
                                        </TableCell>
                                      </TableRow>
                                    ),
                                  )}
                                </TableBody>
                              </Table>
                            </TableContainer>
                          )}

                          {item.detailJson && (
                            <Box
                              sx={{
                                p:
                                  1.25,
                                bgcolor:
                                  'action.hover',
                                borderRadius:
                                  1,
                              }}
                            >
                              <Typography
                                variant="caption"
                                sx={{
                                  display:
                                    'block',
                                  fontWeight:
                                    700,
                                  mb:
                                    0.4,
                                }}
                              >
                                Details
                              </Typography>

                              <Typography
                                variant="body2"
                                sx={{
                                  overflowWrap:
                                    'anywhere',
                                }}
                              >
                                {objectiveHistoryDetailLabel(
                                  item.detailJson,
                                )}
                              </Typography>
                            </Box>
                          )}

                          <Box
                            component="details"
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
                              Audit provenance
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
                              {objectiveHistoryRawPayload(
                                item,
                              )}
                            </Box>
                          </Box>
                        </Stack>
                      </Paper>
                    )
                  },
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
              label="Assignee"
              value={
                taskOwnerAssignmentId
              }
              onChange={
                event =>
                  setTaskOwnerAssignmentId(
                    event.target.value,
                  )
              }
              helperText={
                resources.length > 0
                  ? 'Optional. Assignees are limited to Assessment resource assignments.'
                  : 'No Assessment resource assignments are currently available. The Task can remain unassigned.'
              }
            >
              <MenuItem
                value=""
              >
                Unassigned
              </MenuItem>

              {resources.map(
                resource => (
                  <MenuItem
                    key={
                      resource.assignmentId
                    }
                    value={
                      resource.assignmentId
                    }
                  >
                    {resource.displayName}
                    {' · '}
                    {resource.roleName}
                    {resource.isPrimary
                      ? ' · Primary'
                      : ''}
                  </MenuItem>
                ),
              )}
            </TextField>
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