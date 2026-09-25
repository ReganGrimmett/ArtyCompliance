import {
  useEffect,
  useId,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControl,
  FormHelperText,
  InputLabel,
  MenuItem,
  Select,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import ArtyActionButton from '../../../../components/actions/ArtyActionButton'

import {
  archiveWorkManagementTask,
  assignWorkManagementTask,
  createWorkManagementTask,
  endWorkManagementTaskAssignment,
  listWorkManagementTaskOptions,
  restoreWorkManagementTask,
  transitionWorkManagementTask,
  updateWorkManagementTask,
  type WorkManagementTaskAssignment,
  type WorkManagementTaskMutationIntent,
  type WorkManagementTaskOption,
  type WorkManagementTaskWorkspaceItem,
} from '../../../../services/api/workManagementTasks'

const taskPriorities = [
  'Low',
  'Normal',
  'High',
  'Critical',
] as const

const assignmentKinds = [
  'Owner',
  'Contributor',
  'Reviewer',
  'Approver',
  'Observer',
] as const

type SelectorKind =
  | 'user'
  | 'resource-role'
  | 'assessment'

function mutationErrorMessage(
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
      typeof candidate === 'string' &&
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

  return 'The Task operation could not be completed.'
}

function toLocalDateTime(
  value: string | null,
) {
  if (!value) {
    return ''
  }

  const parsed =
    new Date(
      value,
    )

  if (
    !Number.isFinite(
      parsed.getTime(),
    )
  ) {
    return ''
  }

  const local =
    new Date(
      parsed.getTime() -
      parsed.getTimezoneOffset() *
        60_000,
    )

  return local
    .toISOString()
    .slice(
      0,
      16,
    )
}

function nowLocalDateTime() {
  return toLocalDateTime(
    new Date().toISOString(),
  )
}

function toUtcDateTime(
  value: string,
): string | null | undefined {
  const normalized =
    value.trim()

  if (!normalized) {
    return null
  }

  const parsed =
    new Date(
      normalized,
    )

  if (
    !Number.isFinite(
      parsed.getTime(),
    )
  ) {
    return undefined
  }

  return parsed.toISOString()
}

function validateDateRange(
  startAtUtc: string | null,
  dueAtUtc: string | null,
) {
  if (
    startAtUtc &&
    dueAtUtc &&
    Date.parse(
      dueAtUtc,
    ) <
      Date.parse(
        startAtUtc,
      )
  ) {
    return 'Due date cannot be before the start date.'
  }

  return null
}

function readableStatus(
  value: string,
) {
  return value
    .replace(
      /([a-z0-9])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[-_]+/g,
      ' ',
    )
    .trim()
}

function taskLifecycleTargets(
  status: string,
): readonly string[] {
  switch (status) {
    case 'Backlog':
      return [
        'Ready',
        'Cancelled',
      ]

    case 'Ready':
      return [
        'Backlog',
        'InProgress',
        'Cancelled',
      ]

    case 'InProgress':
      return [
        'Blocked',
        'Ready',
        'Complete',
        'Cancelled',
      ]

    case 'Blocked':
      return [
        'InProgress',
        'Cancelled',
      ]

    case 'Complete':
      return [
        'InProgress',
      ]

    case 'Cancelled':
      return [
        'Backlog',
      ]

    default:
      return []
  }
}

type TaskOptionSelectorProps = {
  open: boolean
  organizationId: string
  kind: SelectorKind
  intent: WorkManagementTaskMutationIntent
  label: string
  value: string | null
  currentLabel?: string | null
  helperText?: string
  required?: boolean
  onChange: (
    value: string | null,
  ) => void
}

function TaskOptionSelector(
  props: TaskOptionSelectorProps,
) {
  const id =
    useId()

  const [
    search,
    setSearch,
  ] =
    useState(
      '',
    )

  const [
    options,
    setOptions,
  ] =
    useState<
      readonly WorkManagementTaskOption[]
    >(
      [],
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

  useEffect(
    () => {
      if (!props.open) {
        return
      }

      const controller =
        new AbortController()

      const timer =
        window.setTimeout(
          () => {
            setLoading(
              true,
            )

            setError(
              null,
            )

            void listWorkManagementTaskOptions(
              props.organizationId,
              props.kind,
              props.intent,
              search,
              100,
              controller.signal,
            )
              .then(
                result => {
                  if (
                    controller
                      .signal
                      .aborted
                  ) {
                    return
                  }

                  setOptions(
                    result.items,
                  )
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

                  setOptions(
                    [],
                  )

                  setError(
                    mutationErrorMessage(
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
          },
          200,
        )

      return () => {
        window.clearTimeout(
          timer,
        )

        controller.abort()
      }
    },
    [
      props.open,
      props.organizationId,
      props.kind,
      props.intent,
      search,
    ],
  )

  const availableOptions =
    useMemo(
      () => {
        if (
          !props.value ||
          options.some(
            option =>
              option.id ===
              props.value,
          )
        ) {
          return options
        }

        const kind =
          props.kind ===
            'resource-role'
            ? 'ResourceRole'
            : props.kind ===
                'assessment'
              ? 'Assessment'
              : 'User'

        return [
          {
            id:
              props.value,
            kind,
            label:
              props.currentLabel ??
              'Current selection',
            secondaryLabel:
              null,
            organizationId:
              null,
          } satisfies WorkManagementTaskOption,
          ...options,
        ]
      },
      [
        options,
        props.currentLabel,
        props.kind,
        props.value,
      ],
    )

  const searchLabel =
    `Search ${props.label.toLowerCase()}`

  return (
    <Stack spacing={1}>
      <TextField
        size="small"
        label={searchLabel}
        value={search}
        disabled={loading}
        slotProps={{
          htmlInput: {
            maxLength:
              200,
          },
        }}
        onChange={
          event =>
            setSearch(
              event.target.value,
            )
        }
      />

      <FormControl
        size="small"
        fullWidth
        required={
          props.required
        }
        error={
          Boolean(
            error,
          )
        }
      >
        <InputLabel
          id={`${id}-label`}
        >
          {props.label}
        </InputLabel>

        <Select
          labelId={`${id}-label`}
          label={props.label}
          value={
            props.value ??
            ''
          }
          onChange={
            event =>
              props.onChange(
                event.target.value
                  ? String(
                      event.target
                        .value,
                    )
                  : null,
              )
          }
        >
          {!props.required && (
            <MenuItem value="">
              None
            </MenuItem>
          )}

          {availableOptions.map(
            option => (
              <MenuItem
                key={
                  option.id
                }
                value={
                  option.id
                }
              >
                <Stack
                  spacing={0.125}
                >
                  <Typography
                    variant="body2"
                  >
                    {
                      option.label
                    }
                  </Typography>

                  {option.secondaryLabel && (
                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      {
                        option.secondaryLabel
                      }
                    </Typography>
                  )}
                </Stack>
              </MenuItem>
            ),
          )}
        </Select>

        <FormHelperText>
          {
            error ??
            (
              loading
                ? 'Loading authorized options...'
                : props.helperText
            )
          }
        </FormHelperText>
      </FormControl>
    </Stack>
  )
}

type TaskCreateDialogProps = {
  open: boolean
  organizationId: string
  onClose: () => void
  onCreated: (
    workItemId: string,
  ) => void
}

export function TaskCreateDialog(
  props: TaskCreateDialogProps,
) {
  const [
    workItemKey,
    setWorkItemKey,
  ] =
    useState(
      '',
    )

  const [
    title,
    setTitle,
  ] =
    useState(
      '',
    )

  const [
    description,
    setDescription,
  ] =
    useState(
      '',
    )

  const [
    priority,
    setPriority,
  ] =
    useState(
      'Normal',
    )

  const [
    assessmentId,
    setAssessmentId,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    ownerUserId,
    setOwnerUserId,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    ownerRoleId,
    setOwnerRoleId,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    startAt,
    setStartAt,
  ] =
    useState(
      '',
    )

  const [
    dueAt,
    setDueAt,
  ] =
    useState(
      '',
    )

  const [
    busy,
    setBusy,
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

  const submit =
    async () => {
      const normalizedTitle =
        title.trim()

      if (!normalizedTitle) {
        setError(
          'Task title is required.',
        )
        return
      }

      const startAtUtc =
        toUtcDateTime(
          startAt,
        )

      const dueAtUtc =
        toUtcDateTime(
          dueAt,
        )

      if (
        startAtUtc ===
          undefined ||
        dueAtUtc ===
          undefined
      ) {
        setError(
          'Enter valid Task dates.',
        )
        return
      }

      const dateError =
        validateDateRange(
          startAtUtc,
          dueAtUtc,
        )

      if (dateError) {
        setError(
          dateError,
        )
        return
      }

      setBusy(
        true,
      )
      setError(
        null,
      )

      try {
        const result =
          await createWorkManagementTask(
            props.organizationId,
            {
              assessmentId,
              workItemKey:
                workItemKey.trim() ||
                null,
              title:
                normalizedTitle,
              description:
                description.trim() ||
                null,
              priority,
              ownerUserId,
              ownerResourceRoleDefinitionId:
                ownerRoleId,
              startAtUtc,
              dueAtUtc,
            },
          )

        props.onCreated(
          result.workItemId,
        )
      }
      catch (caught) {
        setError(
          mutationErrorMessage(
            caught,
          ),
        )
      }
      finally {
        setBusy(
          false,
        )
      }
    }

  return (
    <Dialog
      open={props.open}
      onClose={
        busy
          ? undefined
          : props.onClose
      }
      maxWidth="md"
      fullWidth
      aria-labelledby="create-task-title"
    >
      <DialogTitle id="create-task-title">
        Create Task
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={2}>
          <Alert
            severity="info"
            variant="outlined"
          >
            Create a canonical Arty Task for the active target. Assessment and owner choices are limited to the current authorized security context.
          </Alert>

          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                md:
                  'repeat(2, minmax(0, 1fr))',
              },
              gap:
                2,
            }}
          >
            <TextField
              size="small"
              label="Task ID"
              value={
                workItemKey
              }
              helperText="Optional. Leave blank to let Arty allocate the Task ID."
              slotProps={{
                htmlInput: {
                  maxLength:
                    200,
                },
              }}
              onChange={
                event =>
                  setWorkItemKey(
                    event.target
                      .value,
                  )
              }
            />

            <FormControl
              size="small"
              fullWidth
            >
              <InputLabel id="create-task-priority-label">
                Priority
              </InputLabel>

              <Select
                labelId="create-task-priority-label"
                label="Priority"
                value={
                  priority
                }
                onChange={
                  event =>
                    setPriority(
                      String(
                        event.target
                          .value,
                      ),
                    )
                }
              >
                {taskPriorities.map(
                  value => (
                    <MenuItem
                      key={value}
                      value={value}
                    >
                      {value}
                    </MenuItem>
                  ),
                )}
              </Select>
            </FormControl>
          </Box>

          <TextField
            required
            size="small"
            label="Title"
            value={title}
            slotProps={{
              htmlInput: {
                maxLength:
                  500,
              },
            }}
            onChange={
              event =>
                setTitle(
                  event.target.value,
                )
            }
          />

          <TextField
            size="small"
            label="Description"
            value={
              description
            }
            multiline
            minRows={4}
            slotProps={{
              htmlInput: {
                maxLength:
                  8000,
              },
            }}
            onChange={
              event =>
                setDescription(
                  event.target
                    .value,
                )
            }
          />

          <TaskOptionSelector
            open={props.open}
            organizationId={
              props.organizationId
            }
            kind="assessment"
            intent="Create"
            label="Assessment"
            value={
              assessmentId
            }
            helperText="Optional Assessment scope."
            onChange={
              setAssessmentId
            }
          />

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                md:
                  'repeat(2, minmax(0, 1fr))',
              },
              gap:
                2,
            }}
          >
            <TaskOptionSelector
              open={props.open}
              organizationId={
                props.organizationId
              }
              kind="user"
              intent="Create"
              label="Owner user"
              value={
                ownerUserId
              }
              helperText="Optional authorized Arty user."
              onChange={
                setOwnerUserId
              }
            />

            <TaskOptionSelector
              open={props.open}
              organizationId={
                props.organizationId
              }
              kind="resource-role"
              intent="Create"
              label="Owner role"
              value={
                ownerRoleId
              }
              helperText="Optional active Work Management resource role."
              onChange={
                setOwnerRoleId
              }
            />
          </Box>

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                md:
                  'repeat(2, minmax(0, 1fr))',
              },
              gap:
                2,
            }}
          >
            <TextField
              size="small"
              type="datetime-local"
              label="Start"
              value={startAt}
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
              onChange={
                event =>
                  setStartAt(
                    event.target.value,
                  )
              }
            />

            <TextField
              size="small"
              type="datetime-local"
              label="Due"
              value={dueAt}
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
              onChange={
                event =>
                  setDueAt(
                    event.target.value,
                  )
              }
            />
          </Box>
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          disabled={busy}
          onClick={
            props.onClose
          }
        >
          Cancel
        </Button>

        <ArtyActionButton
          intent="create"
          loading={busy}
          disabled={
            !title.trim()
          }
          disabledReason={
            !title.trim()
              ? 'Task title is required.'
              : undefined
          }
          onClick={() =>
            void submit()
          }
        >
          Create Task
        </ArtyActionButton>
      </DialogActions>
    </Dialog>
  )
}

