import {
  useEffect,
  useState,
  type ReactNode,
} from 'react'

import {
  Alert,
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
} from 'react-router-dom'

import {
  useComplianceWorkspace,
} from '../../../compliance/context/ComplianceOperationsWorkspaceContext'

import {
  getFindingRelationships,
  getPoamRelationships,
  type FindingRelationshipsResponse,
  type PoamRelationshipsResponse,
} from '../../../../services/api/findingsPoamRelationships'

function dateLabel(
  value: string | null,
) {
  if (!value) {
    return 'No due date'
  }

  const parsed =
    new Date(
      value,
    )

  return Number.isNaN(
    parsed.getTime(),
  )
    ? 'No due date'
    : parsed.toLocaleDateString()
}

function SectionTitle(
  props: {
    children: ReactNode
    count: number
  },
) {
  return (
    <Stack
      direction="row"
      spacing={1}
      sx={{
        alignItems:
          'center',
      }}
    >
      <Typography
        variant="subtitle1"
        sx={{
          fontWeight:
            800,
        }}
      >
        {props.children}
      </Typography>

      <Chip
        size="small"
        variant="outlined"
        label={
          props.count
        }
      />
    </Stack>
  )
}

export function FindingConnectedWorkPanel(
  props: {
    organizationId: string
    findingId: string
  },
) {
  const navigate =
    useNavigate()

  const runtime =
    useComplianceWorkspace()

  const key =
    `${props.organizationId}:${props.findingId}`

  const [
    state,
    setState,
  ] =
    useState<
      {
        key: string
        data: FindingRelationshipsResponse | null
        error: string | null
      } |
      null
    >(
      null,
    )

  useEffect(
    () => {
      if (
        !props.organizationId ||
        !props.findingId
      ) {
        return
      }

      const controller =
        new AbortController()

      void getFindingRelationships(
        props.organizationId,
        props.findingId,
        controller.signal,
      )
        .then(
          data => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setState({
                key,
                data,
                error:
                  null,
              })
            }
          },
        )
        .catch(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setState({
                key,
                data:
                  null,
                error:
                  'Unable to load connected work.',
              })
            }
          },
        )

      return () => {
        controller.abort()
      }
    },
    [
      key,
      props.findingId,
      props.organizationId,
      runtime.refreshVersion,
    ],
  )

  const current =
    state?.key ===
      key
      ? state
      : null

  return (
    <Card
      variant="outlined"
    >
      <CardContent>
        <Stack
          spacing={2}
        >
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                800,
            }}
          >
            Connected Work
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Canonical remediation, governance, and asset relationships for this Finding.
          </Typography>

          {!current && (
            <Alert
              severity="info"
            >
              Loading connected work.
            </Alert>
          )}

          {current?.error && (
            <Alert
              severity="error"
            >
              {current.error}
            </Alert>
          )}

          {current?.data && (
            <>
              <SectionTitle
                count={
                  current
                    .data
                    .changeReviews
                    .length
                }
              >
                Change Reviews
              </SectionTitle>

              {current
                .data
                .changeReviews
                .map(
                  review => (
                    <Stack
                      key={
                        review.id
                      }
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
                      <Stack>
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {review.friendlyNumber}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {review.title} · {review.status}
                        </Typography>
                      </Stack>

                      <Button
                        variant="outlined"
                        onClick={
                          () =>
                            navigate(
                              `/compliance/change-reviews/${review.id}`,
                            )
                        }
                      >
                        Open Change Review
                      </Button>
                    </Stack>
                  ),
                )}

              <Divider />

              <SectionTitle
                count={
                  current
                    .data
                    .tasks
                    .length
                }
              >
                Tasks
              </SectionTitle>

              {current
                .data
                .tasks
                .map(
                  task => (
                    <Stack
                      key={
                        task.id
                      }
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
                      <Stack>
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {task.workItemKey}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {task.title} · {task.status} · {task.priority} · {dateLabel(task.dueAtUtc)}
                        </Typography>
                      </Stack>

                      <Button
                        variant="outlined"
                        onClick={
                          () =>
                            navigate(
                              `/compliance/tasks/${task.id}`,
                            )
                        }
                      >
                        Open Task
                      </Button>
                    </Stack>
                  ),
                )}

              <Divider />

              <SectionTitle
                count={
                  current
                    .data
                    .poams
                    .length
                }
              >
                POA&amp;M
              </SectionTitle>

              {current
                .data
                .poams
                .map(
                  poam => (
                    <Stack
                      key={
                        poam.itemId
                      }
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
                      <Stack>
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {poam.planKey}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {poam.planTitle} · {poam.planStatus}
                        </Typography>

                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Item: {poam.itemTitle} · {poam.itemStatus}
                        </Typography>
                      </Stack>

                      <Button
                        variant="outlined"
                        onClick={
                          () =>
                            navigate(
                              `/compliance/findings/poam/${poam.planId}`,
                            )
                        }
                      >
                        Open POA&amp;M
                      </Button>
                    </Stack>
                  ),
                )}

              <Divider />

              <SectionTitle
                count={
                  current
                    .data
                    .devices
                    .length
                }
              >
                Assets
              </SectionTitle>

              {current
                .data
                .devices
                .map(
                  device => (
                    <Stack
                      key={
                        device.deviceId
                      }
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
                      <Stack>
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {device.displayName}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {device.hostName ??
                            'Hostname not available'}
                          {' · '}
                          {device.operatingSystem ??
                            'OS not available'}
                        </Typography>
                      </Stack>

                      <Button
                        variant="outlined"
                        onClick={
                          () =>
                            navigate(
                              `/compliance/inventory/devices/${device.deviceId}`,
                            )
                        }
                      >
                        Open Device
                      </Button>
                    </Stack>
                  ),
                )}

              {current.data.changeReviews.length ===
                0 &&
                current.data.tasks.length ===
                  0 &&
                current.data.poams.length ===
                  0 &&
                current.data.devices.length ===
                  0 && (
                <Typography
                  color="text.secondary"
                >
                  No connected governance or remediation work is currently recorded.
                </Typography>
              )}
            </>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}

export function PoamConnectedWorkPanel(
  props: {
    organizationId: string
    planId: string
  },
) {
  const navigate =
    useNavigate()

  const runtime =
    useComplianceWorkspace()

  const key =
    `${props.organizationId}:${props.planId}`

  const [
    state,
    setState,
  ] =
    useState<
      {
        key: string
        data: PoamRelationshipsResponse | null
        error: string | null
      } |
      null
    >(
      null,
    )

  useEffect(
    () => {
      if (
        !props.organizationId ||
        !props.planId
      ) {
        return
      }

      const controller =
        new AbortController()

      void getPoamRelationships(
        props.organizationId,
        props.planId,
        controller.signal,
      )
        .then(
          data => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setState({
                key,
                data,
                error:
                  null,
              })
            }
          },
        )
        .catch(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setState({
                key,
                data:
                  null,
                error:
                  'Unable to load connected work.',
              })
            }
          },
        )

      return () => {
        controller.abort()
      }
    },
    [
      key,
      props.organizationId,
      props.planId,
      runtime.refreshVersion,
    ],
  )

  const current =
    state?.key ===
      key
      ? state
      : null

  return (
    <Card
      variant="outlined"
    >
      <CardContent>
        <Stack
          spacing={2}
        >
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                800,
            }}
          >
            Connected Work
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Canonical Change Reviews, Tasks, and Findings associated with this POA&amp;M plan.
          </Typography>

          {!current && (
            <Alert
              severity="info"
            >
              Loading connected work.
            </Alert>
          )}

          {current?.error && (
            <Alert
              severity="error"
            >
              {current.error}
            </Alert>
          )}

          {current?.data && (
            <>
              <SectionTitle
                count={
                  current
                    .data
                    .changeReviews
                    .length
                }
              >
                Change Reviews
              </SectionTitle>

              {current
                .data
                .changeReviews
                .map(
                  review => (
                    <Stack
                      key={
                        review.id
                      }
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
                      <Stack>
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {review.friendlyNumber}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {review.title} · {review.status}
                        </Typography>
                      </Stack>

                      <Button
                        variant="outlined"
                        onClick={
                          () =>
                            navigate(
                              `/compliance/change-reviews/${review.id}`,
                            )
                        }
                      >
                        Open Change Review
                      </Button>
                    </Stack>
                  ),
                )}

              <Divider />

              <SectionTitle
                count={
                  current
                    .data
                    .tasks
                    .length
                }
              >
                Tasks
              </SectionTitle>

              {current
                .data
                .tasks
                .map(
                  task => (
                    <Stack
                      key={
                        task.id
                      }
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
                      <Stack>
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {task.workItemKey}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {task.title} · {task.status} · {task.priority}
                        </Typography>
                      </Stack>

                      <Button
                        variant="outlined"
                        onClick={
                          () =>
                            navigate(
                              `/compliance/tasks/${task.id}`,
                            )
                        }
                      >
                        Open Task
                      </Button>
                    </Stack>
                  ),
                )}

              <Divider />

              <SectionTitle
                count={
                  current
                    .data
                    .findings
                    .length
                }
              >
                Findings
              </SectionTitle>

              {current
                .data
                .findings
                .map(
                  finding => (
                    <Stack
                      key={
                        `${finding.findingId}:${finding.poamItemId}`
                      }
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
                      <Stack>
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {finding.referenceCode}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {finding.title} · {finding.lifecycleState}
                        </Typography>

                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          POA&amp;M item: {finding.poamItemTitle}
                        </Typography>
                      </Stack>

                      <Button
                        variant="outlined"
                        onClick={
                          () =>
                            navigate(
                              `/compliance/findings/finding/${finding.findingId}`,
                            )
                        }
                      >
                        Open Finding
                      </Button>
                    </Stack>
                  ),
                )}

              {current.data.changeReviews.length ===
                0 &&
                current.data.tasks.length ===
                  0 &&
                current.data.findings.length ===
                  0 && (
                <Typography
                  color="text.secondary"
                >
                  No connected governance or remediation work is currently recorded.
                </Typography>
              )}
            </>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
