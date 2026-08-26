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

import AssignmentRoundedIcon from '@mui/icons-material/AssignmentRounded'
import BusinessRoundedIcon from '@mui/icons-material/BusinessRounded'
import CheckCircleRoundedIcon from '@mui/icons-material/CheckCircleRounded'
import FactCheckRoundedIcon from '@mui/icons-material/FactCheckRounded'
import TrendingUpRoundedIcon from '@mui/icons-material/TrendingUpRounded'
import ArrowForwardRoundedIcon from '@mui/icons-material/ArrowForwardRounded'

import {
  useNavigate,
} from 'react-router-dom'

import {
  listAssessments,
  type AssessmentSummary,
} from '../../services/api/assessments'

import {
  getHealth,
  type HealthResponse,
} from '../../services/api/health'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

import {
  workspaceAccessLabel,
  workspaceAccessSource,
} from '../../auth/workspacePresentation'

import {
  providerClientWorkspaces,
  recentAssessments,
  summarizeAssessments,
} from './dashboardModel'

import DashboardRuntimeMetrics from './components/widgets/DashboardRuntimeMetrics'

import EnterpriseDashboardShell from './components/EnterpriseDashboardShell'

import DashboardWidgetRenderer from './components/widgets/DashboardWidgetRenderer'

import {
  defaultProviderDashboardConfiguration,
  defaultOrganizationDashboardConfiguration,
} from './configuration/dashboardWidgetConfiguration'

