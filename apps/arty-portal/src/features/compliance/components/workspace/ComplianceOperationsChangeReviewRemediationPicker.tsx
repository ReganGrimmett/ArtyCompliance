import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Autocomplete,
  Chip,
  MenuItem,
  Stack,
  TextField,
  ToggleButton,
  ToggleButtonGroup,
  Typography,
} from '@mui/material'

import {
  complianceChangeReviewErrorMessage,
  listComplianceChangeReviewRemediationCandidates,
  listComplianceChangeReviewRemediationCreationOptions,
  type ComplianceOperationsRemediationCandidate,
  type ComplianceOperationsRemediationCandidateKind,
  type ComplianceOperationsRemediationCandidatesResponse,
  type ComplianceOperationsRemediationCreationOption,
  type ComplianceOperationsRemediationCreationOptionKind,
} from '../../../../services/api/complianceOperationsChangeReviews'

import type {
  ComplianceRequestScope,
} from '../../security/complianceOperationsAccess'

import type {
  ComplianceChangeReviewCategory,
} from '../../models/complianceOperationsChangeReviewWorkspaceModel'

import type {
  ComplianceOperationsRemediationSelection,
} from './ComplianceOperationsChangeReviewRemediationSelection'

export type {
  ComplianceOperationsRemediationSelection,
} from './ComplianceOperationsChangeReviewRemediationSelection'

type Props =
  Readonly<{
    readScope:
      () =>
        ComplianceRequestScope
        | null
    scopeKey: string
    changeReviewId: string
    categoryKey:
      ComplianceChangeReviewCategory
    value:
      ComplianceOperationsRemediationSelection
      | null
    disabled?: boolean
    onChange:
      (
        value:
          ComplianceOperationsRemediationSelection
          | null,
      ) => void
  }>

type Mode =
  | 'existing'
  | 'create'

type TaskDraft =
  Readonly<{
    title: string
    description: string
    priority:
      | 'Low'
      | 'Normal'
      | 'High'
      | 'Critical'
    ownerUser:
      ComplianceOperationsRemediationCreationOption
      | null
    ownerRole:
      ComplianceOperationsRemediationCreationOption
      | null
    startAt: string
    dueAt: string
  }>

type FindingDraft =
  Readonly<{
    assessment:
      ComplianceOperationsRemediationCreationOption
      | null
    title: string
    statement: string
    severityKey: string
    impact: string
    recommendation: string
  }>

type PoamDraft =
  Readonly<{
    assessment:
      ComplianceOperationsRemediationCreationOption
      | null
    title: string
    deficiency: string
    remediationPlan: string
    responsibleUser:
      ComplianceOperationsRemediationCreationOption
      | null
    responsibleParty: string
    targetCompletionDate: string
  }>

const emptyTaskDraft: TaskDraft = {
  title: '',
  description: '',
  priority: 'Normal',
  ownerUser: null,
  ownerRole: null,
  startAt: '',
  dueAt: '',
}

const emptyFindingDraft: FindingDraft = {
  assessment: null,
  title: '',
  statement: '',
  severityKey: '',
  impact: '',
  recommendation: '',
}

const emptyPoamDraft: PoamDraft = {
  assessment: null,
  title: '',
  deficiency: '',
  remediationPlan: '',
  responsibleUser: null,
  responsibleParty: '',
  targetCompletionDate: '',
}

function optionalText(
  value: string,
) {
  const normalized =
    value.trim()

  return normalized ||
    null
}

function localDateTimeUtc(
  value: string,
) {
  if (!value.trim()) {
    return null
  }

  const milliseconds =
    Date.parse(
      value,
    )

  if (
    Number.isNaN(
      milliseconds,
    )
  ) {
    return null
  }

  return new Date(
    milliseconds,
  ).toISOString()
}

function localDateUtc(
  value: string,
) {
  if (!value.trim()) {
    return null
  }

  const milliseconds =
    Date.parse(
      `${value}T00:00:00`,
    )

  if (
    Number.isNaN(
      milliseconds,
    )
  ) {
    return null
  }

  return new Date(
    milliseconds,
  ).toISOString()
}