type TaskEditDialogProps = {
  open: boolean
  organizationId: string
  item: WorkManagementTaskWorkspaceItem
  onClose: () => void
  onCompleted: () => void
}

export function TaskEditDialog(
  props: TaskEditDialogProps,
) {
  const [
    title,
    setTitle,
  ] =
    useState(
      props.item.title,
    )

  const [
    description,
    setDescription,
  ] =
    useState(
      props.item.description ??
      '',
    )

  const [
    priority,
    setPriority,
  ] =
    useState(
      props.item.priority,
    )

  const [
    ownerUserId,
    setOwnerUserId,
  ] =
    useState<
      string |
      null
    >(
      props.item
        .ownerUserId,
    )

  const [
    ownerRoleId,
    setOwnerRoleId,
  ] =
    useState<
      string |
      null
    >(
      props.item
        .ownerResourceRoleDefinitionId,
    )

  const [
    startAt,
    setStartAt,
  ] =
    useState(
      toLocalDateTime(
        props.item
          .startAtUtc,
      ),
    )

  const [
    dueAt,
    setDueAt,
  ] =
    useState(
      toLocalDateTime(
        props.item
          .dueAtUtc,
      ),
    )

  const [
    busy,
    setBusy,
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

  const submit =
    async () => {
      const normalizedTitle =
        title.trim()

      if (!normalizedTitle) {
        setError(
          'Task title is required.',
        )
        return
      }

      const startAtUtc =
        toUtcDateTime(
          startAt,
        )

      const dueAtUtc =
        toUtcDateTime(
          dueAt,
        )

      if (
        startAtUtc ===
          undefined ||
        dueAtUtc ===
          undefined
      ) {
        setError(
          'Enter valid Task dates.',
        )
        return
      }

      const dateError =
        validateDateRange(
          startAtUtc,
          dueAtUtc,
        )

      if (dateError) {
        setError(
          dateError,
        )
        return
      }

      setBusy(
        true,
      )
      setError(
        null,
      )

      try {
        await updateWorkManagementTask(
          props.organizationId,
          props.item.workItemId,
          {
            expectedConcurrencyToken:
              props.item
                .concurrencyToken,
            title:
              normalizedTitle,
            description:
              description.trim() ||
              null,
            priority,
            ownerUserId,
            ownerResourceRoleDefinitionId:
              ownerRoleId,
            startAtUtc,
            dueAtUtc,
          },
        )

        props.onCompleted()
      }
      catch (caught) {
        setError(
          mutationErrorMessage(
            caught,
          ),
        )
      }
      finally {
        setBusy(
          false,
        )
      }
    }

  return (
    <Dialog
      open={props.open}
      onClose={
        busy
          ? undefined
          : props.onClose
      }
      maxWidth="md"
      fullWidth
      aria-labelledby="edit-task-title"
    >
      <DialogTitle id="edit-task-title">
        Edit Task
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={2}>
          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          <TextField
            required
            size="small"
            label="Title"
            value={title}
            slotProps={{
              htmlInput: {
                maxLength:
                  500,
              },
            }}
            onChange={
              event =>
                setTitle(
                  event.target.value,
                )
            }
          />

          <TextField
            size="small"
            label="Description"
            value={
              description
            }
            multiline
            minRows={4}
            slotProps={{
              htmlInput: {
                maxLength:
                  8000,
              },
            }}
            onChange={
              event =>
                setDescription(
                  event.target.value,
                )
            }
          />

          <FormControl
            size="small"
            fullWidth
          >
            <InputLabel id="edit-task-priority-label">
              Priority
            </InputLabel>

            <Select
              labelId="edit-task-priority-label"
              label="Priority"
              value={priority}
              onChange={
                event =>
                  setPriority(
                    String(
                      event.target
                        .value,
                    ),
                  )
              }
            >
              {taskPriorities.map(
                value => (
                  <MenuItem
                    key={value}
                    value={value}
                  >
                    {value}
                  </MenuItem>
                ),
              )}
            </Select>
          </FormControl>

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                md:
                  'repeat(2, minmax(0, 1fr))',
              },
              gap:
                2,
            }}
          >
            <TaskOptionSelector
              open={props.open}
              organizationId={
                props.organizationId
              }
              kind="user"
              intent="Manage"
              label="Owner user"
              value={
                ownerUserId
              }
              currentLabel={
                ownerUserId
                  ? 'Current owner user'
                  : null
              }
              onChange={
                setOwnerUserId
              }
            />

            <TaskOptionSelector
              open={props.open}
              organizationId={
                props.organizationId
              }
              kind="resource-role"
              intent="Manage"
              label="Owner role"
              value={
                ownerRoleId
              }
              currentLabel={
                props.item
                  .ownerResourceRoleName
              }
              onChange={
                setOwnerRoleId
              }
            />
          </Box>

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                md:
                  'repeat(2, minmax(0, 1fr))',
              },
              gap:
                2,
            }}
          >
            <TextField
              size="small"
              type="datetime-local"
              label="Start"
              value={startAt}
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
              onChange={
                event =>
                  setStartAt(
                    event.target.value,
                  )
              }
            />

            <TextField
              size="small"
              type="datetime-local"
              label="Due"
              value={dueAt}
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
              onChange={
                event =>
                  setDueAt(
                    event.target.value,
                  )
              }
            />
          </Box>
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          disabled={busy}
          onClick={
            props.onClose
          }
        >
          Cancel
        </Button>

        <ArtyActionButton
          intent="save"
          loading={busy}
          disabled={
            !title.trim()
          }
          onClick={() =>
            void submit()
          }
        >
          Save Task
        </ArtyActionButton>
      </DialogActions>
    </Dialog>
  )
}

