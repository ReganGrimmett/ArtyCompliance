import ArtyActionButton from '../../../../components/actions/ArtyActionButton'
import { WorkspaceSettingsAction } from '../../../settings/WorkspaceSettingsNavigation'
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
  Card,
  CardContent,
  Chip,
  Divider,
  Paper,
  Skeleton,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  complianceScopeKey,
} from '../../security/complianceOperationsAccess'

import {
  complianceOperationsRequestScope,
} from '../../security/complianceOperationsSessionScope'

import {
  getComplianceOperationsOverview,
  type ComplianceOperationsOverviewResponse,
} from '../../../../services/api/complianceOperationsOverview'

type MetricTileProps = {
  label: string
  value: string | number
  detail: string
}

function MetricTile(
  props: MetricTileProps,
) {
  return (
    <Card
      variant="outlined"
      sx={{
        minWidth: 0,
        height: '100%',
      }}
    >
      <CardContent>
        <Stack
          spacing={0.75}
        >
          <Typography
            variant="overline"
            color="text.secondary"
            sx={{
              fontWeight: 700,
              letterSpacing: '0.055em',
            }}
          >
            {props.label}
          </Typography>

          <Typography
            variant="h4"
            sx={{
              fontWeight: 800,
              lineHeight: 1.1,
            }}
          >
            {props.value}
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            {props.detail}
          </Typography>
        </Stack>
      </CardContent>
    </Card>
  )
}

function metricValue(
  value: number | null,
) {
  return value ===
    null
    ? 'Restricted'
    : value.toLocaleString()
}

function formatDate(
  value: string | null,
) {
  if (!value) {
    return 'Not available'
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      dateStyle:
        'medium',
      timeStyle:
        'short',
    },
  ).format(
    new Date(
      value,
    ),
  )
}

const changeReviewHomeCategories =
  new Set([
    'Users',
    'Devices',
    'Software',
    'PrivilegedAccess',
  ])

const categoryLabels:
  Readonly<Record<string, string>> = {
    Users:
      'Users',
    Devices:
      'Devices',
    Software:
      'Software',
    PrivilegedAccess:
      'Privileged users',
  }

function OverviewLoading() {
  return (
    <Stack
      spacing={2}
      aria-label="Loading Compliance Operations overview"
    >
      <Skeleton
        variant="rounded"
        height={74}
      />

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            sm:
              'repeat(2,minmax(0,1fr))',
            lg:
              'repeat(3,minmax(0,1fr))',
            xl:
              'repeat(5,minmax(0,1fr))',
          },
          gap: 2,
        }}
      >
        {Array.from(
          {
            length:
              5,
          },
        ).map(
          (
            _,
            index,
          ) => (
            <Skeleton
              key={index}
              variant="rounded"
              height={158}
            />
          ),
        )}
      </Box>
    </Stack>
  )
}