function createSelection(
  kind:
    ComplianceOperationsRemediationCandidateKind,
  taskDraft:
    TaskDraft,
  findingDraft:
    FindingDraft,
  poamDraft:
    PoamDraft,
): ComplianceOperationsRemediationSelection {
  switch (kind) {
    case 'Task':
      return {
        mode:
          'create',
        kind:
          'Task',
        task: {
          title:
            taskDraft.title.trim(),
          description:
            optionalText(
              taskDraft.description,
            ),
          priority:
            taskDraft.priority,
          ownerUserId:
            taskDraft
              .ownerUser
              ?.id ??
            null,
          ownerResourceRoleDefinitionId:
            taskDraft
              .ownerRole
              ?.id ??
            null,
          startAtUtc:
            localDateTimeUtc(
              taskDraft.startAt,
            ),
          dueAtUtc:
            localDateTimeUtc(
              taskDraft.dueAt,
            ),
        },
        finding:
          null,
        poam:
          null,
      }

    case 'Finding':
      return {
        mode:
          'create',
        kind:
          'Finding',
        task:
          null,
        finding: {
          assessmentId:
            findingDraft
              .assessment
              ?.id ??
            '',
          title:
            findingDraft.title.trim(),
          statement:
            findingDraft
              .statement
              .trim(),
          findingTypeKey:
            'Gap',
          impact:
            optionalText(
              findingDraft.impact,
            ),
          recommendation:
            optionalText(
              findingDraft.recommendation,
            ),
          severityKey:
            optionalText(
              findingDraft.severityKey,
            ),
        },
        poam:
          null,
      }

    case 'POAM':
      return {
        mode:
          'create',
        kind:
          'POAM',
        task:
          null,
        finding:
          null,
        poam: {
          assessmentId:
            poamDraft
              .assessment
              ?.id ??
            '',
          title:
            poamDraft.title.trim(),
          deficiency:
            poamDraft
              .deficiency
              .trim(),
          remediationPlan:
            poamDraft
              .remediationPlan
              .trim(),
          responsibleUserId:
            poamDraft
              .responsibleUser
              ?.id ??
            null,
          responsibleParty:
            optionalText(
              poamDraft
                .responsibleParty,
            ),
          targetCompletionDateUtc:
            localDateUtc(
              poamDraft
                .targetCompletionDate,
            ),
        },
      }
  }
}

