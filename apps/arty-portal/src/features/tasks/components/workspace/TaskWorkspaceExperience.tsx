import {
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  Divider,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useParams,
} from 'react-router-dom'

import {
  artyPermissions,
} from '../../../../auth/permissions'

import {
  getWorkManagementTask,
  type WorkManagementTaskDetail,
} from '../../../../services/api/workManagementTasks'

import ArtyActionButton from '../../../../components/actions/ArtyActionButton'

import EnterpriseWorkspaceLayout from '../../../shared/enterprise/components/EnterpriseWorkspaceLayout'

import {
  TaskArchiveDialog,
  TaskAssignDialog,
  TaskEditDialog,
  TaskEndAssignmentDialog,
  TaskLifecycleDialog,
} from './TaskWorkspaceMutationDialogs'

import {
  useComplianceWorkspace,
} from '../../../compliance/context/ComplianceOperationsWorkspaceContext'

import {
  taskAssigneeLabel,
  taskDateLabel,
  taskLinkedRoute,
  taskPriorityLabel,
  taskStatusLabel,
} from '../../models/taskWorkspaceModel'

function errorMessage(
  error: unknown,
) {
  if (
    typeof error === 'object' &&
    error !== null &&
    'response' in error
  ) {
    const response =
      (
        error as {
          response?: {
            data?: {
              detail?: unknown
              error?: unknown
              title?: unknown
            }
          }
        }
      ).response

    const candidate =
      response?.data?.detail ??
      response?.data?.error ??
      response?.data?.title

    if (
      typeof candidate ===
        'string' &&
      candidate.trim()
    ) {
      return candidate
    }
  }

  if (
    error instanceof Error &&
    error.message.trim()
  ) {
    return error.message
  }

  return 'Unable to load the Task.'
}