export default function
  ComplianceOperationsWorkspacePage() {
  const navigate =
    useNavigate()

  const {
    context,
    workspaceSessionKey,
  } =
    useArtySession()

  const contextRef =
    useRef(
      context,
    )

  const workspaceSessionKeyRef =
    useRef(
      workspaceSessionKey,
    )

  useEffect(
    () => {
      contextRef.current =
        context

      workspaceSessionKeyRef.current =
        workspaceSessionKey
    },
    [
      context,
      workspaceSessionKey,
    ],
  )

  const readScope =
    useCallback(
      () =>
        complianceOperationsRequestScope(
          contextRef.current,
          workspaceSessionKeyRef.current,
        ),
      [],
    )

  const activeScope =
    useMemo(
      () =>
        complianceOperationsRequestScope(
          context,
          workspaceSessionKey,
        ),
      [
        context,
        workspaceSessionKey,
      ],
    )

  const activeScopeKey =
    activeScope
      ? complianceScopeKey(
          activeScope,
        )
      : null

  const [
    overviewState,
    setOverviewState,
  ] =
    useState<{
      scopeKey: string
      value: ComplianceOperationsOverviewResponse
    } | null>(
      null,
    )

  const [
    errorState,
    setErrorState,
  ] =
    useState<{
      scopeKey: string
      message: string
    } | null>(
      null,
    )

  const [
    completedScopeKey,
    setCompletedScopeKey,
  ] =
    useState<string | null>(
      null,
    )

  const overview =
    overviewState?.scopeKey ===
      activeScopeKey
      ? overviewState.value
      : null

  const error =
    errorState?.scopeKey ===
      activeScopeKey
      ? errorState.message
      : null

  const loading =
    Boolean(
      activeScopeKey &&
      completedScopeKey !==
        activeScopeKey,
    )

  useEffect(
    () => {
      if (
        !activeScopeKey
      ) {
        return
      }

      const controller =
        new AbortController()

      let active =
        true

      void getComplianceOperationsOverview(
        readScope,
        controller.signal,
      )
        .then(
          value => {
            if (
              active &&
              !controller.signal.aborted
            ) {
              setOverviewState({
                scopeKey:
                  activeScopeKey,
                value,
              })

              setErrorState(
                null,
              )

              setCompletedScopeKey(
                activeScopeKey,
              )
            }
          },
        )
        .catch(
          caught => {
            if (
              active &&
              !controller.signal.aborted
            ) {
              setErrorState({
                scopeKey:
                  activeScopeKey,

                message:
                  caught instanceof
                    Error
                    ? caught.message
                    : 'Compliance Operations overview could not be loaded.',
              })

              setCompletedScopeKey(
                activeScopeKey,
              )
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
      activeScopeKey,
      readScope,
    ],
  )

  const reviewCategories =
    overview
      ?.changeReviewAlert
      ?.categories
      .filter(
        value =>
          changeReviewHomeCategories.has(
            value.categoryKey,
          ),
      ) ??
    []

  const reviewPendingCount =
    reviewCategories.reduce(
      (
        total,
        item,
      ) =>
        total +
        item.pendingCount,
      0,
    )

  const canActOnChanges =
    Boolean(
      overview
        ?.changeReviewAlert &&
      (
        overview
          .changeReviewAlert
          .canApprove ||
        overview
          .changeReviewAlert
          .canDecline ||
        overview
          .changeReviewAlert
          .canBulkApprove
      ),
    )

  const operatingSystems =
    overview
      ?.assets
      .operatingSystems ??
    []

  const operatingSystemDetail =
    operatingSystems.length ===
      0
      ? 'No discovered OS types available'
      : operatingSystems
          .map(
            value =>
              `${value.operatingSystem} (${value.deviceCount})`,
          )
          .join(
            ' · ',
          )

  const scrollTo =
    (
      id: string,
    ) => {
      document
        .getElementById(
          id,
        )
        ?.scrollIntoView({
          behavior:
            'smooth',
          block:
            'start',
        })
    }

  return (
    <Box
      component="main"
      aria-label="Compliance Operations overview"
      aria-busy={
        loading
      }
      sx={{
        width:
          '100%',
        maxWidth:
          1800,
        mx:
          'auto',
        px: {
          xs:
            1.5,
          sm:
            2,
          lg:
            3,
          xl:
            4,
        },
        py: {
          xs:
            2,
          md:
            3,
        },
      }}
    >
      <Stack
        spacing={2.5}
      >
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={2}
          sx={{
            alignItems: {
              xs:
                'flex-start',
              md:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <Box>
            <Typography
              variant="h4"
              component="h1"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Compliance Operations
            </Typography>

            <Typography
              variant="body1"
              color="text.secondary"
              sx={{
                mt:
                  0.5,
                maxWidth:
                  860,
              }}
            >
              Operational inventory, governed changes, findings, remediation, and vulnerability readiness for the active security context.
            </Typography>
          </Box>

          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
            }}
          >
            {context
              ?.targetOrganizationName && (
              <Chip
                label={
                  context
                    .targetOrganizationName
                }
                variant="outlined"
              />
            )}

            {activeScope && (
              <Chip
                label={
                  activeScope
                    .target
                    .kind ===
                    'ProviderSelf'
                    ? 'Provider self'
                    : (
                        context
                          ?.accessPath ===
                          'ProviderDelegated'
                          ? 'Provider delegated'
                          : 'Organization'
                      )
                }
                color="primary"
                variant="outlined"
              />
            )}
            <WorkspaceSettingsAction workspaceKey="compliance-operations" />
          </Stack>
        </Stack>

        <Paper
          variant="outlined"
          component="nav"
          aria-label="Compliance Operations workspace navigation"
          sx={{
            position:
              'sticky',
            top:
              72,
            zIndex:
              5,
            px: {
              xs:
                1,
              sm:
                1.5,
            },
            py:
              1,
            bgcolor:
              'background.paper',
          }}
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
              alignItems: {
                xs:
                  'stretch',
                sm:
                  'center',
              },
            }}
          >
            <Typography
              variant="subtitle2"
              sx={{
                px:
                  1,
                fontWeight:
                  800,
                minWidth:
                  90,
              }}
            >
              Overview
            </Typography>

            <ArtyActionButton intent="navigate"
              onClick={() =>
                navigate(
                  '/compliance/inventory',
                )
              }
              sx={{
                minHeight:
                  40,
              }}
            >
              Asset Inventory
            </ArtyActionButton>

            <ArtyActionButton intent="navigate"
              onClick={() =>
                navigate(
                  '/compliance/change-reviews',
                )
              }
              sx={{
                minHeight:
                  40,
              }}
            >
              Change Review Center
            </ArtyActionButton>

            <ArtyActionButton intent="navigate"
              onClick={() =>
                navigate(
                  '/compliance/scheduled-reviews',
                )
              }
              sx={{
                minHeight:
                  40,
              }}
            >
              Scheduled Review Center
            </ArtyActionButton>


            <ArtyActionButton intent="navigate"
              onClick={() =>
                scrollTo(
                  'compliance-findings-poam',
                )
              }
              sx={{
                minHeight:
                  40,
              }}
            >
              Findings / POA&amp;M
            </ArtyActionButton>

            <ArtyActionButton intent="navigate"
              onClick={() =>
                scrollTo(
                  'compliance-vulnerability-management',
                )
              }
              sx={{
                minHeight:
                  40,
              }}
            >
              Vulnerability Management
            </ArtyActionButton>
          </Stack>
        </Paper>

        {!activeScopeKey && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Compliance Operations is unavailable for the current workspace access path. Select an authorized direct or provider-delegated workspace.
          </Alert>
        )}

        {error && (
          <Alert
            severity="error"
            variant="outlined"
          >
            {error}
          </Alert>
        )}

        {loading && (
          <OverviewLoading />
        )}

        {overview && (
          <>
            <Box
              id="compliance-asset-inventory"
              sx={{
                scrollMarginTop:
                  150,
              }}
            >
              <Stack
                spacing={1.5}
              >
                <Box>
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    Asset Inventory
                  </Typography>

                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    Current authorized inventory posture for the active Compliance Operations target.
                  </Typography>
                </Box>

                <Box
                  sx={{
                    display:
                      'grid',
                    gridTemplateColumns: {
                      xs:
                        '1fr',
                      sm:
                        'repeat(2,minmax(0,1fr))',
                      lg:
                        'repeat(3,minmax(0,1fr))',
                      xl:
                        'repeat(5,minmax(0,1fr))',
                    },
                    gap:
                      2,
                  }}
                >
                  <MetricTile
                    label="Total Users"
                    value={
                      metricValue(
                        overview
                          .assets
                          .totalUsers,
                      )
                    }
                    detail="Canonical users visible in this target"
                  />

                  <MetricTile
                    label="Privileged Users"
                    value={
                      metricValue(
                        overview
                          .assets
                          .distinctPrivilegedUsers,
                      )
                    }
                    detail="Distinct users with privileged assignments"
                  />

                  <MetricTile
                    label="Devices"
                    value={
                      metricValue(
                        overview
                          .assets
                          .totalDevices,
                      )
                    }
                    detail={
                      operatingSystemDetail
                    }
                  />

                  <MetricTile
                    label="Software"
                    value={
                      metricValue(
                        overview
                          .assets
                          .totalSoftwareProducts,
                      )
                    }
                    detail="Discovered canonical software products"
                  />

                  <MetricTile
                    label="Service Accounts"
                    value={
                      metricValue(
                        overview
                          .assets
                          .confirmedServiceAccounts,
                      )
                    }
                    detail={
                      overview
                        .assets
                        .candidateServiceAccounts ===
                        null
                        ? 'Candidate count restricted'
                        : `${overview.assets.candidateServiceAccounts.toLocaleString()} candidates awaiting or retaining classification`
                    }
                  />
                </Box>

                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  Current as of: {
                    formatDate(
                      overview.currentAsOfUtc,
                    )
                  }
                </Typography>
              </Stack>
            </Box>

            {canActOnChanges &&
              reviewPendingCount >
                0 && (
              <Alert
                severity="warning"
                variant="outlined"
                role="status"
              >
                <Stack
                  spacing={1}
                >
                  <Typography
                    variant="subtitle2"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    {reviewPendingCount.toLocaleString()} inventory changes require review
                  </Typography>

                  <Typography
                    variant="body2"
                  >
                    Authorized approvers have pending User, Device, Software, or Privileged User changes to review.
                  </Typography>

                  <Stack
                    direction="row"
                    spacing={1}
                    useFlexGap
                    sx={{
                      flexWrap:
                        'wrap',
                    }}
                  >
                    {reviewCategories.map(
                      category => (
                        <Chip
                          key={
                            category.categoryKey
                          }
                          size="small"
                          label={
                            `${
                              categoryLabels[
                                category.categoryKey
                              ] ??
                              category.categoryKey
                            }: ${category.pendingCount}`
                          }
                        />
                      ),
                    )}
                  </Stack>

                  {overview
                    .changeReviewAlert
                    ?.oldestPendingAtUtc && (
                    <Typography
                      variant="caption"
                    >
                      Oldest pending change: {
                        formatDate(
                          overview
                            .changeReviewAlert
                            .oldestPendingAtUtc,
                        )
                      }
                    </Typography>
                  )}
                </Stack>
              </Alert>
            )}

            <Box
              id="compliance-findings-poam"
              sx={{
                scrollMarginTop:
                  150,
              }}
            >
              <Stack
                spacing={1.5}
              >
                <Stack
                  direction={{
                    xs:
                      'column',
                    sm:
                      'row',
                  }}
                  spacing={1.5}
                  sx={{
                    justifyContent:
                      'space-between',
                    alignItems: {
                      xs:
                        'flex-start',
                      sm:
                        'center',
                    },
                  }}
                >
                  <Box>
                    <Typography
                      variant="h6"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      Findings / POA&amp;M
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      Current target-level findings and remediation posture.
                    </Typography>
                  </Box>

                  {(
                    overview
                      .capabilities
                      .canViewFindings ||
                    overview
                      .capabilities
                      .canViewPoam
                  ) && (
                    <ArtyActionButton intent="open"
                      variant="outlined"
                      onClick={() =>
                        navigate(
                          '/findings',
                        )
                      }
                    >
                      Open Findings / POA&amp;M
                    </ArtyActionButton>
                  )}
                </Stack>

                {(
                  overview
                    .capabilities
                    .canViewFindings ||
                  overview
                    .capabilities
                    .canViewPoam
                ) ? (
                  <Box
                    sx={{
                      display:
                        'grid',
                      gridTemplateColumns: {
                        xs:
                          '1fr',
                        md:
                          'repeat(2,minmax(0,1fr))',
                      },
                      gap:
                        2,
                    }}
                  >
                    {overview.findings && (
                      <Card
                        variant="outlined"
                      >
                        <CardContent>
                          <Stack
                            spacing={1.5}
                          >
                            <Typography
                              variant="subtitle1"
                              sx={{
                                fontWeight:
                                  800,
                              }}
                            >
                              Findings
                            </Typography>

                            <Box
                              sx={{
                                display:
                                  'grid',
                                gridTemplateColumns:
                                  'repeat(2,minmax(0,1fr))',
                                gap:
                                  1.5,
                              }}
                            >
                              <MetricTile
                                label="Active"
                                value={
                                  overview
                                    .findings
                                    .activeCount
                                }
                                detail="Open target findings"
                              />

                              <MetricTile
                                label="Automated"
                                value={
                                  overview
                                    .findings
                                    .automatedActiveCount
                                }
                                detail="Active Compliance Operations automation findings"
                              />

                              <MetricTile
                                label="Assigned"
                                value={
                                  overview
                                    .findings
                                    .assignedActiveCount
                                }
                                detail="Active findings with ownership"
                              />

                              <MetricTile
                                label="Closed"
                                value={
                                  overview
                                    .findings
                                    .closedCount
                                }
                                detail="Closed target findings"
                              />
                            </Box>
                          </Stack>
                        </CardContent>
                      </Card>
                    )}

                    {overview.poam && (
                      <Card
                        variant="outlined"
                      >
                        <CardContent>
                          <Stack
                            spacing={1.5}
                          >
                            <Typography
                              variant="subtitle1"
                              sx={{
                                fontWeight:
                                  800,
                              }}
                            >
                              POA&amp;M
                            </Typography>

                            <Box
                              sx={{
                                display:
                                  'grid',
                                gridTemplateColumns:
                                  'repeat(2,minmax(0,1fr))',
                                gap:
                                  1.5,
                              }}
                            >
                              <MetricTile
                                label="Active Plans"
                                value={
                                  overview
                                    .poam
                                    .activePlanCount
                                }
                                detail="Current remediation plans"
                              />

                              <MetricTile
                                label="Active Items"
                                value={
                                  overview
                                    .poam
                                    .activeItemCount
                                }
                                detail="Open remediation items"
                              />

                              <MetricTile
                                label="Overdue"
                                value={
                                  overview
                                    .poam
                                    .overdueItemCount
                                }
                                detail="Items past target completion"
                              />

                              <MetricTile
                                label="Closed"
                                value={
                                  overview
                                    .poam
                                    .closedItemCount
                                }
                                detail="Closed remediation items"
                              />
                            </Box>

                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              Next target completion: {
                                formatDate(
                                  overview
                                    .poam
                                    .nextTargetCompletionAtUtc,
                                )
                              }
                            </Typography>
                          </Stack>
                        </CardContent>
                      </Card>
                    )}
                  </Box>
                ) : (
                  <Alert
                    severity="info"
                    variant="outlined"
                  >
                    Findings and POA&amp;M visibility is not included in the current Compliance Operations permission set.
                  </Alert>
                )}
              </Stack>
            </Box>

            <Divider />

            <Box
              id="compliance-vulnerability-management"
              sx={{
                scrollMarginTop:
                  150,
              }}
            >
              <Stack
                spacing={1.5}
              >
                <Box>
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    Vulnerability Management
                  </Typography>

                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    Vulnerability tracking remains permission-aware and does not infer security findings from unrelated inventory data.
                  </Typography>
                </Box>

                {overview
                  .capabilities
                  .canViewVulnerability &&
                overview.vulnerability ? (
                  <Alert
                    severity={
                      overview
                        .vulnerability
                        .isAvailable
                        ? 'success'
                        : 'info'
                    }
                    variant="outlined"
                  >
                    <Stack
                      spacing={0.75}
                    >
                      <Typography
                        variant="subtitle2"
                        sx={{
                          fontWeight:
                            800,
                        }}
                      >
                        {
                          overview
                            .vulnerability
                            .state
                        }
                      </Typography>

                      <Typography
                        variant="body2"
                      >
                        {
                          overview
                            .vulnerability
                            .message
                        }
                      </Typography>
                    </Stack>
                  </Alert>
                ) : (
                  <Alert
                    severity="info"
                    variant="outlined"
                  >
                    Vulnerability Management is not visible in the current Compliance Operations permission set.
                  </Alert>
                )}
              </Stack>
            </Box>

            <Typography
              variant="caption"
              color="text.secondary"
            >
              Overview evaluated: {
                formatDate(
                  overview.evaluatedAtUtc,
                )
              }
            </Typography>
          </>
        )}
      </Stack>
    </Box>
  )
}