function CreationOptionPicker(
  props: Readonly<{
    readScope:
      () =>
        ComplianceRequestScope
        | null
    scopeKey: string
    changeReviewId: string
    categoryKey:
      ComplianceChangeReviewCategory
    optionKind:
      ComplianceOperationsRemediationCreationOptionKind
    label: string
    placeholder: string
    value:
      ComplianceOperationsRemediationCreationOption
      | null
    required?: boolean
    disabled?: boolean
    onChange:
      (
        value:
          ComplianceOperationsRemediationCreationOption
          | null,
      ) => void
  }>,
) {
  const [
    search,
    setSearch,
  ] =
    useState(
      '',
    )

  const normalizedSearch =
    search.trim()

  const requestKey =
    [
      props.scopeKey,
      props.changeReviewId,
      props.optionKind,
      normalizedSearch,
    ].join(':')

  const [
    responseState,
    setResponseState,
  ] =
    useState<{
      key: string
      items:
        readonly ComplianceOperationsRemediationCreationOption[]
    } | null>(
      null,
    )

  const [
    errorState,
    setErrorState,
  ] =
    useState<{
      key: string
      message: string
    } | null>(
      null,
    )

  useEffect(
    () => {
      const controller =
        new AbortController()

      let active =
        true

      void listComplianceChangeReviewRemediationCreationOptions(
        props.readScope,
        {
          changeReviewId:
            props.changeReviewId,
          categoryKey:
            props.categoryKey,
          optionKind:
            props.optionKind,
          search:
            normalizedSearch,
          take:
            50,
        },
        controller.signal,
      )
        .then(
          response => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setResponseState({
                key:
                  requestKey,
                items:
                  response.items,
              })
              setErrorState(
                null,
              )
            }
          },
        )
        .catch(
          caught => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setErrorState({
                key:
                  requestKey,
                message:
                  complianceChangeReviewErrorMessage(
                    caught,
                  ),
              })
            }
          },
        )

      return () => {
        active =
          false

        controller.abort()
      }
    },
    [
      normalizedSearch,
      props.categoryKey,
      props.changeReviewId,
      props.optionKind,
      props.readScope,
      props.scopeKey,
      requestKey,
    ],
  )

  const options =
    responseState?.key ===
      requestKey
      ? responseState.items
      : []

  const error =
    errorState?.key ===
      requestKey
      ? errorState.message
      : null

  const loading =
    responseState?.key !==
      requestKey &&
    !error

  return (
    <Stack spacing={0.75}>
      <Autocomplete<
        ComplianceOperationsRemediationCreationOption,
        false,
        false,
        false
      >
        fullWidth
        options={
          options
        }
        value={
          props.value
        }
        inputValue={
          search
        }
        loading={
          loading
        }
        disabled={
          props.disabled
        }
        filterOptions={
          values =>
            values
        }
        onInputChange={
          (
            _event,
            value,
            reason,
          ) => {
            if (
              reason ===
                'input' ||
              reason ===
                'clear'
            ) {
              setSearch(
                value.slice(
                  0,
                  200,
                ),
              )
            }
          }
        }
        onChange={
          (
            _event,
            value,
          ) =>
            props.onChange(
              value,
            )
        }
        isOptionEqualToValue={
          (
            option,
            value,
          ) =>
            option.kind ===
              value.kind &&
            option.id ===
              value.id
        }
        getOptionLabel={
          option =>
            option.displayName
        }
        renderOption={
          (
            optionProps,
            option,
          ) => (
            <li
              {...optionProps}
              key={
                `${option.kind}:${option.id}`
              }
            >
              <Stack
                spacing={0.25}
                sx={{
                  minWidth:
                    0,
                }}
              >
                <Typography
                  variant="body2"
                  sx={{
                    fontWeight:
                      700,
                  }}
                >
                  {
                    option
                      .displayName
                  }
                </Typography>

                {option.detail && (
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    {
                      option
                        .detail
                    }
                  </Typography>
                )}
              </Stack>
            </li>
          )
        }
        renderInput={
          params => (
            <TextField
              {...params}
              required={
                props.required
              }
              label={
                props.label
              }
              placeholder={
                props.placeholder
              }
            />
          )
        }
      />

      {error && (
        <Alert
          severity="error"
          variant="outlined"
        >
          {error}
        </Alert>
      )}
    </Stack>
  )
}

