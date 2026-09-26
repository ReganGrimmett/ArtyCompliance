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
  Divider,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useParams,
} from 'react-router-dom'

import {
  artyPermissions,
} from '../../auth/permissions'

import {
  getFindingDetail,
  getFindingHistory,
  getFindingLinks,
  type FindingDetail,
  type FindingHistoryItem,
  type FindingLink,
} from '../../services/api/findingsWorkspace'

import {
  useComplianceWorkspace,
} from '../compliance/context/ComplianceOperationsWorkspaceContext'

import {
  FindingConnectedWorkPanel,
} from './components/workspace/FindingsPoamRelationshipPanels'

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
FindingDetailWorkspacePage() {
  const navigate =
    useNavigate()

  const {
    findingId,
  } =
    useParams<{
      findingId:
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
            .findingView,
        ),
    )

  const [
    finding,
    setFinding,
  ] =
    useState<
      FindingDetail |
      null
    >(
      null,
    )

  const [
    links,
    setLinks,
  ] =
    useState<
      FindingLink[]
    >(
      [],
    )

  const [
    history,
    setHistory,
  ] =
    useState<
      FindingHistoryItem[]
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
        !findingId ||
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
        getFindingDetail(
          organizationId,
          findingId,
          controller.signal,
        ),
        getFindingLinks(
          organizationId,
          findingId,
          controller.signal,
        ),
        getFindingHistory(
          organizationId,
          findingId,
          controller.signal,
        ),
      ])
        .then(
          (
            [
              findingValue,
              linkValues,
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

            setFinding(
              findingValue,
            )
            setLinks(
              linkValues,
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
                'Unable to load the authorized Finding detail.',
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
      findingId,
      organizationId,
      runtime.refreshVersion,
    ],
  )

  const displayFinding =
    loadedOrganizationId ===
      organizationId &&
    finding?.id ===
      findingId
      ? finding
      : null

  if (!canRead) {
    return (
      <Alert
        severity="info"
      >
        You do not have permission to view this Finding.
      </Alert>
    )
  }

  return (
    <Stack
      spacing={2.5}
    >
      <Breadcrumbs
        aria-label="Finding breadcrumb"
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
                '/compliance/findings?view=findings',
              )
          }
        >
          Findings / POA&M
        </Button>

        <Typography
          color="text.primary"
        >
          {finding
            ?.referenceCode ??
            'Finding'}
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
        !displayFinding && (
        <Alert
          severity="info"
        >
          Loading Finding.
        </Alert>
      )}

      {displayFinding && (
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
                {displayFinding.referenceCode}
              </Typography>

              <Typography
                variant="h6"
              >
                {displayFinding.title}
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
                  displayFinding
                    .lifecycleState
                }
              />

              <Chip
                label={
                  displayFinding
                    .severityKey ??
                  'Severity not set'
                }
                variant="outlined"
              />

              {displayFinding
                .isArchived && (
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
                spacing={2}
              >
                <Typography
                  variant="h6"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Finding
                </Typography>

                <Typography
                  variant="body1"
                  sx={{
                    whiteSpace:
                      'pre-wrap',
                  }}
                >
                  {displayFinding.statement}
                </Typography>

                {displayFinding.impact && (
                  <>
                    <Divider />
                    <Typography
                      variant="subtitle2"
                    >
                      Impact
                    </Typography>
                    <Typography
                      sx={{
                        whiteSpace:
                          'pre-wrap',
                      }}
                    >
                      {displayFinding.impact}
                    </Typography>
                  </>
                )}

                {displayFinding
                  .recommendation && (
                  <>
                    <Divider />
                    <Typography
                      variant="subtitle2"
                    >
                      Recommendation
                    </Typography>
                    <Typography
                      sx={{
                        whiteSpace:
                          'pre-wrap',
                      }}
                    >
                      {displayFinding.recommendation}
                    </Typography>
                  </>
                )}

                <Divider />

                <Stack
                  direction={{
                    xs:
                      'column',
                    sm:
                      'row',
                  }}
                  spacing={2}
                  useFlexGap
                  sx={{
                    flexWrap:
                      'wrap',
                  }}
                >
                  <Typography>
                    Type: {displayFinding.findingTypeKey}
                  </Typography>

                  <Typography>
                    Source: {displayFinding.sourceType}
                  </Typography>

                  <Typography>
                    Updated: {dateLabel(
                      displayFinding.updatedAtUtc ??
                      displayFinding.createdAtUtc,
                    )}
                  </Typography>

                  {displayFinding
                    .assessmentId && (
                    <Button
                      variant="outlined"
                      onClick={
                        () =>
                          navigate(
                            `/assessments/${displayFinding.assessmentId}`,
                          )
                      }
                    >
                      Open Assessment
                    </Button>
                  )}
                </Stack>
              </Stack>
            </CardContent>
          </Card>

          {displayFinding && (
            <FindingConnectedWorkPanel
              organizationId={
                organizationId ??
                ''
              }
              findingId={
                displayFinding.id
              }
            />
          )}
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
                  Relationships
                </Typography>

                {links.length ===
                  0 && (
                  <Typography
                    color="text.secondary"
                  >
                    No canonical Finding relationships are recorded.
                  </Typography>
                )}

                {links.map(
                  link => (
                    <Stack
                      key={
                        link.id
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
                        alignItems: {
                          sm:
                            'center',
                        },
                        justifyContent:
                          'space-between',
                      }}
                    >
                      <Stack>
                        <Typography
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {link.linkType}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          {link.relationshipType}
                          {link.targetStableKey
                            ? ` · ${link.targetStableKey}`
                            : ''}
                        </Typography>

                        {link.notes && (
                          <Typography
                            variant="body2"
                          >
                            {link.notes}
                          </Typography>
                        )}
                      </Stack>

                      {link.linkType ===
                        'ComplianceDevice' && (
                        <Button
                          variant="outlined"
                          onClick={
                            () =>
                              navigate(
                                `/compliance/inventory/devices/${link.targetId}`,
                              )
                          }
                        >
                          Open Device
                        </Button>
                      )}

                      {link.linkType ===
                        'Artifact' && (
                        <Button
                          variant="outlined"
                          onClick={
                            () =>
                              navigate(
                                `/artifacts/${link.targetId}`,
                              )
                          }
                        >
                          Open Artifact
                        </Button>
                      )}
                    </Stack>
                  ),
                )}
              </Stack>
            </CardContent>
          </Card>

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
                    No Finding history is available.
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
                          {event.fromState &&
                          event.toState
                            ? `${event.fromState} → ${event.toState} · `
                            : ''}
                          {dateLabel(
                            event.createdAtUtc,
                          )}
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
