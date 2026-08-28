import AssessmentLandingExperience from './components/AssessmentLandingExperience'
import {
  useCallback,
  useEffect,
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
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import AddRoundedIcon from '@mui/icons-material/AddRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'

import {
  useNavigate,
} from 'react-router-dom'

import {
  createAssessment,
} from '../../services/api/assessments'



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

import {
  buildStartCleanAssessmentRequest,
  createDefaultAssessmentForm,
} from './models/assessmentCreateModel'

import {
  assessmentTypeOptions,
} from './models/assessmentTypes'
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

export default function AssessmentsPage() {
const navigate =
    useNavigate()

  const {
    context,
  } = useArtySession()

  const organizationId =
    context?.targetOrganizationId ?? ''

  const organizationName =
    context?.targetOrganizationName?.trim() ??
    ''

  const canCreate =
    hasPermission(
      context?.permissions,
      artyPermissions.assessmentCreate,
    )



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
    landingRevision,
    setLandingRevision,
  ] =
    useState(0)

  const [
    form,
    setForm,
  ] =
    useState(
      createDefaultAssessmentForm,
    )

  const load =
    useCallback(
      async () => {
        await Promise.resolve()

        if (!organizationId) {
          setFrameworks([])
          setLoading(false)
          return
        }

        setLoading(true)
        setError(null)

        try {
          const frameworkItems =
            await listFrameworks(
              organizationId,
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
          buildStartCleanAssessmentRequest(
            form,
            {
              frameworkId:
                framework.id,

              frameworkVersionId:
                version.id,

              frameworkName:
                framework.name,

              level:
                version.level ?? '',

              revision:
                version.revision,
            },
          ),
        )
      setCreateOpen(false)

      setForm(
        createDefaultAssessmentForm(),
      )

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

  function handleRefresh() {
    setLandingRevision(
      current =>
        current + 1,
    )

    void load()
  }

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



        </Box>

        <Stack
          direction="row"
          spacing={1}
        >
          <Button
            startIcon={
              <RefreshRoundedIcon />
            }
            disabled={
              loading ||
              busy
            }
            onClick={
              handleRefresh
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
              disabled={
                loading ||
                busy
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
      <AssessmentLandingExperience
        key={
          organizationId ||
          'no-organization'
        }
        organizationId={
          organizationId
        }
        organizationName={
          organizationName
        }
        refreshKey={
          landingRevision
        }
      />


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
            <Alert
              severity="info"
            >
              This assessment will be created
              in the active target organization.
              Organization cannot be changed
              after assessment creation.
            </Alert>

            <TextField
              label="Organization"
              value={
                organizationName ||
                organizationId
              }
              disabled
              helperText="The target organization is fixed at creation."
            />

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
              select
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
            >
              {assessmentTypeOptions.map(
                assessmentType => (
                  <MenuItem
                    key={
                      assessmentType
                    }
                    value={
                      assessmentType
                    }
                  >
                    {assessmentType}
                  </MenuItem>
                ),
              )}
            </TextField>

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