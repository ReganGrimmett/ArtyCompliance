import {
  useCallback,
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
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  LinearProgress,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import AddRoundedIcon from '@mui/icons-material/AddRounded'
import AssignmentRoundedIcon from '@mui/icons-material/AssignmentRounded'
import ArrowForwardRoundedIcon from '@mui/icons-material/ArrowForwardRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'

import {
  useNavigate,
} from 'react-router-dom'

import {
  createAssessment,
  listAssessments,
  type AssessmentSummary,
} from '../../services/api/assessments'

import AssessmentSummaryCards from "./components/AssessmentSummaryCards";

import WorkspaceSavedViewSelector from "../shared/enterprise/components/WorkspaceSavedViewSelector"

import {
assessmentSavedViews,
} from "./models/assessmentWorkspaceTable"
import AssessmentListToolbar from "./components/AssessmentListToolbar";
import {
  filterAssessments,
} from "./assessmentListModel";

import {
  getFramework,
  getFrameworkVersion,
  listFrameworks,
  type FrameworkSummary,
} from '../../services/api/frameworks'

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
            data?: {
              error?: string
              detail?: string
              title?: string
            }
          }
        }
      ).response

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

function statusColor(
  status: string,
):
  | 'default'
  | 'success'
  | 'warning'
  | 'error'
  | 'info' {
  if (status === 'Completed') {
    return 'success'
  }

  if (
    status === 'At Risk' ||
    status === 'Delayed'
  ) {
    return 'error'
  }

  if (status === 'Scheduled') {
    return 'info'
  }

  if (status === 'In Progress') {
    return 'warning'
  }

  return 'default'
}

