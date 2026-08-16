import AssessmentApplicabilityPanel from './AssessmentApplicabilityPanel'
import { assessmentEvidencePath } from '../evidence/evidenceModel'

import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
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
  LinearProgress,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import ArrowBackRoundedIcon from '@mui/icons-material/ArrowBackRounded'
import Inventory2RoundedIcon from '@mui/icons-material/Inventory2Rounded'
import SaveRoundedIcon from '@mui/icons-material/SaveRounded'
import FactCheckRoundedIcon from '@mui/icons-material/FactCheckRounded'
import AssignmentTurnedInRoundedIcon from '@mui/icons-material/AssignmentTurnedInRounded'

import {
  useNavigate,
  useParams,
} from 'react-router-dom'

import {
  getAssessment,
  type AssessmentDetail,
} from '../../services/api/assessments'

import {
  getAssessmentExecution,
  updateAssessmentDetermination,
  updateAssessmentNarrative,
  type AssessmentExecutionNode,
  type AssessmentExecutionWorkspace,
} from '../../services/api/assessmentExecution'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

function errorMessage(
  caught: unknown,
) {
  if (
    typeof caught === 'object' &&
    caught !== null &&
    'response' in caught
  ) {
    const response =
      (
        caught as {
          response?: {
            status?: number
            data?: {
              error?: string
              detail?: string
              title?: string
            }
          }
        }
      ).response

    if (response?.status === 409) {
      return (
        response.data?.error ??
        response.data?.detail ??
        'This assessment changed while you were editing it. Reload and try again.'
      )
    }

    return (
      response?.data?.error ??
      response?.data?.detail ??
      response?.data?.title ??
      'The assessment operation failed.'
    )
  }

  return caught instanceof Error
    ? caught.message
    : 'The assessment operation failed.'
}

function determinationLabel(
  value: string,
) {
  switch (value) {
    case 'Met':
      return 'MET'

    case 'NotMet':
      return 'NOT MET'

    case 'NotApplicable':
      return 'N/A'

    case 'NeedsEvidence':
      return 'Needs evidence'

    default:
      return value
  }
}

function depthFor(
  node: AssessmentExecutionNode,
  nodes:
    readonly AssessmentExecutionNode[],
) {
  const byId =
    new Map(
      nodes.map(
        item => [
          item.assessmentFrameworkNodeId,
          item,
        ],
      ),
    )

  let depth = 0
  let parentId =
    node.parentAssessmentNodeId

  while (
    parentId &&
    depth < 12
  ) {
    const parent =
      byId.get(parentId)

    if (!parent) {
      break
    }

    depth++
    parentId =
      parent.parentAssessmentNodeId
  }

  return depth
}