function TaskCreationForm(
  props: Readonly<{
    readScope:
      () =>
        ComplianceRequestScope
        | null
    scopeKey: string
    changeReviewId: string
    categoryKey:
      ComplianceChangeReviewCategory
    value: TaskDraft
    disabled?: boolean
    onChange:
      (
        value: TaskDraft,
      ) => void
  }>,
) {
  const startUtc =
    localDateTimeUtc(
      props.value.startAt,
    )

  const dueUtc =
    localDateTimeUtc(
      props.value.dueAt,
    )

  const invalidDateRange =
    Boolean(
      startUtc &&
      dueUtc &&
      Date.parse(
        dueUtc!,
      ) <
        Date.parse(
          startUtc!,
        ),
    )

  return (
    <Stack
      spacing={2}
      aria-label="Create Task remediation"
    >
      <Alert
        severity="info"
        variant="outlined"
      >
        Arty will allocate the canonical Task number automatically.
      </Alert>

      <TextField
        required
        fullWidth
        label="Task title"
        value={
          props.value.title
        }
        disabled={
          props.disabled
        }
        slotProps={{
          htmlInput: {
            maxLength:
              500,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.value,
              title:
                event
                  .target
                  .value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={3}
        label="Description"
        value={
          props.value
            .description
        }
        disabled={
          props.disabled
        }
        slotProps={{
          htmlInput: {
            maxLength:
              8000,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.value,
              description:
                event
                  .target
                  .value,
            })
        }
      />

      <TextField
        select
        fullWidth
        label="Priority"
        value={
          props.value.priority
        }
        disabled={
          props.disabled
        }
        onChange={
          event =>
            props.onChange({
              ...props.value,
              priority:
                event.target.value as
                  TaskDraft['priority'],
            })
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

      <Stack
        direction={{
          xs:
            'column',
          md:
            'row',
        }}
        spacing={2}
      >
        <Stack
          spacing={1}
          sx={{
            flex:
              1,
            minWidth:
              0,
          }}
        >
          <CreationOptionPicker
            readScope={
              props.readScope
            }
            scopeKey={
              props.scopeKey
            }
            changeReviewId={
              props.changeReviewId
            }
            categoryKey={
              props.categoryKey
            }
            optionKind="User"
            label="Owner user"
            placeholder="Search active Arty users"
            value={
              props.value
                .ownerUser
            }
            disabled={
              props.disabled
            }
            onChange={
              value =>
                props.onChange({
                  ...props.value,
                  ownerUser:
                    value,
                })
            }
          />

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Optional. Provider-delegated sessions may select an authorized target or provider member.
          </Typography>
        </Stack>

        <Stack
          spacing={1}
          sx={{
            flex:
              1,
            minWidth:
              0,
          }}
        >
          <CreationOptionPicker
            readScope={
              props.readScope
            }
            scopeKey={
              props.scopeKey
            }
            changeReviewId={
              props.changeReviewId
            }
            categoryKey={
              props.categoryKey
            }
            optionKind="ResourceRole"
            label="Owner resource role"
            placeholder="Search active resource roles"
            value={
              props.value
                .ownerRole
            }
            disabled={
              props.disabled
            }
            onChange={
              value =>
                props.onChange({
                  ...props.value,
                  ownerRole:
                    value,
                })
            }
          />

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Optional canonical Work Management resource role.
          </Typography>
        </Stack>
      </Stack>

      <Stack
        direction={{
          xs:
            'column',
          md:
            'row',
        }}
        spacing={2}
      >
        <TextField
          fullWidth
          type="datetime-local"
          label="Start"
          value={
            props.value.startAt
          }
          disabled={
            props.disabled
          }
          slotProps={{
            inputLabel: {
              shrink:
                true,
            },
          }}
          onChange={
            event =>
              props.onChange({
                ...props.value,
                startAt:
                  event
                    .target
                    .value,
              })
          }
        />

        <TextField
          fullWidth
          type="datetime-local"
          label="Due"
          value={
            props.value.dueAt
          }
          disabled={
            props.disabled
          }
          error={
            invalidDateRange
          }
          helperText={
            invalidDateRange
              ? 'Due date must not be earlier than the start date.'
              : undefined
          }
          slotProps={{
            inputLabel: {
              shrink:
                true,
            },
          }}
          onChange={
            event =>
              props.onChange({
                ...props.value,
                dueAt:
                  event
                    .target
                    .value,
              })
          }
        />
      </Stack>
    </Stack>
  )
}

function FindingCreationForm(
  props: Readonly<{
    readScope:
      () =>
        ComplianceRequestScope
        | null
    scopeKey: string
    changeReviewId: string
    categoryKey:
      ComplianceChangeReviewCategory
    value: FindingDraft
    disabled?: boolean
    onChange:
      (
        value: FindingDraft,
      ) => void
  }>,
) {
  return (
    <Stack
      spacing={2}
      aria-label="Create Finding remediation"
    >
      <Alert
        severity="info"
        variant="outlined"
      >
        Arty will allocate the canonical Finding reference automatically. Gap is the current platform default finding type.
      </Alert>

      <CreationOptionPicker
        readScope={
          props.readScope
        }
        scopeKey={
          props.scopeKey
        }
        changeReviewId={
          props.changeReviewId
        }
        categoryKey={
          props.categoryKey
        }
        optionKind="Assessment"
        label="Assessment"
        placeholder="Search mutable Assessments"
        value={
          props.value
            .assessment
        }
        required
        disabled={
          props.disabled
        }
        onChange={
          value =>
            props.onChange({
              ...props.value,
              assessment:
                value,
            })
        }
      />

      <Stack
        direction={{
          xs:
            'column',
          md:
            'row',
        }}
        spacing={2}
      >
        <TextField
          fullWidth
          required
          label="Finding title"
          value={
            props.value.title
          }
          disabled={
            props.disabled
          }
          onChange={
            event =>
              props.onChange({
                ...props.value,
                title:
                  event
                    .target
                    .value,
              })
          }
        />

        <TextField
          fullWidth
          label="Finding type"
          value="Gap"
          disabled
          helperText="Additional finding types remain configuration-driven."
        />
      </Stack>

      <TextField
        fullWidth
        required
        multiline
        minRows={3}
        label="Finding statement"
        value={
          props.value
            .statement
        }
        disabled={
          props.disabled
        }
        onChange={
          event =>
            props.onChange({
              ...props.value,
              statement:
                event
                  .target
                  .value,
            })
        }
      />

      <TextField
        fullWidth
        label="Severity key"
        value={
          props.value
            .severityKey
        }
        disabled={
          props.disabled
        }
        helperText="Optional configurable classification key; Arty does not impose a universal severity taxonomy."
        onChange={
          event =>
            props.onChange({
              ...props.value,
              severityKey:
                event
                  .target
                  .value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={2}
        label="Impact"
        value={
          props.value.impact
        }
        disabled={
          props.disabled
        }
        onChange={
          event =>
            props.onChange({
              ...props.value,
              impact:
                event
                  .target
                  .value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={2}
        label="Recommendation"
        value={
          props.value
            .recommendation
        }
        disabled={
          props.disabled
        }
        onChange={
          event =>
            props.onChange({
              ...props.value,
              recommendation:
                event
                  .target
                  .value,
            })
        }
      />
    </Stack>
  )
}

function PoamCreationForm(
  props: Readonly<{
    readScope:
      () =>
        ComplianceRequestScope
        | null
    scopeKey: string
    changeReviewId: string
    categoryKey:
      ComplianceChangeReviewCategory
    value: PoamDraft
    disabled?: boolean
    onChange:
      (
        value: PoamDraft,
      ) => void
  }>,
) {
  return (
    <Stack
      spacing={2}
      aria-label="Create POA&M remediation"
    >
      <Alert
        severity="info"
        variant="outlined"
      >
        Arty creates the canonical remediation POA&amp;M plan and item atomically, then links the Change Review to the POA&amp;M item.
      </Alert>

      <CreationOptionPicker
        readScope={
          props.readScope
        }
        scopeKey={
          props.scopeKey
        }
        changeReviewId={
          props.changeReviewId
        }
        categoryKey={
          props.categoryKey
        }
        optionKind="Assessment"
        label="Assessment"
        placeholder="Search mutable Assessments"
        value={
          props.value
            .assessment
        }
        required
        disabled={
          props.disabled
        }
        onChange={
          value =>
            props.onChange({
              ...props.value,
              assessment:
                value,
            })
        }
      />

      <TextField
        fullWidth
        required
        label="POA&M title"
        value={
          props.value.title
        }
        disabled={
          props.disabled
        }
        onChange={
          event =>
            props.onChange({
              ...props.value,
              title:
                event
                  .target
                  .value,
            })
        }
      />

      <TextField
        fullWidth
        required
        multiline
        minRows={3}
        label="Deficiency"
        value={
          props.value
            .deficiency
        }
        disabled={
          props.disabled
        }
        onChange={
          event =>
            props.onChange({
              ...props.value,
              deficiency:
                event
                  .target
                  .value,
            })
        }
      />

      <TextField
        fullWidth
        required
        multiline
        minRows={3}
        label="Remediation plan"
        value={
          props.value
            .remediationPlan
        }
        disabled={
          props.disabled
        }
        onChange={
          event =>
            props.onChange({
              ...props.value,
              remediationPlan:
                event
                  .target
                  .value,
            })
        }
      />

      <Stack
        direction={{
          xs:
            'column',
          md:
            'row',
        }}
        spacing={2}
      >
        <Stack
          spacing={1}
          sx={{
            flex:
              1,
            minWidth:
              0,
          }}
        >
          <CreationOptionPicker
            readScope={
              props.readScope
            }
            scopeKey={
              props.scopeKey
            }
            changeReviewId={
              props.changeReviewId
            }
            categoryKey={
              props.categoryKey
            }
            optionKind="User"
            label="Responsible user"
            placeholder="Search active Arty users"
            value={
              props.value
                .responsibleUser
            }
            disabled={
              props.disabled
            }
            onChange={
              value =>
                props.onChange({
                  ...props.value,
                  responsibleUser:
                    value,
                })
            }
          />

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Optional governed Arty user assignment.
          </Typography>
        </Stack>

        <TextField
          fullWidth
          label="Responsible party"
          value={
            props.value
              .responsibleParty
          }
          disabled={
            props.disabled
          }
          helperText="Optional team, vendor, or accountable party description."
          onChange={
            event =>
              props.onChange({
                ...props.value,
                responsibleParty:
                  event
                    .target
                    .value,
              })
          }
        />
      </Stack>

      <TextField
        fullWidth
        type="date"
        label="Target completion"
        value={
          props.value
            .targetCompletionDate
        }
        disabled={
          props.disabled
        }
        slotProps={{
          inputLabel: {
            shrink:
              true,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.value,
              targetCompletionDate:
                event
                  .target
                  .value,
            })
        }
      />
    </Stack>
  )
}

export default function
  ComplianceOperationsChangeReviewRemediationPicker(
    props: Props,
  ) {
  const [
    mode,
    setMode,
  ] =
    useState<Mode>(
      'existing',
    )

  const [
    search,
    setSearch,
  ] =
    useState(
      '',
    )

  const [
    createKind,
    setCreateKind,
  ] =
    useState<
      ComplianceOperationsRemediationCandidateKind
      | null
    >(
      null,
    )

  const [
    taskDraft,
    setTaskDraft,
  ] =
    useState<TaskDraft>(
      emptyTaskDraft,
    )

  const [
    findingDraft,
    setFindingDraft,
  ] =
    useState<FindingDraft>(
      emptyFindingDraft,
    )

  const [
    poamDraft,
    setPoamDraft,
  ] =
    useState<PoamDraft>(
      emptyPoamDraft,
    )

  const normalizedSearch =
    search.trim()

  const requestKey =
    `${props.scopeKey}:${props.changeReviewId}:${normalizedSearch}`

  const [
    responseState,
    setResponseState,
  ] =
    useState<{
      key: string
      value:
        ComplianceOperationsRemediationCandidatesResponse
    } | null>(
      null,
    )

  const [
    errorState,
    setErrorState,
  ] =
    useState<{
      key: string
      message: string
    } | null>(
      null,
    )


  useEffect(
    () => {
      const controller =
        new AbortController()

      let active =
        true

      void listComplianceChangeReviewRemediationCandidates(
        props.readScope,
        {
          changeReviewId:
            props.changeReviewId,
          categoryKey:
            props.categoryKey,
          search:
            normalizedSearch,
          take:
            50,
        },
        controller.signal,
      )
        .then(
          value => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setResponseState({
                key:
                  requestKey,
                value,
              })
              setErrorState(
                null,
              )
            }
          },
        )
        .catch(
          caught => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setErrorState({
                key:
                  requestKey,
                message:
                  complianceChangeReviewErrorMessage(
                    caught,
                  ),
              })
            }
          },
        )

      return () => {
        active =
          false

        controller.abort()
      }
    },
    [
      normalizedSearch,
      props.categoryKey,
      props.changeReviewId,
      props.readScope,
      requestKey,
    ],
  )

  const response =
    responseState?.key ===
      requestKey
      ? responseState.value
      : null

  const error =
    errorState?.key ===
      requestKey
      ? errorState.message
      : null

  const loading =
    !response &&
    !error

  const options =
    useMemo(
      () =>
        response?.items ??
        [],
      [
        response,
      ],
    )

  const existingValue =
    props.value?.mode ===
      'existing'
      ? props.value
      : null

  const selectedOption =
    useMemo(
      () =>
        options.find(
          item =>
            item.kind ===
              existingValue
                ?.kind &&
            item.id ===
              existingValue
                ?.id,
        ) ??
        null,
      [
        existingValue,
        options,
      ],
    )



  const creatableKinds =
    response
      ?.creatableKinds ??
    []

  const effectiveCreateKind =
    (
      createKind &&
      creatableKinds.includes(
        createKind,
      )
    )
      ? createKind
      : (
          creatableKinds[0] ??
          null
        )

  const updateTaskDraft =
    (
      value:
        TaskDraft,
    ) => {
      setTaskDraft(
        value,
      )

      if (
        mode ===
          'create' &&
        effectiveCreateKind ===
          'Task'
      ) {
        props.onChange(
          createSelection(
            'Task',
            value,
            findingDraft,
            poamDraft,
          ),
        )
      }
    }

  const updateFindingDraft =
    (
      value:
        FindingDraft,
    ) => {
      setFindingDraft(
        value,
      )

      if (
        mode ===
          'create' &&
        effectiveCreateKind ===
          'Finding'
      ) {
        props.onChange(
          createSelection(
            'Finding',
            taskDraft,
            value,
            poamDraft,
          ),
        )
      }
    }

  const updatePoamDraft =
    (
      value:
        PoamDraft,
    ) => {
      setPoamDraft(
        value,
      )

      if (
        mode ===
          'create' &&
        effectiveCreateKind ===
          'POAM'
      ) {
        props.onChange(
          createSelection(
            'POAM',
            taskDraft,
            findingDraft,
            value,
          ),
        )
      }
    }

  return (
    <Stack
      spacing={2}
      aria-label="Remediation workflow"
    >
      <Stack spacing={0.75}>
        <Typography
          variant="subtitle2"
          sx={{
            fontWeight:
              800,
          }}
        >
          Remediation
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Link an existing canonical remediation record or create a new governed remediation record as part of the decline transaction.
        </Typography>
      </Stack>

      <ToggleButtonGroup
        exclusive
        fullWidth
        size="small"
        value={
          mode
        }
        disabled={
          props.disabled
        }
        aria-label="Remediation workflow mode"
        onChange={
          (
            _event,
            value:
              Mode
              | null,
          ) => {
            if (!value) {
              return
            }

            setMode(
              value,
            )

            if (
              value ===
                'existing'
            ) {
              props.onChange(
                null,
              )
              return
            }

            const kind =
              effectiveCreateKind

            if (!kind) {
              props.onChange(
                null,
              )
              return
            }

            setCreateKind(
              kind,
            )

            props.onChange(
              createSelection(
                kind,
                taskDraft,
                findingDraft,
                poamDraft,
              ),
            )
          }
        }
      >
        <ToggleButton
          value="existing"
        >
          Link existing
        </ToggleButton>

        <ToggleButton
          value="create"
          disabled={
            props.disabled ||
            creatableKinds.length ===
              0
          }
        >
          Create new
        </ToggleButton>
      </ToggleButtonGroup>

      {error && (
        <Alert
          severity="error"
          variant="outlined"
        >
          {error}
        </Alert>
      )}

      {mode ===
        'existing' && (
        <Stack
          spacing={1.5}
          aria-label="Link existing remediation"
        >
          {response &&
            response
              .availableKinds
              .length ===
              0 && (
            <Alert
              severity="warning"
              variant="outlined"
            >
              No existing remediation domains are visible under your current Task, Finding, and POA&amp;M permissions.
            </Alert>
          )}

          {response &&
            response
              .availableKinds
              .length >
              0 && (
            <Stack
              direction="row"
              spacing={1}
              useFlexGap
              sx={{
                flexWrap:
                  'wrap',
              }}
            >
              {response.availableKinds.map(
                kind => (
                  <Chip
                    key={
                      kind
                    }
                    size="small"
                    label={
                      kind ===
                        'POAM'
                        ? 'POA&M'
                        : kind
                    }
                    variant="outlined"
                  />
                ),
              )}
            </Stack>
          )}

          <Autocomplete<
            ComplianceOperationsRemediationCandidate,
            false,
            false,
            false
          >
            fullWidth
            options={
              options
            }
            value={
              selectedOption
            }
            loading={
              loading
            }
            disabled={
              props.disabled
            }
            inputValue={
              search
            }
            filterOptions={
              values =>
                values
            }
            onInputChange={
              (
                _event,
                value,
                reason,
              ) => {
                if (
                  reason ===
                    'input' ||
                  reason ===
                    'clear'
                ) {
                  setSearch(
                    value.slice(
                      0,
                      200,
                    ),
                  )
                }
              }
            }
            onChange={
              (
                _event,
                value,
              ) =>
                props.onChange(
                  value
                    ? {
                        mode:
                          'existing',
                        kind:
                          value.kind,
                        id:
                          value.id,
                      }
                    : null,
                )
            }
            isOptionEqualToValue={
              (
                option,
                value,
              ) =>
                option.kind ===
                  value.kind &&
                option.id ===
                  value.id
            }
            getOptionLabel={
              option =>
                `${option.reference} - ${option.title}`
            }
            groupBy={
              option =>
                option.kind
            }
            renderOption={
              (
                optionProps,
                option,
              ) => (
                <li
                  {...optionProps}
                  key={
                    `${option.kind}:${option.id}`
                  }
                >
                  <Stack
                    spacing={0.25}
                    sx={{
                      minWidth:
                        0,
                    }}
                  >
                    <Typography
                      variant="body2"
                      sx={{
                        fontWeight:
                          700,
                      }}
                    >
                      {option.reference} - {option.title}
                    </Typography>

                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      {option.kind} - {option.status}
                    </Typography>
                  </Stack>
                </li>
              )
            }
            renderInput={
              params => (
                <TextField
                  {...params}
                  label="Search existing remediation"
                  placeholder="Task, Finding, or POA&M"
                  helperText="Only open, non-archived records visible under your current permissions are returned."
                />
              )
            }
          />

          {existingValue &&
            !selectedOption && (
            <Alert
              severity="info"
              variant="outlined"
            >
              The selected remediation is retained but is outside the current search result. Clear the search to reload it or select a replacement.
            </Alert>
          )}
        </Stack>
      )}

      {mode ===
        'create' && (
        <Stack
          spacing={2}
          aria-label="Create new remediation"
        >
          {creatableKinds.length ===
            0 ? (
            <Alert
              severity="warning"
              variant="outlined"
            >
              Your current effective permissions do not authorize creation of a Task, Finding, or POA&amp;M remediation.
            </Alert>
            ) : (
            <>
              <Stack
                spacing={0.75}
              >
                <Typography
                  variant="subtitle2"
                  sx={{
                    fontWeight:
                      700,
                  }}
                >
                  Create
                </Typography>

                <ToggleButtonGroup
                  exclusive
                  size="small"
                  value={
                    effectiveCreateKind
                  }
                  disabled={
                    props.disabled
                  }
                  aria-label="New remediation type"
                  sx={{
                    alignSelf: {
                      xs:
                        'stretch',
                      sm:
                        'flex-start',
                    },
                    '& .MuiToggleButton-root': {
                      px:
                        2,
                    },
                  }}
                  onChange={
                    (
                      _event,
                      value:
                        ComplianceOperationsRemediationCandidateKind
                        | null,
                    ) => {
                      if (!value) {
                        return
                      }

                      setCreateKind(
                        value,
                      )

                      props.onChange(
                        createSelection(
                          value,
                          taskDraft,
                          findingDraft,
                          poamDraft,
                        ),
                      )
                    }
                  }
                >
                  {creatableKinds.map(
                    kind => (
                      <ToggleButton
                        key={
                          kind
                        }
                        value={
                          kind
                        }
                      >
                        {
                          kind ===
                            'POAM'
                            ? 'POA&M'
                            : kind
                        }
                      </ToggleButton>
                    ),
                  )}
                </ToggleButtonGroup>
              </Stack>

              {effectiveCreateKind ===
                'Task' && (
                <TaskCreationForm
                  readScope={
                    props.readScope
                  }
                  scopeKey={
                    props.scopeKey
                  }
                  changeReviewId={
                    props.changeReviewId
                  }
                  categoryKey={
                    props.categoryKey
                  }
                  value={
                    taskDraft
                  }
                  disabled={
                    props.disabled
                  }
                  onChange={
                    updateTaskDraft
                  }
                />
              )}

              {effectiveCreateKind ===
                'Finding' && (
                <FindingCreationForm
                  readScope={
                    props.readScope
                  }
                  scopeKey={
                    props.scopeKey
                  }
                  changeReviewId={
                    props.changeReviewId
                  }
                  categoryKey={
                    props.categoryKey
                  }
                  value={
                    findingDraft
                  }
                  disabled={
                    props.disabled
                  }
                  onChange={
                    updateFindingDraft
                  }
                />
              )}

              {effectiveCreateKind ===
                'POAM' && (
                <PoamCreationForm
                  readScope={
                    props.readScope
                  }
                  scopeKey={
                    props.scopeKey
                  }
                  changeReviewId={
                    props.changeReviewId
                  }
                  categoryKey={
                    props.categoryKey
                  }
                  value={
                    poamDraft
                  }
                  disabled={
                    props.disabled
                  }
                  onChange={
                    updatePoamDraft
                  }
                />
              )}
            </>
          )}
        </Stack>
      )}
    </Stack>
  )
}