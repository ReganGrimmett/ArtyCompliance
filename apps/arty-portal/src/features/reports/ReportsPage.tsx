import {
  useEffect,
  useMemo,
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
  LinearProgress,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
} from 'react-router-dom'

import {
  listAssessments,
  type AssessmentSummary,
} from '../../services/api/assessments'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

import {
  recentAssessments,
  summarizeAssessments,
} from '../dashboard/dashboardModel'

export default function ReportsPage() {
  const navigate =
    useNavigate()

  const {
    context,
  } = useArtySession()

  const [
    assessments,
    setAssessments,
  ] =
    useState<AssessmentSummary[]>([])

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    error,
    setError,
  ] =
    useState<string | null>(null)

  const canViewAssessments =
    hasPermission(
      context?.permissions,
      artyPermissions.assessmentView,
    )

  const canExport =
    hasPermission(
      context?.permissions,
      artyPermissions.reportExport,
    )

  const organizationId =
    context?.targetOrganizationId ??
    null

  useEffect(() => {
    let cancelled = false

    async function load() {
      if (
        !organizationId ||
        !canViewAssessments
      ) {
        setLoading(false)
        return
      }

      setLoading(true)
      setError(null)

      try {
        const result =
          await listAssessments(
            organizationId,
          )

        if (!cancelled) {
          setAssessments(result)
        }
      }
      catch {
        if (!cancelled) {
          setAssessments([])
          setError(
            'Assessment reporting data could not be loaded.',
          )
        }
      }
      finally {
        if (!cancelled) {
          setLoading(false)
        }
      }
    }

    const timer =
      window.setTimeout(
        () => {
          void load()
        },
        0,
      )

    return () => {
      cancelled = true
      window.clearTimeout(timer)
    }
  }, [
    canViewAssessments,
    organizationId,
  ])

  const metrics =
    useMemo(
      () =>
        summarizeAssessments(
          assessments,
        ),
      [assessments],
    )

  const latest =
    useMemo(
      () =>
        recentAssessments(
          assessments,
          8,
        ),
      [assessments],
    )

  return (
    <Stack spacing={2.5}>
      <Stack
        direction={{
          xs: 'column',
          sm: 'row',
        }}
        spacing={1}
        sx={{
          alignItems: {
            xs: 'flex-start',
            sm: 'center',
          },
          justifyContent:
            'space-between',
        }}
      >
        <Box>
          <Typography variant="h4">
            Reports
          </Typography>

          <Typography
            color="text.secondary"
            sx={{ mt: 0.5 }}
          >
            Target-scoped compliance
            reporting for{' '}
            {context
              ?.targetOrganizationName ??
              'the active workspace'}.
          </Typography>
        </Box>

        <Chip
          color={
            canExport
              ? 'primary'
              : 'default'
          }
          variant="outlined"
          label={
            canExport
              ? 'Export permission enabled'
              : 'View only'
          }
        />
      </Stack>

      {context?.actorOrganizationName && (
        <Alert severity="info">
          Reports remain scoped to{' '}
          <strong>
            {
              context
                .targetOrganizationName
            }
          </strong>
          , even while acting through{' '}
          <strong>
            {
              context
                .actorOrganizationName
            }
          </strong>
          .
        </Alert>
      )}

      {!canViewAssessments && (
        <Alert severity="info">
          Report access does not grant
          assessment-content access.
          Assessment detail remains hidden
          because the active role does not
          include assessment.view.
        </Alert>
      )}

      {error && (
        <Alert severity="warning">
          {error}
        </Alert>
      )}

      {canViewAssessments && (
        <>
          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: {
                xs:
                  'repeat(2, minmax(0, 1fr))',
                lg:
                  'repeat(4, minmax(0, 1fr))',
              },
              gap: 1.5,
            }}
          >
            {[
              [
                'Assessments',
                metrics.total,
              ],
              [
                'Active',
                metrics.active,
              ],
              [
                'Finalized',
                metrics.finalized,
              ],
              [
                'Avg. readiness',
                metrics
                  .averageReadinessPercent ===
                  null
                  ? 'Ã¢â‚¬â€'
                  : `${metrics.averageReadinessPercent}%`,
              ],
            ].map(
              item => (
                <Card
                  key={item[0]}
                  variant="outlined"
                >
                  <CardContent>
                    <Typography
                      variant="h5"
                    >
                      {item[1]}
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{ mt: 0.4 }}
                    >
                      {item[0]}
                    </Typography>
                  </CardContent>
                </Card>
              ),
            )}
          </Box>

          <Card variant="outlined">
            <CardContent>
              <Typography
                variant="h6"
              >
                Assessment reporting index
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt: 0.3,
                  mb: 2,
                }}
              >
                Open an assessment for its
                detailed execution,
                readiness, evidence, and
                determination data.
              </Typography>

              {loading && (
                <Box
                  sx={{
                    minHeight: 120,
                    display: 'grid',
                    placeItems:
                      'center',
                  }}
                >
                  <CircularProgress
                    size={26}
                  />
                </Box>
              )}

              {!loading &&
                latest.length === 0 && (
                  <Alert severity="info">
                    No assessment reporting
                    data is available yet.
                  </Alert>
                )}

              {!loading &&
                latest.length > 0 && (
                  <Stack spacing={1}>
                    {latest.map(
                      assessment => (
                        <Paper
                          key={
                            assessment.id
                          }
                          variant="outlined"
                          sx={{ p: 1.5 }}
                        >
                          <Stack
                            direction={{
                              xs:
                                'column',
                              md: 'row',
                            }}
                            spacing={1.5}
                            sx={{
                              alignItems: {
                                xs:
                                  'stretch',
                                md:
                                  'center',
                              },
                            }}
                          >
                            <Box
                              sx={{
                                flex: 1,
                                minWidth:
                                  0,
                              }}
                            >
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
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      700,
                                  }}
                                >
                                  {
                                    assessment
                                      .name
                                  }
                                </Typography>

                                <Chip
                                  size="small"
                                  label={
                                    assessment
                                      .status
                                  }
                                />

                                {assessment
                                  .isFinalized && (
                                  <Chip
                                    size="small"
                                    color="success"
                                    label="Finalized"
                                  />
                                )}
                              </Stack>

                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {
                                  assessment
                                    .framework
                                }
                                {' Ã‚Â· '}
                                {
                                  assessment
                                    .assessmentType
                                }
                              </Typography>

                              <Box
                                sx={{
                                  mt: 1,
                                }}
                              >
                                <LinearProgress
                                  variant="determinate"
                                  value={
                                    assessment
                                      .progressPercent
                                  }
                                />
                              </Box>
                            </Box>

                            <Stack
                              direction="row"
                              spacing={1}
                              sx={{
                                alignItems:
                                  'center',
                              }}
                            >
                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                Progress{' '}
                                {
                                  assessment
                                    .progressPercent
                                }
                                %
                              </Typography>

                              <Button
                                size="small"
                                onClick={() =>
                                  navigate(
                                    `/assessments/${assessment.id}`,
                                  )
                                }
                              >
                                Open
                              </Button>
                            </Stack>
                          </Stack>
                        </Paper>
                      ),
                    )}
                  </Stack>
                )}
            </CardContent>
          </Card>
        </>
      )}
    </Stack>
  )
}