type TaskLifecycleDialogProps = {
  open: boolean
  organizationId: string
  item: WorkManagementTaskWorkspaceItem
  onClose: () => void
  onCompleted: () => void
}

export function TaskLifecycleDialog(
  props: TaskLifecycleDialogProps,
) {
  const targets =
    taskLifecycleTargets(
      props.item.status,
    )

  const [
    target,
    setTarget,
  ] =
    useState(
      targets[0] ??
      '',
    )

  const [
    comment,
    setComment,
  ] =
    useState(
      '',
    )

  const [
    busy,
    setBusy,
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

  const submit =
    async () => {
      if (!target) {
        return
      }

      setBusy(
        true,
      )
      setError(
        null,
      )

      try {
        await transitionWorkManagementTask(
          props.organizationId,
          props.item.workItemId,
          {
            expectedConcurrencyToken:
              props.item
                .concurrencyToken,
            toState:
              target,
            comment:
              comment.trim() ||
              null,
          },
        )

        props.onCompleted()
      }
      catch (caught) {
        setError(
          mutationErrorMessage(
            caught,
          ),
        )
      }
      finally {
        setBusy(
          false,
        )
      }
    }

  return (
    <Dialog
      open={props.open}
      onClose={
        busy
          ? undefined
          : props.onClose
      }
      maxWidth="sm"
      fullWidth
      aria-labelledby="task-status-title"
    >
      <DialogTitle id="task-status-title">
        Change Task Status
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={2}>
          <Alert
            severity="info"
            variant="outlined"
          >
            Current status: {
              readableStatus(
                props.item.status,
              )
            }
          </Alert>

          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          {targets.length === 0 ? (
            <Alert severity="warning">
              No governed lifecycle transition is available from the current status.
            </Alert>
          ) : (
            <FormControl
              size="small"
              fullWidth
            >
              <InputLabel id="task-transition-label">
                New status
              </InputLabel>

              <Select
                labelId="task-transition-label"
                label="New status"
                value={target}
                onChange={
                  event =>
                    setTarget(
                      String(
                        event.target
                          .value,
                      ),
                    )
                }
              >
                {targets.map(
                  value => (
                    <MenuItem
                      key={value}
                      value={value}
                    >
                      {
                        readableStatus(
                          value,
                        )
                      }
                    </MenuItem>
                  ),
                )}
              </Select>
            </FormControl>
          )}

          <TextField
            size="small"
            label="Comment"
            value={comment}
            multiline
            minRows={3}
            slotProps={{
              htmlInput: {
                maxLength:
                  4000,
              },
            }}
            onChange={
              event =>
                setComment(
                  event.target.value,
                )
            }
          />
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          disabled={busy}
          onClick={
            props.onClose
          }
        >
          Cancel
        </Button>

        <ArtyActionButton
          intent="save"
          loading={busy}
          disabled={
            !target
          }
          onClick={() =>
            void submit()
          }
        >
          Change Status
        </ArtyActionButton>
      </DialogActions>
    </Dialog>
  )
}

type TaskArchiveDialogProps = {
  open: boolean
  organizationId: string
  item: WorkManagementTaskWorkspaceItem
  restore: boolean
  onClose: () => void
  onCompleted: () => void
}

export function TaskArchiveDialog(
  props: TaskArchiveDialogProps,
) {
  const [
    busy,
    setBusy,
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

  const submit =
    async () => {
      setBusy(
        true,
      )
      setError(
        null,
      )

      try {
        if (props.restore) {
          await restoreWorkManagementTask(
            props.organizationId,
            props.item.workItemId,
            props.item
              .concurrencyToken,
          )
        }
        else {
          await archiveWorkManagementTask(
            props.organizationId,
            props.item.workItemId,
            props.item
              .concurrencyToken,
          )
        }

        props.onCompleted()
      }
      catch (caught) {
        setError(
          mutationErrorMessage(
            caught,
          ),
        )
      }
      finally {
        setBusy(
          false,
        )
      }
    }

  return (
    <Dialog
      open={props.open}
      onClose={
        busy
          ? undefined
          : props.onClose
      }
      maxWidth="sm"
      fullWidth
      aria-labelledby="task-archive-title"
    >
      <DialogTitle id="task-archive-title">
        {
          props.restore
            ? 'Restore Task'
            : 'Archive Task'
        }
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={2}>
          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          <Typography>
            {
              props.restore
                ? 'Restore this Task to the active workspace?'
                : 'Archive this Task? It remains part of the canonical Task history and can be restored later.'
            }
          </Typography>
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          disabled={busy}
          onClick={
            props.onClose
          }
        >
          Cancel
        </Button>

        <ArtyActionButton
          intent={
            props.restore
              ? 'edit'
              : 'delete'
          }
          loading={busy}
          onClick={() =>
            void submit()
          }
        >
          {
            props.restore
              ? 'Restore Task'
              : 'Archive Task'
          }
        </ArtyActionButton>
      </DialogActions>
    </Dialog>
  )
}

type TaskAssignDialogProps = {
  open: boolean
  organizationId: string
  item: WorkManagementTaskWorkspaceItem
  onClose: () => void
  onCompleted: () => void
}

export function TaskAssignDialog(
  props: TaskAssignDialogProps,
) {
  const [
    assignedUserId,
    setAssignedUserId,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    assignmentKind,
    setAssignmentKind,
  ] =
    useState<
      typeof assignmentKinds[number]
    >(
      'Contributor',
    )

  const [
    effectiveFrom,
    setEffectiveFrom,
  ] =
    useState(
      nowLocalDateTime(),
    )

  const [
    effectiveTo,
    setEffectiveTo,
  ] =
    useState(
      '',
    )

  const [
    reason,
    setReason,
  ] =
    useState(
      '',
    )

  const [
    busy,
    setBusy,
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

  const submit =
    async () => {
      if (!assignedUserId) {
        setError(
          'Select an authorized Arty user.',
        )
        return
      }

      const effectiveFromUtc =
        toUtcDateTime(
          effectiveFrom,
        )

      const effectiveToUtc =
        toUtcDateTime(
          effectiveTo,
        )

      if (
        !effectiveFromUtc ||
        effectiveToUtc ===
          undefined
      ) {
        setError(
          'Enter a valid assignment start date.',
        )
        return
      }

      const dateError =
        validateDateRange(
          effectiveFromUtc,
          effectiveToUtc,
        )

      if (dateError) {
        setError(
          dateError,
        )
        return
      }

      setBusy(
        true,
      )
      setError(
        null,
      )

      try {
        await assignWorkManagementTask(
          props.organizationId,
          props.item.workItemId,
          {
            expectedWorkItemConcurrencyToken:
              props.item
                .concurrencyToken,
            assignedUserId,
            assignmentKind,
            effectiveFromUtc,
            effectiveToUtc,
            changeReason:
              reason.trim() ||
              null,
          },
        )

        props.onCompleted()
      }
      catch (caught) {
        setError(
          mutationErrorMessage(
            caught,
          ),
        )
      }
      finally {
        setBusy(
          false,
        )
      }
    }

  return (
    <Dialog
      open={props.open}
      onClose={
        busy
          ? undefined
          : props.onClose
      }
      maxWidth="sm"
      fullWidth
      aria-labelledby="assign-task-title"
    >
      <DialogTitle id="assign-task-title">
        Assign User
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={2}>
          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          <TaskOptionSelector
            open={props.open}
            organizationId={
              props.organizationId
            }
            kind="user"
            intent="Assign"
            label="Assigned user"
            value={
              assignedUserId
            }
            required
            helperText="Only users authorized in the active target context are available."
            onChange={
              setAssignedUserId
            }
          />

          <FormControl
            size="small"
            fullWidth
          >
            <InputLabel id="task-assignment-kind-label">
              Assignment type
            </InputLabel>

            <Select
              labelId="task-assignment-kind-label"
              label="Assignment type"
              value={
                assignmentKind
              }
              onChange={
                event =>
                  setAssignmentKind(
                    event.target
                      .value as
                      typeof assignmentKinds[number],
                  )
              }
            >
              {assignmentKinds.map(
                value => (
                  <MenuItem
                    key={value}
                    value={value}
                  >
                    {value}
                  </MenuItem>
                ),
              )}
            </Select>
          </FormControl>

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                sm:
                  'repeat(2, minmax(0, 1fr))',
              },
              gap:
                2,
            }}
          >
            <TextField
              required
              size="small"
              type="datetime-local"
              label="Effective from"
              value={
                effectiveFrom
              }
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
              onChange={
                event =>
                  setEffectiveFrom(
                    event.target
                      .value,
                  )
              }
            />

            <TextField
              size="small"
              type="datetime-local"
              label="Effective until"
              value={
                effectiveTo
              }
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
              onChange={
                event =>
                  setEffectiveTo(
                    event.target
                      .value,
                  )
              }
            />
          </Box>

          <TextField
            size="small"
            label="Assignment reason"
            value={reason}
            multiline
            minRows={3}
            slotProps={{
              htmlInput: {
                maxLength:
                  4000,
              },
            }}
            onChange={
              event =>
                setReason(
                  event.target.value,
                )
            }
          />
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          disabled={busy}
          onClick={
            props.onClose
          }
        >
          Cancel
        </Button>

        <ArtyActionButton
          intent="create"
          loading={busy}
          disabled={
            !assignedUserId
          }
          disabledReason={
            !assignedUserId
              ? 'Select an authorized Arty user.'
              : undefined
          }
          onClick={() =>
            void submit()
          }
        >
          Assign User
        </ArtyActionButton>
      </DialogActions>
    </Dialog>
  )
}