export default function AssessmentsPage() {
  const [search, setSearch] =
    useState("");

  const [statusFilter, setStatusFilter] =
    useState("");

const [savedViewId, setSavedViewId] =
    useState("");

  const navigate =
    useNavigate()

  const {
    context,
  } = useArtySession()

  const organizationId =
    context?.targetOrganizationId ?? ''

  const canCreate =
    hasPermission(
      context?.permissions,
      artyPermissions.assessmentCreate,
    )

  const [
    assessments,
    setAssessments,
  ] =
    useState<AssessmentSummary[]>([])

  const [
    frameworks,
    setFrameworks,
  ] =
    useState<FrameworkSummary[]>([])

  const [loading, setLoading] =
    useState(true)

  const [busy, setBusy] =
    useState(false)

  const [error, setError] =
    useState<string | null>(null)

  const [
    createOpen,
    setCreateOpen,
  ] =
    useState(false)

  const [
    form,
    setForm,
  ] =
    useState({
      name: '',
      description: '',
      frameworkId: '',
      assessmentType: 'CMMC',
      status: 'Scheduled',
      assessmentDate: '',
    })

  const load =
    useCallback(
      async () => {
        await Promise.resolve()

        if (!organizationId) {
          setAssessments([])
          setFrameworks([])
          setLoading(false)
          return
        }

        setLoading(true)
        setError(null)

        try {
          const [
            assessmentItems,
            frameworkItems,
          ] =
            await Promise.all([
              listAssessments(
                organizationId,
              ),
              listFrameworks(
                organizationId,
              ),
            ])

          setAssessments(
            assessmentItems,
          )

          setFrameworks(
            frameworkItems.filter(
              item =>
                Boolean(
                  item.currentPublishedVersionId,
                ) &&
                !item.isArchived,
            ),
          )
        } catch (caught) {
          setError(
            errorMessage(caught),
          )
        } finally {
          setLoading(false)
        }
      },
      [organizationId],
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
  }, [load])

  async function handleCreate() {
    if (
      !organizationId ||
      !canCreate ||
      !form.name.trim() ||
      !form.frameworkId
    ) {
      return
    }

    const frameworkSummary =
      frameworks.find(
        item =>
          item.id ===
          form.frameworkId,
      )

    if (
      !frameworkSummary ||
      !frameworkSummary
        .currentPublishedVersionId
    ) {
      setError(
        'Select a published framework.',
      )
      return
    }

    setBusy(true)
    setError(null)

    try {
      const framework =
        await getFramework(
          organizationId,
          frameworkSummary.id,
        )

      const version =
        await getFrameworkVersion(
          organizationId,
          framework.id,
          frameworkSummary
            .currentPublishedVersionId,
        )

      const created =
        await createAssessment(
          organizationId,
          {
            name:
              form.name.trim(),

            description:
              form.description.trim() ||
              null,

            frameworkId:
              framework.id,

            frameworkVersionId:
              version.id,

            framework:
              framework.name,

            level:
              version.level ?? '',

            revision:
              version.revision,

            assessmentType:
              form.assessmentType.trim(),

            status:
              form.status,

            assessmentDate:
              form.assessmentDate
                ? new Date(
                    `${form.assessmentDate}T12:00:00`,
                  ).toISOString()
                : null,

            requireArtifactQaApproval:
              null,

            creationMode:
              'StartClean',

            sourceTemplateId:
              null,

            sourceTemplateVersionId:
              null,

            sourceAssessmentId:
              null,

            previousAssessment:
              null,

            teamMembers:
              null,

            customFields:
              null,
          },
        )

      setCreateOpen(false)

      setForm({
        name: '',
        description: '',
        frameworkId: '',
        assessmentType: 'CMMC',
        status: 'Scheduled',
        assessmentDate: '',
      })

      navigate(
        `/assessments/${created.id}`,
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
          minHeight: 360,
          display: 'grid',
          placeItems: 'center',
        }}
      >
        <CircularProgress />
      </Box>
    )
  }


  const selectedSavedView =
    assessmentSavedViews.find(
      view =>
        view.id === savedViewId,
    );


  const effectiveStatusFilter =`r`n    selectedSavedView?.status ??`r`n    statusFilter;


  const visibleAssessments =
    filterAssessments(
      assessments,
      {
        search,
        status: effectiveStatusFilter,
      },
    );

  return (
    <Stack spacing={3}>
      <Stack
        direction={{
          xs: 'column',
          sm: 'row',
        }}
        spacing={2}
        sx={{
          justifyContent:
            'space-between',
          alignItems: {
            xs: 'stretch',
            sm: 'center',
          },
        }}
      >
        <Box>
          <Typography variant="h4">
            Assessments
          </Typography>

          <Typography
            color="text.secondary"
            sx={{ mt: 0.6 }}
          >
            Manage assessment engagements,
            execution, evidence, readiness,
            and determinations.
          </Typography>

          <Stack
            direction="row"
            spacing={2}
            sx={{ mt: 2 }}
          >

            <WorkspaceSavedViewSelector
              views={
                assessmentSavedViews
              }
              value={
                savedViewId
              }
              onChange={
                setSavedViewId
              }
            />

          </Stack>

        </Box>

        <Stack
          direction="row"
          spacing={1}
        >
          <Button
            startIcon={
              <RefreshRoundedIcon />
            }
            onClick={() =>
              void load()
            }
          >
            Refresh
          </Button>

          {canCreate && (
            <Button
              variant="contained"
              startIcon={
                <AddRoundedIcon />
              }
              onClick={() =>
                setCreateOpen(true)
              }
            >
              New assessment
            </Button>
          )}
        </Stack>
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

      <AssessmentSummaryCards
        assessments={assessments}
      />

      <AssessmentListToolbar
        search={search}
        status={statusFilter}
        onSearchChange={setSearch}
        onStatusChange={setStatusFilter}
      />

      {assessments.length === 0 && (
        <Card>
          <CardContent
            sx={{
              py: 7,
              textAlign: 'center',
            }}
          >
            <AssignmentRoundedIcon
              color="action"
              sx={{
                fontSize: 56,
                mb: 2,
              }}
            />

            <Typography variant="h6">
              No assessments yet
            </Typography>

            <Typography
              color="text.secondary"
              sx={{
                mt: 1,
                maxWidth: 520,
                mx: 'auto',
              }}
            >
              Create an assessment from a
              published framework to begin
              execution and evidence
              collection.
            </Typography>
          </CardContent>
        </Card>
      )}

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            lg:
              'repeat(2, minmax(0, 1fr))',
            xl:
              'repeat(3, minmax(0, 1fr))',
          },
          gap: 2.5,
        }}
      >
        {visibleAssessments.map(
          assessment => (
            <Paper
              key={assessment.id}
              variant="outlined"
              onClick={() =>
                navigate(
                  `/assessments/${assessment.id}`,
                )
              }
              sx={{
                p: 2.5,
                cursor: 'pointer',
                transition:
                  'transform 160ms ease, border-color 160ms ease, box-shadow 160ms ease',
                '&:hover': {
                  transform:
                    'translateY(-2px)',
                  borderColor:
                    'primary.main',
                  boxShadow:
                    '0 14px 36px rgba(83,103,248,0.10)',
                },
              }}
            >
              <Stack spacing={2}>
                <Stack
                  direction="row"
                  spacing={1}
                  sx={{
                    justifyContent:
                      'space-between',
                    alignItems:
                      'flex-start',
                  }}
                >
                  <Box
                    sx={{
                      minWidth: 0,
                    }}
                  >
                    <Typography
                      variant="h6"
                      noWrap
                    >
                      {assessment.name}
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      {assessment.framework}
                      {assessment.level
                        ? ` / Level ${assessment.level}`
                        : ''}
                    </Typography>
                  </Box>

                  <ArrowForwardRoundedIcon
                    color="action"
                  />
                </Stack>

                <Stack
                  direction="row"
                  spacing={0.8}
                  sx={{
                    flexWrap: 'wrap',
                  }}
                >
                  <Chip
                    size="small"
                    color={statusColor(
                      assessment.status,
                    )}
                    label={
                      assessment.status
                    }
                  />

                  <Chip
                    size="small"
                    variant="outlined"
                    label={
                      assessment
                        .assessmentType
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

                <Box>
                  <Stack
                    direction="row"
                    sx={{
                      justifyContent:
                        'space-between',
                      mb: 0.7,
                    }}
                  >
                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      Progress
                    </Typography>

                    <Typography
                      variant="caption"
                      sx={{
                        fontWeight: 700,
                      }}
                    >
                      {assessment
                        .progressPercent
                        .toFixed(0)}
                      %
                    </Typography>
                  </Stack>

                  <LinearProgress
                    variant="determinate"
                    value={
                      assessment
                        .progressPercent
                    }
                    sx={{
                      height: 8,
                      borderRadius: 4,
                    }}
                  />
                </Box>

                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  Readiness:{' '}
                  {assessment
                    .readinessPercent ===
                  null
                    ? 'Not calculated'
                    : `${assessment.readinessPercent.toFixed(0)}%`}
                </Typography>
              </Stack>
            </Paper>
          ),
        )}
      </Box>

      <Dialog
        open={createOpen}
        onClose={() =>
          !busy &&
          setCreateOpen(false)
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Create assessment
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{ pt: 1 }}
          >
            <TextField
              autoFocus
              label="Assessment name"
              value={form.name}
              onChange={event =>
                setForm(
                  current => ({
                    ...current,
                    name:
                      event.target.value,
                  }),
                )
              }
            />

            <TextField
              label="Description"
              multiline
              minRows={2}
              value={
                form.description
              }
              onChange={event =>
                setForm(
                  current => ({
                    ...current,
                    description:
                      event.target.value,
                  }),
                )
              }
            />

            <TextField
              select
              label="Framework"
              value={
                form.frameworkId
              }
              onChange={event =>
                setForm(
                  current => ({
                    ...current,
                    frameworkId:
                      event.target.value,
                  }),
                )
              }
            >
              {frameworks.map(
                framework => (
                  <MenuItem
                    key={framework.id}
                    value={framework.id}
                  >
                    {framework.name}
                  </MenuItem>
                ),
              )}
            </TextField>

            {frameworks.length === 0 && (
              <Alert severity="warning">
                A published framework is
                required before an assessment
                can be created.
              </Alert>
            )}

            <TextField
              label="Assessment type"
              value={
                form.assessmentType
              }
              onChange={event =>
                setForm(
                  current => ({
                    ...current,
                    assessmentType:
                      event.target.value,
                  }),
                )
              }
            />

            <TextField
              select
              label="Status"
              value={form.status}
              onChange={event =>
                setForm(
                  current => ({
                    ...current,
                    status:
                      event.target.value,
                  }),
                )
              }
            >
              {[
                'Scheduled',
                'In Progress',
                'Delayed',
                'At Risk',
              ].map(
                status => (
                  <MenuItem
                    key={status}
                    value={status}
                  >
                    {status}
                  </MenuItem>
                ),
              )}
            </TextField>

            <TextField
              label="Assessment date"
              type="date"
              value={
                form.assessmentDate
              }
              onChange={event =>
                setForm(
                  current => ({
                    ...current,
                    assessmentDate:
                      event.target.value,
                  }),
                )
              }
              slotProps={{ inputLabel: { shrink: true } }}
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={busy}
            onClick={() =>
              setCreateOpen(false)
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              busy ||
              !form.name.trim() ||
              !form.frameworkId
            }
            onClick={() =>
              void handleCreate()
            }
          >
            Create assessment
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}