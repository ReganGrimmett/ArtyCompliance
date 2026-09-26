import {
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Breadcrumbs,
  Button,
  Card,
  CardContent,
  Chip,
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
  getPoamHistory,
  getPoamItems,
  getPoamPlan,
  type PoamHistoryItem,
  type PoamItem,
  type PoamPlanDetail,
} from '../../../../services/api/poamWorkspace'

import {
  useComplianceWorkspace,
} from '../../../compliance/context/ComplianceOperationsWorkspaceContext'

import {
  PoamConnectedWorkPanel,
} from '../../../findings/components/workspace/FindingsPoamRelationshipPanels'

function dateLabel(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return 'Not available'
  }

  const parsed =
    new Date(
      value,
    )

  return Number.isNaN(
    parsed.getTime(),
  )
    ? 'Not available'
    : parsed.toLocaleString()
}

export default function
POAMDetailWorkspacePage() {
  const navigate =
    useNavigate()

  const {
    planId,
  } =
    useParams<{
      planId:
        string
    }>()

  const runtime =
    useComplianceWorkspace()

  const organizationId =
    runtime.scope
      ?.targetOrganizationId ??
    null

  const canRead =
    Boolean(
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .complianceWorkspaceView,
        ) &&
      runtime.scope
        ?.permissions
        .includes(
          artyPermissions
            .poamView,
        ),
    )

  const [
    plan,
    setPlan,
  ] =
    useState<
      PoamPlanDetail |
      null
    >(
      null,
    )

  const [
    items,
    setItems,
  ] =
    useState<
      PoamItem[]
    >(
      [],
    )

  const [
    history,
    setHistory,
  ] =
    useState<
      PoamHistoryItem[]
    >(
      [],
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

  const [
    loadedOrganizationId,
    setLoadedOrganizationId,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  useEffect(
    () => {
      if (
        !organizationId ||
        !planId ||
        !canRead
      ) {
        return
      }

      const controller =
        new AbortController()

      void Promise.resolve().then(
        () => {
          if (
            !controller
              .signal
              .aborted
          ) {
            setError(
              null,
            )
          }
        },
      )

      void Promise.all([
        getPoamPlan(
          organizationId,
          planId,
          controller.signal,
        ),
        getPoamItems(
          organizationId,
          planId,
          false,
          controller.signal,
        ),
        getPoamHistory(
          organizationId,
          planId,
          controller.signal,
        ),
      ])
        .then(
          (
            [
              planValue,
              itemValues,
              historyValues,
            ],
          ) => {
            if (
              controller
                .signal
                .aborted
            ) {
              return
            }

            setPlan(
              planValue,
            )
            setItems(
              itemValues,
            )
            setHistory(
              historyValues,
            )

            setLoadedOrganizationId(
              organizationId,
            )
          },
        )
        .catch(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setError(
                'Unable to load the authorized POA&M detail.',
              )
            }
          },
        )

      return () => {
        controller.abort()
      }
    },
    [
      canRead,
      organizationId,
      planId,
      runtime.refreshVersion,
    ],
  )

  const displayPlan =
    loadedOrganizationId ===
      organizationId &&
    plan?.id ===
      planId
      ? plan
      : null

  if (!canRead) {
    return (
      <Alert
        severity="info"
      >
        You do not have permission to view this POA&M record.
      </Alert>
    )
  }

  return (
    <Stack
      spacing={2.5}
    >
      <Breadcrumbs
        aria-label="POA&M breadcrumb"
      >
        <Button
          variant="text"
          onClick={
            () =>
              navigate(
                '/compliance',
              )
          }
        >
          Compliance Operations
        </Button>

        <Button
          variant="text"
          onClick={
            () =>
              navigate(
                '/compliance/findings?view=poam',
              )
          }
        >
          Findings / POA&M
        </Button>

        <Typography
          color="text.primary"
        >
          {plan
            ?.planKey ??
            'POA&M'}
        </Typography>
      </Breadcrumbs>

      {error && (
        <Alert
          severity="error"
        >
          {error}
        </Alert>
      )}

      {!error &&
        !displayPlan && (
        <Alert
          severity="info"
        >
          Loading POA&M.
        </Alert>
      )}

      {displayPlan && (
        <>
          <Stack
            direction={{
              xs:
                'column',
              md:
                'row',
            }}
            spacing={1.5}
            useFlexGap
            sx={{
              justifyContent:
                'space-between',
              alignItems: {
                xs:
                  'stretch',
                md:
                  'center',
              },
            }}
          >
            <Stack
              spacing={0.5}
            >
              <Typography
                variant="h4"
                sx={{
                  fontWeight:
                    800,
                }}
              >
                {displayPlan.planKey}
              </Typography>

              <Typography
                variant="h6"
              >
                {displayPlan.title}
              </Typography>
            </Stack>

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
                  displayPlan.status
                }
              />

              <Chip
                label={
                  displayPlan.purposeKey
                }
                variant="outlined"
              />

              {displayPlan.isArchived && (
                <Chip
                  label="Archived"
                  variant="outlined"
                />
              )}
            </Stack>
          </Stack>

          <Card
            variant="outlined"
          >
            <CardContent>
              <Stack
                spacing={1.5}
              >
                <Typography
                  variant="h6"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Plan Summary
                </Typography>

                <Typography>
                  Compliance level: {displayPlan.complianceLevelKey ?? 'Not specified'}
                </Typography>

                <Typography>
                  Assessment track: {displayPlan.assessmentTrackKey ?? 'Not specified'}
                </Typography>

                <Typography>
                  Closeout due: {dateLabel(displayPlan.closeoutDueAtUtc)}
                </Typography>

                <Typography>
                  Last updated: {dateLabel(displayPlan.updatedAtUtc ?? displayPlan.createdAtUtc)}
                </Typography>

                <Button
                  variant="outlined"
                  sx={{
                    alignSelf:
                      'flex-start',
                  }}
                  onClick={
                    () =>
                      navigate(
                        `/assessments/${displayPlan.assessmentId}`,
                      )
                  }
                >
                  Open Assessment
                </Button>
              </Stack>
            </CardContent>
          </Card>

          <Card
            variant="outlined"
          >
            <CardContent>
              <Stack
                spacing={1.5}
              >
                <Typography
                  variant="h6"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Remediation Items
                </Typography>

                {items.length ===
                  0 && (
                  <Typography
                    color="text.secondary"
                  >
                    No active remediation items are recorded for this displayPlan.
                  </Typography>
                )}

                {items.map(
                  item => (
                    <Card
                      key={
                        item.id
                      }
                      variant="outlined"
                    >
                      <CardContent>
                        <Stack
                          spacing={1}
                        >
                          <Stack
                            direction={{
                              xs:
                                'column',
                              sm:
                                'row',
                            }}
                            spacing={1}
                            useFlexGap
                            sx={{
                              justifyContent:
                                'space-between',
                              alignItems: {
                                sm:
                                  'center',
                              },
                            }}
                          >
                            <Typography
                              sx={{
                                fontWeight:
                                  800,
                              }}
                            >
                              {item.title}
                            </Typography>

                            <Chip
                              label={
                                item.status
                              }
                              size="small"
                            />
                          </Stack>

                          <Typography>
                            {item.deficiency}
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            Remediation: {item.remediationPlan}
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            Responsible party: {item.responsibleParty ?? 'Not assigned'}
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            Target completion: {dateLabel(item.targetCompletionDateUtc)}
                          </Typography>

                          {item.findingId && (
                            <Button
                              variant="outlined"
                              sx={{
                                alignSelf:
                                  'flex-start',
                              }}
                              onClick={
                                () =>
                                  navigate(
                                    `/compliance/findings/finding/${item.findingId}`,
                                  )
                              }
                            >
                              Open Linked Finding
                            </Button>
                          )}
                        </Stack>
                      </CardContent>
                    </Card>
                  ),
                )}
              </Stack>
            </CardContent>
          </Card>

          {displayPlan && (
            <PoamConnectedWorkPanel
              organizationId={
                organizationId ??
                ''
              }
              planId={
                displayPlan.id
              }
            />
          )}
          <Card
            variant="outlined"
          >
            <CardContent>
              <Stack
                spacing={1.25}
              >
                <Typography
                  variant="h6"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Audit History
                </Typography>

                {history.length ===
                  0 && (
                  <Typography
                    color="text.secondary"
                  >
                    No POA&M history is available.
                  </Typography>
                )}

                {history
                  .slice()
                  .reverse()
                  .map(
                    event => (
                      <Stack
                        key={
                          event.id
                        }
                        spacing={0.25}
                      >
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {event.action}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {event.entityType} · {dateLabel(event.createdAtUtc)}
                        </Typography>
                      </Stack>
                    ),
                  )}
              </Stack>
            </CardContent>
          </Card>
        </>
      )}
    </Stack>
  )
}