type TaskEndAssignmentDialogProps = {
  open: boolean
  organizationId: string
  item: WorkManagementTaskWorkspaceItem
  assignment: WorkManagementTaskAssignment
  onClose: () => void
  onCompleted: () => void
}

export function TaskEndAssignmentDialog(
  props: TaskEndAssignmentDialogProps,
) {
  const [
    reason,
    setReason,
  ] =
    useState(
      '',
    )

  const [
    busy,
    setBusy,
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

  const submit =
    async () => {
      setBusy(
        true,
      )
      setError(
        null,
      )

      try {
        await endWorkManagementTaskAssignment(
          props.organizationId,
          props.assignment
            .assignmentId,
          {
            expectedWorkItemConcurrencyToken:
              props.item
                .concurrencyToken,
            expectedAssignmentConcurrencyToken:
              props.assignment
                .concurrencyToken,
            reason:
              reason.trim() ||
              null,
          },
        )

        props.onCompleted()
      }
      catch (caught) {
        setError(
          mutationErrorMessage(
            caught,
          ),
        )
      }
      finally {
        setBusy(
          false,
        )
      }
    }

  return (
    <Dialog
      open={props.open}
      onClose={
        busy
          ? undefined
          : props.onClose
      }
      maxWidth="sm"
      fullWidth
      aria-labelledby="end-task-assignment-title"
    >
      <DialogTitle id="end-task-assignment-title">
        End Assignment
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={2}>
          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          <Alert
            severity="info"
            variant="outlined"
          >
            End the active {
              props.assignment
                .assignmentKind
            } assignment for this Task.
          </Alert>

          <TextField
            size="small"
            label="Reason"
            value={reason}
            multiline
            minRows={3}
            slotProps={{
              htmlInput: {
                maxLength:
                  4000,
              },
            }}
            onChange={
              event =>
                setReason(
                  event.target.value,
                )
            }
          />
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          disabled={busy}
          onClick={
            props.onClose
          }
        >
          Cancel
        </Button>

        <ArtyActionButton
          intent="edit"
          loading={busy}
          onClick={() =>
            void submit()
          }
        >
          End Assignment
        </ArtyActionButton>
      </DialogActions>
    </Dialog>
  )
}