export default function AssessmentWorkspacePage() {
  const navigate =
    useNavigate()

  const {
    assessmentId = '',
  } =
    useParams<{
      assessmentId: string
    }>()

  const {
    context,
  } =
    useArtySession()

  const organizationId =
    context?.targetOrganizationId ?? ''

  const canViewExecution =
    hasPermission(
      context?.permissions,
      artyPermissions
        .assessmentExecutionView,
    )

  const canEditExecution =
    hasPermission(
      context?.permissions,
      artyPermissions
        .assessmentExecutionEdit,
    )

  const canDetermine =
    hasPermission(
      context?.permissions,
      artyPermissions
        .assessmentExecutionDetermine,
    )

  const [
    assessment,
    setAssessment,
  ] =
    useState<AssessmentDetail | null>(
      null,
    )

  const [
    execution,
    setExecution,
  ] =
    useState<
      AssessmentExecutionWorkspace | null
    >(null)

  const [
    selectedNodeId,
    setSelectedNodeId,
  ] =
    useState<string | null>(null)


  const selectedNodeIdRef =
    useRef<string | null>(null)
  const [loading, setLoading] =
    useState(true)

  const [busy, setBusy] =
    useState(false)

  const [error, setError] =
    useState<string | null>(null)

  const [notice, setNotice] =
    useState<string | null>(null)

  const [
    implementationStatement,
    setImplementationStatement,
  ] =
    useState('')

  const [
    assessmentNotes,
    setAssessmentNotes,
  ] =
    useState('')

  const [
    evaluationState,
    setEvaluationState,
  ] =
    useState('NeedsEvidence')

  const [
    responsibilityType,
    setResponsibilityType,
  ] =
    useState('Customer')

  const [
    inheritedFromOrganizationId,
    setInheritedFromOrganizationId,
  ] =
    useState('')

  const [
    sharedResponsibilityNotes,
    setSharedResponsibilityNotes,
  ] =
    useState('')

  const [
    determinationRationale,
    setDeterminationRationale,
  ] =
    useState('')

  const selectExecutionNode =
    useCallback(
      (
        node:
          AssessmentExecutionWorkspace[
            'nodes'
          ][number] | null,
      ) => {
        const nodeId =
          node
            ?.assessmentFrameworkNodeId ??
          null

        selectedNodeIdRef.current =
          nodeId

        setSelectedNodeId(
          nodeId,
        )

        if (!node) {
          return
        }

        setImplementationStatement(
          node.implementationStatement ??
            '',
        )

        setAssessmentNotes(
          node.assessmentNotes ?? '',
        )

        setEvaluationState(
          node.evaluationState,
        )

        setResponsibilityType(
          node.responsibilityType,
        )

        setInheritedFromOrganizationId(
          node
            .inheritedFromOrganizationId ??
            '',
        )

        setSharedResponsibilityNotes(
          node
            .sharedResponsibilityNotes ??
            '',
        )

        setDeterminationRationale(
          node
            .determinationRationale ??
            '',
        )
      },
      [],
    )
  const load =
    useCallback(
      async (
        preferredNodeId?: string,
      ) => {
        await Promise.resolve()

        if (
          !organizationId ||
          !assessmentId
        ) {
          setLoading(false)
          return
        }

        setLoading(true)
        setError(null)

        try {
          const detail =
            await getAssessment(
              organizationId,
              assessmentId,
            )

          setAssessment(detail)

          if (!canViewExecution) {
            setExecution(null)
            selectExecutionNode(null)
            return
          }

          const workspace =
            await getAssessmentExecution(
              organizationId,
              assessmentId,
            )

          setExecution(workspace)

          const preferred =
            workspace.nodes.find(
              item =>
                item.assessmentFrameworkNodeId ===
                preferredNodeId,
            )

          const current =
            workspace.nodes.find(
              item =>
                item.assessmentFrameworkNodeId ===
              selectedNodeIdRef.current,
            )

          const initial =
            preferred ??
            current ??
            workspace.nodes.find(
              item =>
                item.isAssessable,
            ) ??
            workspace.nodes[0]

          selectExecutionNode(
            initial ?? null,
          )
        } catch (caught) {
          setError(
            errorMessage(caught),
          )
        } finally {
          setLoading(false)
        }
      },
      [
        assessmentId,
        canViewExecution,
        organizationId,
        selectExecutionNode,
      ],
    )

  useEffect(() => {
    const timer =
      window.setTimeout(
        () => {
          void load()
        },
        0,
      )

    return () =>
      window.clearTimeout(timer)
  }, [
    load,
  ])

  const selectedNode =
    useMemo(
      () =>
        execution?.nodes.find(
          node =>
            node.assessmentFrameworkNodeId ===
            selectedNodeId,
        ) ?? null,
      [
        execution,
        selectedNodeId,
      ],
    )

  async function saveNarrative() {
    if (
      !execution ||
      !selectedNode ||
      !canEditExecution ||
      execution.isFinalized
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await updateAssessmentNarrative(
        organizationId,
        assessmentId,
        selectedNode
          .assessmentFrameworkNodeId,
        {
          expectedAssessmentConcurrencyToken:
            execution
              .assessmentConcurrencyToken,

          expectedExecutionConcurrencyToken:
            selectedNode
              .executionConcurrencyToken,

          implementationStatement:
            implementationStatement.trim() ||
            null,

          assessmentNotes:
            assessmentNotes.trim() ||
            null,
        },
      )

      setNotice(
        'Implementation narrative saved.',
      )

      await load(
        selectedNode
          .assessmentFrameworkNodeId,
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function saveDetermination() {
    if (
      !execution ||
      !selectedNode ||
      !canDetermine ||
      !selectedNode.isAssessable ||
      execution.isFinalized
    ) {
      return
    }

    if (
      responsibilityType ===
        'Inherited' &&
      !inheritedFromOrganizationId
        .trim()
    ) {
      setError(
        'Inherited responsibility requires a source organization ID.',
      )
      return
    }

    if (
      responsibilityType ===
        'Shared' &&
      !sharedResponsibilityNotes
        .trim()
    ) {
      setError(
        'Shared responsibility requires responsibility notes.',
      )
      return
    }

    setBusy(true)
    setError(null)

    try {
      await updateAssessmentDetermination(
        organizationId,
        assessmentId,
        selectedNode
          .assessmentFrameworkNodeId,
        {
          expectedAssessmentConcurrencyToken:
            execution
              .assessmentConcurrencyToken,

          expectedExecutionConcurrencyToken:
            selectedNode
              .executionConcurrencyToken,

          evaluationState,

          responsibilityType,

          inheritedFromOrganizationId:
            responsibilityType ===
              'Inherited'
              ? inheritedFromOrganizationId
                  .trim()
              : null,

          sharedResponsibilityNotes:
            responsibilityType ===
              'Shared'
              ? sharedResponsibilityNotes
                  .trim()
              : null,

          determinationRationale:
            determinationRationale
              .trim() || null,
        },
      )

      setNotice(
        'Determination saved.',
      )

      await load(
        selectedNode
          .assessmentFrameworkNodeId,
      )
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  if (loading) {
    return (
      <Box
        sx={{
          minHeight: 420,
          display: 'grid',
          placeItems: 'center',
        }}
      >
        <CircularProgress />
      </Box>
    )
  }

  if (!assessment) {
    return (
      <Alert severity="error">
        Assessment could not be loaded.
      </Alert>
    )
  }

  return (
    <Stack spacing={3}>
      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={2}
        sx={{
          justifyContent:
            'space-between',
        }}
      >
        <Box>
          <Button
            startIcon={
              <ArrowBackRoundedIcon />
            }
            onClick={() =>
              navigate('/assessments')
            }
            sx={{ mb: 1 }}
          >
            Assessments
          </Button>

          <Typography variant="h4">
            {assessment.name}
          </Typography>

          <Stack
            direction="row"
            spacing={0.8}
            sx={{
              mt: 1.2,
              flexWrap: 'wrap',
            }}
          >
            <Chip
              size="small"
              label={
                assessment.framework
              }
            />

            {assessment.level && (
              <Chip
                size="small"
                variant="outlined"
                label={`Level ${assessment.level}`}
              />
            )}

            <Chip
              size="small"
              variant="outlined"
              label={
                assessment.status
              }
            />

            {assessment.isFinalized && (
              <Chip
                size="small"
                color="success"
                label="Finalized"
              />
            )}
          </Stack>
        </Box>

        <Button
          variant="outlined"
          startIcon={
            <Inventory2RoundedIcon />
          }
          onClick={() =>
            navigate(
              assessmentEvidencePath(assessment.id),
            )
          }
          sx={{
            alignSelf: {
              xs: 'stretch',
              md: 'flex-start',
            },
          }}
        >
          Evidence & artifacts
        </Button>
      </Stack>

      {error && (
        <Alert
          severity="error"
          onClose={() =>
            setError(null)
          }
        >
          {error}
        </Alert>
      )}

      {notice && (
        <Alert
          severity="success"
          onClose={() =>
            setNotice(null)
          }
        >
          {notice}
        </Alert>
      )}

      {!canViewExecution && (
        <Alert severity="info">
          You can view the assessment
          record, but your current
          workspace does not grant
          assessment execution access.
        </Alert>
      )}

      {execution && (
        <>
          <AssessmentApplicabilityPanel
            organizationId={
              organizationId
            }
            assessmentId={
              assessmentId
            }
            assessmentConcurrencyToken={
              execution
                .assessmentConcurrencyToken
            }
            isFinalized={
              execution.isFinalized
            }
            selectedNode={
              selectedNode
            }
            onChanged={
              async preferredNodeId => {
                await load(
                  preferredNodeId ??
                    undefined,
                )
              }
            }
          />

          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: {
                xs: '1fr 1fr',
                lg:
                  'repeat(4, minmax(0, 1fr))',
              },
              gap: 2,
            }}
          >
            <Card>
              <CardContent>
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Progress
                </Typography>

                <Typography
                  variant="h4"
                  sx={{ mt: 1 }}
                >
                  {execution
                    .progressPercent
                    .toFixed(0)}
                  %
                </Typography>

                <LinearProgress
                  variant="determinate"
                  value={
                    execution
                      .progressPercent
                  }
                  sx={{
                    mt: 1.5,
                    height: 8,
                    borderRadius: 4,
                  }}
                />
              </CardContent>
            </Card>

            <Card>
              <CardContent>
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Operational readiness
                </Typography>

                <Typography
                  variant="h4"
                  sx={{ mt: 1 }}
                >
                  {execution
                    .readinessPercent ===
                  null
                    ? '—'
                    : `${execution.readinessPercent.toFixed(0)}%`}
                </Typography>
              </CardContent>
            </Card>

            <Card>
              <CardContent>
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Score
                </Typography>

                <Typography
                  variant="h4"
                  sx={{ mt: 1 }}
                >
                  {execution.currentScore ??
                    '—'}
                </Typography>

                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  Maximum:{' '}
                  {execution.maximumScore ??
                    'N/A'}
                </Typography>
              </CardContent>
            </Card>

            <Card>
              <CardContent>
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Requirements
                </Typography>

                <Typography
                  variant="h4"
                  sx={{ mt: 1 }}
                >
                  {
                    execution.nodes.filter(
                      node =>
                        node.canonicalType ===
                        'Requirement',
                    ).length
                  }
                </Typography>
              </CardContent>
            </Card>
          </Box>

          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: {
                xs: '1fr',
                lg:
                  'minmax(300px, 0.75fr) minmax(0, 1.65fr)',
              },
              gap: 2.5,
              alignItems: 'start',
            }}
          >
            <Card>
              <CardContent
                sx={{ p: 2 }}
              >
                <Typography
                  variant="h6"
                  sx={{
                    px: 0.5,
                    mb: 1.5,
                  }}
                >
                  Framework hierarchy
                </Typography>

                <Stack spacing={0.7}>
                  {execution.nodes
                    .slice()
                    .sort(
                      (a, b) =>
                        a.sortOrder -
                          b.sortOrder ||
                        a.code.localeCompare(
                          b.code,
                        ),
                    )
                    .map(node => {
                      const selected =
                        node
                          .assessmentFrameworkNodeId ===
                        selectedNodeId

                      const depth =
                        depthFor(
                          node,
                          execution.nodes,
                        )

                      return (
                        <Paper
                          key={
                            node
                              .assessmentFrameworkNodeId
                          }
                          variant="outlined"
                          onClick={() =>
          selectExecutionNode(
            node,
          )
        }
                          sx={{
                            p: 1.35,
                            pl:
                              1.35 +
                              depth * 1.8,
                            cursor:
                              'pointer',
                            borderColor:
                              selected
                                ? 'primary.main'
                                : 'divider',
                            bgcolor:
                              selected
                                ? 'action.selected'
                                : 'transparent',
                          }}
                        >
                          <Stack
                            direction="row"
                            spacing={1}
                            sx={{
                              justifyContent:
                                'space-between',
                              alignItems:
                                'center',
                            }}
                          >
                            <Box
                              sx={{
                                minWidth: 0,
                              }}
                            >
                              <Typography
                                variant="body2"
                                noWrap
                                sx={{
                                  fontWeight:
                                    selected
                                      ? 750
                                      : 600,
                                }}
                              >
                                {node.code
                                  ? `${node.code} — ${node.title}`
                                  : node.title}
                              </Typography>

                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {node.displayType}
                              </Typography>
                            </Box>

                            {node.isAssessable && (
                              <Chip
                                size="small"
                                label={determinationLabel(
                                  node.evaluationState,
                                )}
                              />
                            )}
                          </Stack>
                        </Paper>
                      )
                    })}
                </Stack>
              </CardContent>
            </Card>

            {selectedNode && (
              <Stack spacing={2.5}>
                <Card>
                  <CardContent
                    sx={{ p: 3 }}
                  >
                    <Stack
                      direction={{
                        xs: 'column',
                        sm: 'row',
                      }}
                      spacing={1}
                      sx={{
                        justifyContent:
                          'space-between',
                      }}
                    >
                      <Box>
                        <Typography
                          variant="overline"
                          color="text.secondary"
                        >
                          {
                            selectedNode
                              .displayType
                          }
                        </Typography>

                        <Typography variant="h5">
                          {selectedNode.code
                            ? `${selectedNode.code} — ${selectedNode.title}`
                            : selectedNode.title}
                        </Typography>
                      </Box>

                      <Chip
                        label={
                          selectedNode
                            .workflowState
                        }
                      />
                    </Stack>

                    <Divider sx={{ my: 2.5 }} />

                    <Box
                      sx={{
                        display: 'grid',
                        gridTemplateColumns: {
                          xs: 'repeat(2, 1fr)',
                          xl:
                            'repeat(4, minmax(0, 1fr))',
                        },
                        gap: 1.5,
                      }}
                    >
                      <Paper
                        variant="outlined"
                        sx={{ p: 1.5 }}
                      >
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Evidence
                        </Typography>

                        <Typography
                          variant="h6"
                        >
                          {
                            selectedNode
                              .collectedEvidenceCount
                          }
                          /
                          {
                            selectedNode
                              .evidenceRequirementCount
                          }
                        </Typography>
                      </Paper>

                      <Paper
                        variant="outlined"
                        sx={{ p: 1.5 }}
                      >
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Findings
                        </Typography>

                        <Stack
                          direction="row"
                          spacing={0.8}
                          sx={{
                            alignItems:
                              'center',
                          }}
                        >
                          <FactCheckRoundedIcon
                            fontSize="small"
                          />

                          <Typography
                            variant="h6"
                          >
                            {
                              selectedNode
                                .findingCount
                            }
                          </Typography>
                        </Stack>
                      </Paper>

                      <Paper
                        variant="outlined"
                        sx={{ p: 1.5 }}
                      >
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Work items
                        </Typography>

                        <Stack
                          direction="row"
                          spacing={0.8}
                          sx={{
                            alignItems:
                              'center',
                          }}
                        >
                          <AssignmentTurnedInRoundedIcon
                            fontSize="small"
                          />

                          <Typography
                            variant="h6"
                          >
                            {
                              selectedNode
                                .workItemCount
                            }
                          </Typography>
                        </Stack>
                      </Paper>

                      <Paper
                        variant="outlined"
                        sx={{ p: 1.5 }}
                      >
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Score contribution
                        </Typography>

                        <Typography
                          variant="h6"
                        >
                          {
                            selectedNode
                              .scoreContribution
                          }
                        </Typography>
                      </Paper>
                    </Box>
                  </CardContent>
                </Card>

                {selectedNode.isAssessable && (
                  <>
                    <Card>
                      <CardContent
                        sx={{ p: 3 }}
                      >
                        <Typography variant="h6">
                          Implementation
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                          sx={{ mt: 0.5 }}
                        >
                          Document how this
                          requirement is
                          implemented and any
                          assessment working
                          notes.
                        </Typography>

                        <Stack
                          spacing={2}
                          sx={{ mt: 2.5 }}
                        >
                          <TextField
                            label="Implementation statement"
                            multiline
                            minRows={5}
                            value={
                              implementationStatement
                            }
                            disabled={
                              !canEditExecution ||
                              execution.isFinalized
                            }
                            onChange={event =>
                              setImplementationStatement(
                                event.target.value,
                              )
                            }
                          />

                          <TextField
                            label="Assessment notes"
                            multiline
                            minRows={3}
                            value={
                              assessmentNotes
                            }
                            disabled={
                              !canEditExecution ||
                              execution.isFinalized
                            }
                            onChange={event =>
                              setAssessmentNotes(
                                event.target.value,
                              )
                            }
                          />

                          {canEditExecution &&
                            !execution.isFinalized && (
                            <Button
                              variant="outlined"
                              startIcon={
                                <SaveRoundedIcon />
                              }
                              disabled={busy}
                              onClick={() =>
                                void saveNarrative()
                              }
                              sx={{
                                alignSelf:
                                  'flex-start',
                              }}
                            >
                              Save implementation
                            </Button>
                          )}
                        </Stack>
                      </CardContent>
                    </Card>

                    <Card>
                      <CardContent
                        sx={{ p: 3 }}
                      >
                        <Typography variant="h6">
                          Determination
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                          sx={{ mt: 0.5 }}
                        >
                          Official substantive
                          determination remains
                          separate from Arty's
                          internal readiness
                          workflow.
                        </Typography>

                        <Box
                          sx={{
                            mt: 2.5,
                            display: 'grid',
                            gridTemplateColumns: {
                              xs: '1fr',
                              md:
                                'repeat(2, minmax(0, 1fr))',
                            },
                            gap: 2,
                          }}
                        >
                          <TextField
                            select
                            label="Evaluation state"
                            value={
                              evaluationState
                            }
                            disabled={
                              !canDetermine ||
                              execution.isFinalized
                            }
                            onChange={event =>
                              setEvaluationState(
                                event.target.value,
                              )
                            }
                          >
                            {[
                              [
                                'NeedsEvidence',
                                'Needs evidence',
                              ],
                              [
                                'Met',
                                'MET',
                              ],
                              [
                                'NotMet',
                                'NOT MET',
                              ],
                              ...(selectedNode
                                .allowNotApplicable
                                ? [
                                    [
                                      'NotApplicable',
                                      'N/A',
                                    ],
                                  ]
                                : []),
                            ].map(
                              option => (
                                <MenuItem
                                  key={
                                    option[0]
                                  }
                                  value={
                                    option[0]
                                  }
                                >
                                  {option[1]}
                                </MenuItem>
                              ),
                            )}
                          </TextField>

                          <TextField
                            select
                            label="Responsibility"
                            value={
                              responsibilityType
                            }
                            disabled={
                              !canDetermine ||
                              execution.isFinalized
                            }
                            onChange={event =>
                              setResponsibilityType(
                                event.target.value,
                              )
                            }
                          >
                            {[
                              'Customer',
                              'Provider',
                              'Shared',
                              'Inherited',
                            ].map(
                              value => (
                                <MenuItem
                                  key={value}
                                  value={value}
                                  disabled={
                                    value ===
                                      'Inherited' &&
                                    !selectedNode
                                      .inheritanceAllowed
                                  }
                                >
                                  {value}
                                </MenuItem>
                              ),
                            )}
                          </TextField>

                          {responsibilityType ===
                            'Inherited' && (
                            <TextField
                              label="Source organization ID"
                              value={
                                inheritedFromOrganizationId
                              }
                              disabled={
                                !canDetermine ||
                                execution.isFinalized
                              }
                              onChange={event =>
                                setInheritedFromOrganizationId(
                                  event.target.value,
                                )
                              }
                            />
                          )}

                          {responsibilityType ===
                            'Shared' && (
                            <TextField
                              label="Shared responsibility notes"
                              multiline
                              minRows={2}
                              value={
                                sharedResponsibilityNotes
                              }
                              disabled={
                                !canDetermine ||
                                execution.isFinalized
                              }
                              onChange={event =>
                                setSharedResponsibilityNotes(
                                  event.target.value,
                                )
                              }
                            />
                          )}

                          <TextField
                            label="Determination rationale"
                            multiline
                            minRows={3}
                            value={
                              determinationRationale
                            }
                            disabled={
                              !canDetermine ||
                              execution.isFinalized
                            }
                            onChange={event =>
                              setDeterminationRationale(
                                event.target.value,
                              )
                            }
                            sx={{
                              gridColumn: {
                                md: '1 / -1',
                              },
                            }}
                          />
                        </Box>

                        {canDetermine &&
                          !execution.isFinalized && (
                          <Button
                            variant="contained"
                            startIcon={
                              <SaveRoundedIcon />
                            }
                            disabled={busy}
                            onClick={() =>
                              void saveDetermination()
                            }
                            sx={{ mt: 2.5 }}
                          >
                            Save determination
                          </Button>
                        )}
                      </CardContent>
                    </Card>
                  </>
                )}
              </Stack>
            )}
          </Box>
        </>
      )}
    </Stack>
  )
}