export default function DashboardPage() {
  const navigate =
    useNavigate()

  const {
    context,
    workspaces,
    busy,
    selectWorkspace,
  } = useArtySession()

  const [
    assessments,
    setAssessments,
  ] =
    useState<AssessmentSummary[]>([])

  const [
    health,
    setHealth,
  ] =
    useState<HealthResponse | null>(null)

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

  const organizationId =
    context?.targetOrganizationId ??
    null

  const canViewAssessments =
    hasPermission(
      context?.permissions,
      artyPermissions.assessmentView,
    )

  const canViewArtifacts =
    hasPermission(
      context?.permissions,
      artyPermissions.artifactView,
    )

  const canViewReports =
    hasPermission(
      context?.permissions,
      artyPermissions.reportView,
    )

  useEffect(() => {
    let cancelled = false

    async function load() {
      if (!organizationId) {
        return
      }

      setLoading(true)
      setError(null)

      const assessmentPromise =
        canViewAssessments
          ? listAssessments(
              organizationId,
            )
          : Promise.resolve(
              [] as AssessmentSummary[],
            )

      const [
        assessmentResult,
        healthResult,
      ] =
        await Promise.allSettled([
          assessmentPromise,
          getHealth(),
        ])

      if (cancelled) {
        return
      }

      if (
        assessmentResult.status ===
          'fulfilled'
      ) {
        setAssessments(
          assessmentResult.value,
        )
      }
      else {
        setAssessments([])
        setError(
          'Assessment summary data could not be loaded.',
        )
      }

      if (
        healthResult.status ===
          'fulfilled'
      ) {
        setHealth(
          healthResult.value,
        )
      }
      else {
        setHealth(null)
      }

      setLoading(false)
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

  const latestAssessments =
    useMemo(
      () =>
        recentAssessments(
          assessments,
          5,
        ),
      [assessments],
    )

  const providerClients =
    useMemo(
      () =>
        providerClientWorkspaces(
          workspaces,
          context,
        ),
      [
        context,
        workspaces,
      ],
    )

  const dashboardAudience =
    context?.actorOrganizationId &&
    context.actorOrganizationId !==
      context.targetOrganizationId
      ? "provider"
      : "organization"


  const dashboardWidgetConfiguration =
    dashboardAudience === "provider"
      ? defaultProviderDashboardConfiguration
      : defaultOrganizationDashboardConfiguration


  const metricCards = [
    {
      label: 'Active assessments',
      value:
        canViewAssessments
          ? String(metrics.active)
          : 'ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬ÂÃƒâ€šÃ‚Â',
      helper:
        canViewAssessments
          ? `${metrics.total} total`
          : 'No assessment access',
      icon:
        <AssignmentRoundedIcon />,
    },
    {
      label: 'Readiness',
      value:
        canViewAssessments &&
        metrics
          .averageReadinessPercent !==
          null
          ? `${metrics.averageReadinessPercent}%`
          : 'ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬ÂÃƒâ€šÃ‚Â',
      helper:
        'Average measured readiness',
      icon:
        <TrendingUpRoundedIcon />,
    },
    {
      label: 'Progress',
      value:
        canViewAssessments &&
        metrics
          .averageProgressPercent !==
          null
          ? `${metrics.averageProgressPercent}%`
          : 'ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬ÂÃƒâ€šÃ‚Â',
      helper:
        'Average assessment progress',
      icon:
        <FactCheckRoundedIcon />,
    },
    {
      label: 'Finalized',
      value:
        canViewAssessments
          ? String(
              metrics.finalized,
            )
          : 'ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬ÂÃƒâ€šÃ‚Â',
      helper:
        'Historical assessments',
      icon:
        <CheckCircleRoundedIcon />,
    },
  ]

  return (
    <Stack
      spacing={{
        xs: 2,
        md: 2.5,
      }}
    >
      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={1.5}
        sx={{
          alignItems: {
            xs: 'flex-start',
            md: 'center',
          },
          justifyContent:
            'space-between',
        }}
      >
        <Box>
          <Typography variant="h4">
            Dashboard
          </Typography>

          <Typography
            color="text.secondary"
            sx={{ mt: 0.5 }}
          >
            Operational view for{' '}
            {context
              ?.targetOrganizationName ??
              'your workspace'}.
          </Typography>
        </Box>

        <Stack
          direction="row"
          spacing={1}
          sx={{
            flexWrap: 'wrap',
          }}
        >
          {context && (
            <Chip
              label={context.role}
              variant="outlined"
            />
          )}

          {context && (
            <Chip
              color="primary"
              label={workspaceAccessLabel(
                context,
              )}
            />
          )}
        </Stack>
      </Stack>

      <DashboardRuntimeMetrics
        organizationId={
          organizationId
        }
      />

      {context?.actorOrganizationName && (
        <Alert severity="info">
          Acting as{' '}
          <strong>
            {
              context
                .actorOrganizationName
            }
          </strong>
          {' '}for target organization{' '}
          <strong>
            {
              context
                .targetOrganizationName
            }
          </strong>
          . All compliance data on this
          page is resolved from the target
          organization.
        </Alert>
      )}

      {error && (
        <Alert severity="warning">
          {error}
        </Alert>
      )}

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs:
              'repeat(2, minmax(0, 1fr))',
            lg:
              'repeat(4, minmax(0, 1fr))',
          },
          gap: {
            xs: 1.5,
            md: 2,
          },
        }}
      >
        {metricCards.map(
          metric => (
            <Card
              key={metric.label}
              variant="outlined"
            >
              <CardContent>
                <Stack
                  direction="row"
                  spacing={1.25}
                  sx={{
                    alignItems:
                      'center',
                  }}
                >
                  <Box
                    sx={{
                      width: 38,
                      height: 38,
                      display: 'grid',
                      placeItems:
                        'center',
                      borderRadius: 2,
                      bgcolor:
                        'action.selected',
                      color:
                        'primary.main',
                      flexShrink: 0,
                    }}
                  >
                    {metric.icon}
                  </Box>

                  <Box
                    sx={{
                      minWidth: 0,
                    }}
                  >
                    <Typography
                      variant="h5"
                    >
                      {metric.value}
                    </Typography>

                    <Typography
                      variant="body2"
                      sx={{
                        fontWeight: 650,
                      }}
                    >
                      {metric.label}
                    </Typography>
                  </Box>
                </Stack>

                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{
                    display: 'block',
                    mt: 1.25,
                  }}
                >
                  {metric.helper}
                </Typography>
              </CardContent>
            </Card>
          ),
        )}
      </Box>

      <EnterpriseDashboardShell />

      <DashboardWidgetRenderer
        audience={dashboardAudience}
        configuration={
          dashboardWidgetConfiguration
        }
      />

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            xl:
              'minmax(0, 1.55fr) minmax(320px, 0.85fr)',
          },
          gap: 2,
          alignItems: 'start',
        }}
      >
        <Card variant="outlined">
          <CardContent>
            <Stack
              direction="row"
              spacing={1}
              sx={{
                alignItems: 'center',
                justifyContent:
                  'space-between',
                mb: 2,
              }}
            >
              <Box>
                <Typography
                  variant="h6"
                >
                  Assessment activity
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{ mt: 0.25 }}
                >
                  Recent work in the
                  active target workspace.
                </Typography>
              </Box>

              {canViewAssessments && (
                <Button
                  size="small"
                  onClick={() =>
                    navigate(
                      '/assessments',
                    )
                  }
                >
                  View all
                </Button>
              )}
            </Stack>

            {loading && (
              <Box
                sx={{
                  minHeight: 130,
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
              !canViewAssessments && (
                <Alert severity="info">
                  Your current role does
                  not include assessment
                  viewing permission.
                </Alert>
              )}

            {!loading &&
              canViewAssessments &&
              latestAssessments
                .length === 0 && (
                <Paper
                  variant="outlined"
                  sx={{
                    p: 2.5,
                    textAlign:
                      'center',
                  }}
                >
                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    No assessments exist
                    in this workspace yet.
                  </Typography>
                </Paper>
              )}

            {!loading &&
              canViewAssessments &&
              latestAssessments
                .length > 0 && (
                <Stack spacing={1}>
                  {latestAssessments.map(
                    assessment => (
                      <Paper
                        key={
                          assessment.id
                        }
                        variant="outlined"
                        sx={{
                          p: 1.5,
                        }}
                      >
                        <Stack
                          direction={{
                            xs: 'column',
                            sm: 'row',
                          }}
                          spacing={1.25}
                          sx={{
                            alignItems: {
                              xs:
                                'stretch',
                              sm:
                                'center',
                            },
                            justifyContent:
                              'space-between',
                          }}
                        >
                          <Box
                            sx={{
                              minWidth: 0,
                              flex: 1,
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

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              {
                                assessment
                                  .framework
                              }
                              {' Ãƒâ€šÃ‚Â· '}
                              {
                                assessment
                                  .assessmentType
                              }
                              {' Ãƒâ€šÃ‚Â· '}
                              {
                                assessment
                                  .status
                              }
                            </Typography>

                            <Stack
                              direction="row"
                              spacing={1.5}
                              sx={{
                                mt: 1,
                                alignItems:
                                  'center',
                              }}
                            >
                              <Box
                                sx={{
                                  flex: 1,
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

                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {
                                  assessment
                                    .progressPercent
                                }
                                %
                              </Typography>
                            </Stack>
                          </Box>

                          <Button
                            size="small"
                            endIcon={
                              <ArrowForwardRoundedIcon />
                            }
                            onClick={() =>
                              navigate(
                                `/assessments/${assessment.id}`,
                              )
                            }
                          >
                            Open
                          </Button>
                        </Stack>
                      </Paper>
                    ),
                  )}
                </Stack>
              )}
          </CardContent>
        </Card>

        <Stack spacing={2}>
          <Card variant="outlined">
            <CardContent>
              <Typography
                variant="h6"
              >
                Workspace context
              </Typography>

              <Stack
                spacing={1.25}
                sx={{ mt: 1.5 }}
              >
                <Box>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    TARGET ORGANIZATION
                  </Typography>

                  <Typography
                    variant="body2"
                    sx={{
                      fontWeight: 700,
                    }}
                  >
                    {context
                      ?.targetOrganizationName ??
                      'Unavailable'}
                  </Typography>
                </Box>

                {context
                  ?.actorOrganizationName && (
                  <Box>
                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      ACTOR ORGANIZATION
                    </Typography>

                    <Typography
                      variant="body2"
                      sx={{
                        fontWeight: 700,
                      }}
                    >
                      {
                        context
                          .actorOrganizationName
                      }
                    </Typography>
                  </Box>
                )}

                {context && (
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    {workspaceAccessSource(
                      context,
                    )}
                  </Typography>
                )}
              </Stack>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardContent>
              <Typography
                variant="h6"
              >
                Platform status
              </Typography>

              <Box sx={{ mt: 1.5 }}>
                {health ? (
                  <Alert severity="success">
                    {health.service}{' '}
                    is {health.status}.
                  </Alert>
                ) : (
                  <Alert severity="warning">
                    Platform health could
                    not be confirmed.
                  </Alert>
                )}
              </Box>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardContent>
              <Typography
                variant="h6"
              >
                Quick access
              </Typography>

              <Stack
                spacing={1}
                sx={{ mt: 1.5 }}
              >
                {canViewAssessments && (
                  <Button
                    variant="outlined"
                    onClick={() =>
                      navigate(
                        '/assessments',
                      )
                    }
                  >
                    Assessments
                  </Button>
                )}

                {canViewArtifacts && (
                  <Button
                    variant="outlined"
                    onClick={() =>
                      navigate(
                        '/artifacts',
                      )
                    }
                  >
                    Artifacts & evidence
                  </Button>
                )}

                {canViewReports && (
                  <Button
                    variant="outlined"
                    onClick={() =>
                      navigate(
                        '/reports',
                      )
                    }
                  >
                    Reports
                  </Button>
                )}
              </Stack>
            </CardContent>
          </Card>
        </Stack>
      </Box>

      {providerClients.length > 0 && (
        <Card variant="outlined">
          <CardContent>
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
                mb: 2,
              }}
            >
              <Box>
                <Typography
                  variant="h6"
                >
                  Provider client portfolio
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{ mt: 0.25 }}
                >
                  Authorized client
                  workspaces available to
                  the active Provider actor.
                </Typography>
              </Box>

              <Chip
                icon={
                  <BusinessRoundedIcon />
                }
                label={
                  `${providerClients.length} clients`
                }
              />
            </Stack>

            <Box
              sx={{
                display: 'grid',
                gridTemplateColumns: {
                  xs: '1fr',
                  md:
                    'repeat(2, minmax(0, 1fr))',
                  xl:
                    'repeat(3, minmax(0, 1fr))',
                },
                gap: 1.5,
              }}
            >
              {providerClients.map(
                workspace => {
                  const current =
                    workspace
                      .targetOrganizationId ===
                    context
                      ?.targetOrganizationId

                  return (
                    <Paper
                      key={
                        workspace
                          .targetOrganizationId
                      }
                      variant="outlined"
                      sx={{
                        p: 1.5,
                      }}
                    >
                      <Stack
                        direction="row"
                        spacing={1.25}
                        sx={{
                          alignItems:
                            'center',
                        }}
                      >
                        <Box
                          sx={{
                            width: 36,
                            height: 36,
                            display:
                              'grid',
                            placeItems:
                              'center',
                            borderRadius:
                              '50%',
                            bgcolor:
                              'action.selected',
                            color:
                              'primary.main',
                            fontWeight:
                              800,
                            flexShrink: 0,
                          }}
                        >
                          {workspace
                            .targetOrganizationName
                            .charAt(0)
                            .toUpperCase()}
                        </Box>

                        <Box
                          sx={{
                            flex: 1,
                            minWidth: 0,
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
                              workspace
                                .targetOrganizationName
                            }
                          </Typography>

                          <Typography
                            variant="caption"
                            color="text.secondary"
                          >
                            {workspaceAccessSource(
                              workspace,
                            )}
                          </Typography>
                        </Box>

                        <Button
                          size="small"
                          disabled={
                            busy ||
                            current
                          }
                          onClick={() =>
                            void selectWorkspace(
                              workspace,
                            )
                          }
                        >
                          {current
                            ? 'Current'
                            : 'Open'}
                        </Button>
                      </Stack>
                    </Paper>
                  )
                },
              )}
            </Box>
          </CardContent>
        </Card>
      )}
    </Stack>
  )
}