export default function TaskWorkspaceExperience() {
  const navigate =
    useNavigate()

  const {
    workItemId,
  } =
    useParams<{
      workItemId:
        string
    }>()

  const runtime =
    useComplianceWorkspace()

  const [
    detail,
    setDetail,
  ] =
    useState<
      WorkManagementTaskDetail |
      null
    >(
      null,
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      false,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  /*
   * STEP240OBR35BB2BC_TASK_DETAIL_MUTATIONS
   *
   * Work.Manage and Work.Assign remain independent capabilities.
   * Mutation completion always triggers a fresh canonical detail read.
   */
  const [
    reloadVersion,
    setReloadVersion,
  ] =
    useState(
      0,
    )

  const [
    editOpen,
    setEditOpen,
  ] =
    useState(
      false,
    )

  const [
    lifecycleOpen,
    setLifecycleOpen,
  ] =
    useState(
      false,
    )

  const [
    archiveOpen,
    setArchiveOpen,
  ] =
    useState(
      false,
    )

  const [
    assignOpen,
    setAssignOpen,
  ] =
    useState(
      false,
    )

  const [
    endAssignment,
    setEndAssignment,
  ] =
    useState<
      WorkManagementTaskDetail[
        'assignments'
      ][number] |
      null
    >(
      null,
    )

  const canView =
    Boolean(
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .workView,
        ),
    )

  const canManage =
    Boolean(
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .workManage,
        ),
    )

  const canAssign =
    Boolean(
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .workAssign,
        ),
    )

  const mutationCompleted =
    () => {
      setEditOpen(
        false,
      )
      setLifecycleOpen(
        false,
      )
      setArchiveOpen(
        false,
      )
      setAssignOpen(
        false,
      )
      setEndAssignment(
        null,
      )
      setReloadVersion(
        value =>
          value + 1,
      )
    }

  useEffect(
    () => {
      if (
        !runtime.scope ||
        !canView ||
        !workItemId
      ) {
        return
      }

      const controller =
        new AbortController()

      const targetOrganizationId =
        runtime.scope
          .targetOrganizationId

      queueMicrotask(
        () => {
          if (
            controller
              .signal
              .aborted
          ) {
            return
          }

          setDetail(
            null,
          )

          setLoading(
            true,
          )

          setError(
            null,
          )
        },
      )

      void getWorkManagementTask(
        targetOrganizationId,
        workItemId,
        controller.signal,
      )
        .then(
          result => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setDetail(
                result,
              )
            }
          },
        )
        .catch(
          caught => {
            if (
              controller
                .signal
                .aborted
            ) {
              return
            }

            setDetail(
              null,
            )

            setError(
              errorMessage(
                caught,
              ),
            )
          },
        )
        .finally(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setLoading(
                false,
              )
            }
          },
        )

      return () =>
        controller.abort()
    },
    [
      runtime.scope,
      runtime.refreshVersion,
      canView,
      workItemId,
      reloadVersion,
    ],
  )

  if (!runtime.scope) {
    return (
      <Alert severity="warning">
        Select an authorized Compliance Operations workspace.
      </Alert>
    )
  }

  if (!canView) {
    return (
      <Alert severity="error">
        You do not have permission to view this Task.
      </Alert>
    )
  }

  if (!workItemId) {
    return (
      <Alert severity="error">
        A Task identifier is required.
      </Alert>
    )
  }

  if (loading && !detail) {
    return (
      <Stack
        direction="row"
        spacing={1.5}
        sx={{
          alignItems:
            'center',
          justifyContent:
            'center',
          py:
            6,
        }}
      >
        <CircularProgress
          size={24}
        />

        <Typography color="text.secondary">
          Loading Task…
        </Typography>
      </Stack>
    )
  }

  if (error || !detail) {
    return (
      <Stack spacing={2}>
        <Button
          sx={{
            alignSelf:
              'flex-start',
          }}
          onClick={() =>
            navigate(
              '/compliance/tasks',
            )
          }
        >
          Back to Tasks
        </Button>

        <Alert severity="error">
          {error ??
            'The Task is not available.'}
        </Alert>
      </Stack>
    )
  }

  const item =
    detail.item

  return (
    <EnterpriseWorkspaceLayout
      title={`${item.workItemKey} — ${item.title}`}
      description="Canonical Arty Task details, relationships, assignment state, and audit history."
    >
      <Stack spacing={2.5}>
        <Button
          sx={{
            alignSelf:
              'flex-start',
          }}
          onClick={() =>
            navigate(
              '/compliance/tasks',
            )
          }
        >
          Back to Tasks
        </Button>

        {(canManage ||
          canAssign) && (
          <Box
            role="group"
            aria-label="Task actions"
            sx={{
              display:
                'flex',
              alignItems:
                'center',
              justifyContent:
                'flex-end',
              gap:
                1,
              flexWrap:
                'wrap',
            }}
          >
            {canManage &&
              !item.isArchived && (
                <>
                  <ArtyActionButton
                    intent="edit"
                    variant="outlined"
                    onClick={() =>
                      setEditOpen(
                        true,
                      )
                    }
                  >
                    Edit Task
                  </ArtyActionButton>

                  <ArtyActionButton
                    intent="edit"
                    variant="outlined"
                    onClick={() =>
                      setLifecycleOpen(
                        true,
                      )
                    }
                  >
                    Change Status
                  </ArtyActionButton>
                </>
              )}

            {canAssign &&
              !item.isArchived && (
                <ArtyActionButton
                  intent="create"
                  variant="outlined"
                  onClick={() =>
                    setAssignOpen(
                      true,
                    )
                  }
                >
                  Assign User
                </ArtyActionButton>
              )}

            {canManage && (
              <ArtyActionButton
                intent={
                  item.isArchived
                    ? 'edit'
                    : 'delete'
                }
                variant="outlined"
                onClick={() =>
                  setArchiveOpen(
                    true,
                  )
                }
              >
                {
                  item.isArchived
                    ? 'Restore Task'
                    : 'Archive Task'
                }
              </ArtyActionButton>
            )}
          </Box>
        )}

        {editOpen && (
          <TaskEditDialog
            open
            organizationId={
              runtime.scope
                .targetOrganizationId
            }
            item={item}
            onClose={() =>
              setEditOpen(
                false,
              )
            }
            onCompleted={
              mutationCompleted
            }
          />
        )}

        {lifecycleOpen && (
          <TaskLifecycleDialog
            open
            organizationId={
              runtime.scope
                .targetOrganizationId
            }
            item={item}
            onClose={() =>
              setLifecycleOpen(
                false,
              )
            }
            onCompleted={
              mutationCompleted
            }
          />
        )}

        {archiveOpen && (
          <TaskArchiveDialog
            open
            organizationId={
              runtime.scope
                .targetOrganizationId
            }
            item={item}
            restore={
              item.isArchived
            }
            onClose={() =>
              setArchiveOpen(
                false,
              )
            }
            onCompleted={
              mutationCompleted
            }
          />
        )}

        {assignOpen && (
          <TaskAssignDialog
            open
            organizationId={
              runtime.scope
                .targetOrganizationId
            }
            item={item}
            onClose={() =>
              setAssignOpen(
                false,
              )
            }
            onCompleted={
              mutationCompleted
            }
          />
        )}

        {endAssignment && (
          <TaskEndAssignmentDialog
            open
            organizationId={
              runtime.scope
                .targetOrganizationId
            }
            item={item}
            assignment={
              endAssignment
            }
            onClose={() =>
              setEndAssignment(
                null,
              )
            }
            onCompleted={
              mutationCompleted
            }
          />
        )}

        <Stack
          direction="row"
          spacing={1}
          useFlexGap
          sx={{
            flexWrap:
              'wrap',
          }}
        >
          <Chip
            label={
              taskStatusLabel(
                item.status,
              )
            }
          />

          <Chip
            variant="outlined"
            label={
              taskPriorityLabel(
                item.priority,
              )
            }
          />

          <Chip
            variant="outlined"
            label={
              taskAssigneeLabel(
                item,
              )
            }
          />

          {item.isArchived && (
            <Chip
              variant="outlined"
              label="Archived"
            />
          )}
        </Stack>

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    700,
                }}
              >
                Task details
              </Typography>

              {item.description ? (
                <Typography>
                  {item.description}
                </Typography>
              ) : (
                <Typography color="text.secondary">
                  No description provided.
                </Typography>
              )}

              <Divider />

              <Stack
                direction={{
                  xs:
                    'column',
                  md:
                    'row',
                }}
                spacing={3}
                useFlexGap
                sx={{
                  flexWrap:
                    'wrap',
                }}
              >
                <Stack spacing={0.25}>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Start
                  </Typography>
                  <Typography variant="body2">
                    {
                      taskDateLabel(
                        item.startAtUtc,
                      )
                    }
                  </Typography>
                </Stack>

                <Stack spacing={0.25}>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Due
                  </Typography>
                  <Typography variant="body2">
                    {
                      taskDateLabel(
                        item.dueAtUtc,
                      )
                    }
                  </Typography>
                </Stack>

                <Stack spacing={0.25}>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Source workspace
                  </Typography>
                  <Typography variant="body2">
                    {
                      item.sourceWorkspace
                    }
                  </Typography>
                </Stack>

                <Stack spacing={0.25}>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Assignee
                  </Typography>
                  <Typography variant="body2">
                    {
                      taskAssigneeLabel(
                        item,
                      )
                    }
                  </Typography>
                </Stack>
              </Stack>
            </Stack>
          </CardContent>
        </Card>

        {item.changeReviewId &&
          item.changeReviewReference && (
            <Card variant="outlined">
              <CardContent>
                <Stack spacing={1}>
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        700,
                    }}
                  >
                    Change Review
                  </Typography>

                  <Button
                    sx={{
                      alignSelf:
                        'flex-start',
                      textTransform:
                        'none',
                    }}
                    onClick={() =>
                      navigate(
                        `/compliance/change-reviews/${item.changeReviewId}`,
                      )
                    }
                  >
                    {
                      item.changeReviewReference
                    }
                  </Button>
                </Stack>
              </CardContent>
            </Card>
          )}

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    700,
                }}
              >
                Linked objects
              </Typography>

              {item.assessmentId && (
                <Button
                  sx={{
                    alignSelf:
                      'flex-start',
                    textTransform:
                      'none',
                  }}
                  onClick={() =>
                    navigate(
                      `/assessments/${item.assessmentId}`,
                    )
                  }
                >
                  Open linked Assessment
                </Button>
              )}

              {item.links.length === 0 ? (
                <Typography
                  color="text.secondary"
                  variant="body2"
                >
                  No additional active links.
                </Typography>
              ) : (
                item.links.map(
                  link => {
                    const route =
                      taskLinkedRoute(
                        link,
                      )

                    return (
                      <Stack
                        key={link.linkId}
                        direction={{
                          xs:
                            'column',
                          sm:
                            'row',
                        }}
                        spacing={1}
                        sx={{
                          alignItems: {
                            xs:
                              'flex-start',
                            sm:
                              'center',
                          },
                        }}
                      >
                        <Chip
                          size="small"
                          label={
                            link.linkType
                          }
                        />

                        <Typography variant="body2">
                          {
                            link.targetStableKey ??
                            'Linked governed record'
                          }
                        </Typography>

                        {route && (
                          <Button
                            size="small"
                            onClick={() =>
                              navigate(
                                route,
                              )
                            }
                          >
                            Open
                          </Button>
                        )}
                      </Stack>
                    )
                  },
                )
              )}
            </Stack>
          </CardContent>
        </Card>

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    700,
                }}
              >
                Assignments
              </Typography>

              {detail.assignments.length === 0 ? (
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  No assignment history.
                </Typography>
              ) : (
                detail.assignments.map(
                  assignment => (
                    <Stack
                      key={
                        assignment.assignmentId
                      }
                      direction={{
                        xs:
                          'column',
                        sm:
                          'row',
                      }}
                      spacing={1}
                      sx={{
                        alignItems: {
                          xs:
                            'flex-start',
                          sm:
                            'center',
                        },
                      }}
                    >
                      <Chip
                        size="small"
                        label={
                          assignment.isCurrentUser
                            ? 'You'
                            : 'Assigned principal'
                        }
                      />

                      <Typography variant="body2">
                        {
                          assignment.assignmentKind
                        }
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {
                          assignment.isActive
                            ? 'Active'
                            : 'Ended'
                        }
                      </Typography>

                      {canAssign &&
                        assignment.isActive &&
                        !item.isArchived && (
                          <Button
                            size="small"
                            variant="text"
                            onClick={() =>
                              setEndAssignment(
                                assignment,
                              )
                            }
                          >
                            End assignment
                          </Button>
                        )}
                    </Stack>
                  ),
                )
              )}
            </Stack>
          </CardContent>
        </Card>

        <Card variant="outlined">
          <CardContent>
            <Stack spacing={1.5}>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    700,
                }}
              >
                Audit history
              </Typography>

              {detail.history.length === 0 ? (
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  No Task history is available.
                </Typography>
              ) : (
                detail.history.map(
                  history => (
                    <Stack
                      key={
                        history.historyId
                      }
                      spacing={0.25}
                    >
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            600,
                        }}
                      >
                        {
                          history.action
                        }
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {
                          new Intl.DateTimeFormat(
                            undefined,
                            {
                              dateStyle:
                                'medium',
                              timeStyle:
                                'short',
                            },
                          ).format(
                            new Date(
                              history.createdAtUtc,
                            ),
                          )
                        }
                        {' · '}
                        {
                          history.isCurrentActor
                            ? 'You'
                            : history.accessPath
                        }
                        {
                          history.designation
                            ? ` · ${history.designation}`
                            : ''
                        }
                      </Typography>
                    </Stack>
                  ),
                )
              )}
            </Stack>
          </CardContent>
        </Card>
      </Stack>
    </EnterpriseWorkspaceLayout>
  )
}