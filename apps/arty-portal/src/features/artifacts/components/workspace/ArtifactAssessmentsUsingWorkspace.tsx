import {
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
  FormControl,
  InputLabel,
  MenuItem,
  Select,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from '@mui/material'

import FileDownloadRoundedIcon from '@mui/icons-material/FileDownloadRounded'
import OpenInNewRoundedIcon from '@mui/icons-material/OpenInNewRounded'

import {
  useNavigate,
} from 'react-router-dom'

import type {
  OrganizationArtifactAssessmentUse,
} from '../../../../services/api/organizationArtifacts'

import {
  artifactAssessmentUsageAll,
  buildArtifactAssessmentUsageSummary,
  downloadArtifactAssessmentUsageExcel,
  filterArtifactAssessmentUses,
} from '../../models/artifactAssessmentUsageModel'

type Props = {
  artifactName: string
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[]
}

function formatDate(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return '—'
  }

  const parsed =
    new Date(value)

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return value
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      year:
        'numeric',
      month:
        'short',
      day:
        'numeric',
    },
  ).format(
    parsed,
  )
}

function formatDateTime(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return '—'
  }

  const parsed =
    new Date(value)

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return value
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      year:
        'numeric',
      month:
        'short',
      day:
        'numeric',
      hour:
        'numeric',
      minute:
        '2-digit',
    },
  ).format(
    parsed,
  )
}

function uniqueValues(
  values:
    readonly (
      string |
      null |
      undefined
    )[],
) {
  return [
    ...new Set(
      values
        .map(
          value =>
            value?.trim(),
        )
        .filter(
          (
            value,
          ): value is string =>
            Boolean(value),
        ),
    ),
  ].sort(
    (
      left,
      right,
    ) =>
      left.localeCompare(
        right,
      ),
  )
}

function SummaryMetric(
  props: {
    label: string
    value:
      string |
      number
    description: string
  },
) {
  return (
    <Box
      sx={{
        minWidth:
          0,
        p:
          2,
        border:
          1,
        borderColor:
          'divider',
        borderRadius:
          2,
        bgcolor:
          'background.default',
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          mb:
            0.5,
          fontWeight:
            700,
        }}
      >
        {props.label}
      </Typography>

      <Typography
        variant="h5"
        sx={{
          fontWeight:
            850,
          lineHeight:
            1.15,
        }}
      >
        {props.value}
      </Typography>

      <Typography
        variant="caption"
        color="text.secondary"
      >
        {props.description}
      </Typography>
    </Box>
  )
}

function Breakdown(
  props: {
    label: string
    values:
      Record<string, number>
  },
) {
  const entries =
    Object.entries(
      props.values,
    )

  return (
    <Stack
      spacing={0.75}
      sx={{
        minWidth:
          0,
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          fontWeight:
            750,
        }}
      >
        {props.label}
      </Typography>

      <Stack
        direction="row"
        spacing={0.75}
        useFlexGap
        sx={{
          flexWrap:
            'wrap',
        }}
      >
        {entries.length ===
          0 ? (
          <Typography
            variant="caption"
            color="text.secondary"
          >
            None
          </Typography>
        ) : (
          entries.map(
            (
              [
                value,
                count,
              ],
            ) => (
              <Chip
                key={
                  value
                }
                size="small"
                variant="outlined"
                label={
                  `${value} (${count})`
                }
              />
            ),
          )
        )}
      </Stack>
    </Stack>
  )
}

function PrimaryResources(
  props: {
    usage:
      OrganizationArtifactAssessmentUse
  },
) {
  const resources =
    props.usage
      .primaryResources ??
    []

  if (
    resources.length ===
    0
  ) {
    return (
      <Typography
        variant="body2"
        color="text.secondary"
      >
        —
      </Typography>
    )
  }

  return (
    <Stack spacing={0.75}>
      {resources.map(
        resource => {
          const displayName =
            resource.displayName
              ?.trim()

          return (
            <Box
              key={
                resource.assignmentId
              }
            >
              {displayName && (
                <Typography
                  variant="body2"
                  sx={{
                    fontWeight:
                      700,
                  }}
                >
                  {displayName}
                </Typography>
              )}

              <Typography
                variant={
                  displayName
                    ? 'caption'
                    : 'body2'
                }
                color={
                  displayName
                    ? 'text.secondary'
                    : 'text.primary'
                }
                sx={{
                  fontWeight:
                    displayName
                      ? 500
                      : 650,
                }}
              >
                {resource.roleName}
              </Typography>
            </Box>
          )
        },
      )}
    </Stack>
  )
}

export default function ArtifactAssessmentsUsingWorkspace(
  props: Props,
) {
  const navigate =
    useNavigate()

  const [
    search,
    setSearch,
  ] =
    useState('')

  const [
    assessmentType,
    setAssessmentType,
  ] =
    useState(
      artifactAssessmentUsageAll,
    )

  const [
    assessmentStatus,
    setAssessmentStatus,
  ] =
    useState(
      artifactAssessmentUsageAll,
    )

  const [
    submissionStatus,
    setSubmissionStatus,
  ] =
    useState(
      artifactAssessmentUsageAll,
    )

  const activeUses =
    useMemo(
      () =>
        props.assessmentUses.filter(
          usage =>
            usage.isActive,
        ),
      [
        props.assessmentUses,
      ],
    )

  const summary =
    useMemo(
      () =>
        buildArtifactAssessmentUsageSummary(
          props.assessmentUses,
        ),
      [
        props.assessmentUses,
      ],
    )

  const assessmentTypes =
    useMemo(
      () =>
        uniqueValues(
          activeUses.map(
            usage =>
              usage.assessmentType,
          ),
        ),
      [
        activeUses,
      ],
    )

  const assessmentStatuses =
    useMemo(
      () =>
        uniqueValues(
          activeUses.map(
            usage =>
              usage.assessmentStatus,
          ),
        ),
      [
        activeUses,
      ],
    )

  const submissionStatuses =
    useMemo(
      () =>
        uniqueValues(
          activeUses.map(
            usage =>
              usage.submissionStatus ??
              'Associated',
          ),
        ),
      [
        activeUses,
      ],
    )

  const filteredUses =
    useMemo(
      () =>
        filterArtifactAssessmentUses(
          props.assessmentUses,
          {
            search,
            assessmentType,
            assessmentStatus,
            submissionStatus,
          },
        ),
      [
        props.assessmentUses,
        search,
        assessmentType,
        assessmentStatus,
        submissionStatus,
      ],
    )

  return (
    <Card variant="outlined">
      <CardContent>
        <Stack spacing={2.5}>
          <Stack
            direction={{
              xs:
                'column',
              md:
                'row',
            }}
            spacing={1.5}
            sx={{
              alignItems: {
                md:
                  'flex-start',
              },
              justifyContent:
                'space-between',
            }}
          >
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    850,
                }}
              >
                Assessments Using
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt:
                    0.5,
                  maxWidth:
                    860,
                }}
              >
                Derived Assessment relationships for this Artifact. Relationship changes are managed from the Assessment workspace so the Assessment remains authoritative for evidence usage.
              </Typography>
            </Box>

            <Button
              variant="outlined"
              startIcon={
                <FileDownloadRoundedIcon />
              }
              disabled={
                filteredUses.length ===
                0
              }
              onClick={() =>
                downloadArtifactAssessmentUsageExcel(
                  props.artifactName,
                  filteredUses,
                )
              }
              sx={{
                whiteSpace:
                  'nowrap',
              }}
            >
              Export Excel
            </Button>
          </Stack>

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                sm:
                  'repeat(2,minmax(0,1fr))',
                xl:
                  'repeat(4,minmax(0,1fr))',
              },
              gap:
                1.5,
            }}
          >
            <SummaryMetric
              label="Active Assessments"
              value={
                summary.total
              }
              description="Current active Artifact relationships"
            />

            <SummaryMetric
              label="Assessment Types"
              value={
                Object.keys(
                  summary.byType,
                ).length
              }
              description="Distinct Assessment types"
            />

            <SummaryMetric
              label="Assessment Statuses"
              value={
                Object.keys(
                  summary.byStatus,
                ).length
              }
              description="Distinct lifecycle states"
            />

            <SummaryMetric
              label="Submission States"
              value={
                Object.keys(
                  summary.bySubmissionStatus,
                ).length
              }
              description="Derived Evidence Request states"
            />
          </Box>

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                lg:
                  'repeat(3,minmax(0,1fr))',
              },
              gap:
                2,
            }}
          >
            <Breakdown
              label="Type Breakdown"
              values={
                summary.byType
              }
            />

            <Breakdown
              label="Status Breakdown"
              values={
                summary.byStatus
              }
            />

            <Breakdown
              label="Submission Breakdown"
              values={
                summary.bySubmissionStatus
              }
            />
          </Box>

          {summary.total ===
            0 ? (
            <Alert
              severity="info"
              variant="outlined"
            >
              This Artifact is not currently associated with an active Assessment.
            </Alert>
          ) : (
            <>
              <Box
                sx={{
                  display:
                    'grid',
                  gridTemplateColumns: {
                    xs:
                      '1fr',
                    md:
                      'minmax(240px,1.6fr) repeat(3,minmax(180px,1fr))',
                  },
                  gap:
                    1.5,
                }}
              >
                <TextField
                  size="small"
                  label="Search Assessments"
                  value={
                    search
                  }
                  onChange={
                    event =>
                      setSearch(
                        event
                          .target
                          .value,
                      )
                  }
                  placeholder="Name, type, status, resource..."
                />

                <FormControl
                  size="small"
                >
                  <InputLabel>
                    Type
                  </InputLabel>

                  <Select
                    label="Type"
                    value={
                      assessmentType
                    }
                    onChange={
                      event =>
                        setAssessmentType(
                          event
                            .target
                            .value,
                        )
                    }
                  >
                    <MenuItem
                      value={
                        artifactAssessmentUsageAll
                      }
                    >
                      All Types
                    </MenuItem>

                    {assessmentTypes.map(
                      value => (
                        <MenuItem
                          key={
                            value
                          }
                          value={
                            value
                          }
                        >
                          {value}
                        </MenuItem>
                      ),
                    )}
                  </Select>
                </FormControl>

                <FormControl
                  size="small"
                >
                  <InputLabel>
                    Status
                  </InputLabel>

                  <Select
                    label="Status"
                    value={
                      assessmentStatus
                    }
                    onChange={
                      event =>
                        setAssessmentStatus(
                          event
                            .target
                            .value,
                        )
                    }
                  >
                    <MenuItem
                      value={
                        artifactAssessmentUsageAll
                      }
                    >
                      All Statuses
                    </MenuItem>

                    {assessmentStatuses.map(
                      value => (
                        <MenuItem
                          key={
                            value
                          }
                          value={
                            value
                          }
                        >
                          {value}
                        </MenuItem>
                      ),
                    )}
                  </Select>
                </FormControl>

                <FormControl
                  size="small"
                >
                  <InputLabel>
                    Submission Status
                  </InputLabel>

                  <Select
                    label="Submission Status"
                    value={
                      submissionStatus
                    }
                    onChange={
                      event =>
                        setSubmissionStatus(
                          event
                            .target
                            .value,
                        )
                    }
                  >
                    <MenuItem
                      value={
                        artifactAssessmentUsageAll
                      }
                    >
                      All Submission States
                    </MenuItem>

                    {submissionStatuses.map(
                      value => (
                        <MenuItem
                          key={
                            value
                          }
                          value={
                            value
                          }
                        >
                          {value}
                        </MenuItem>
                      ),
                    )}
                  </Select>
                </FormControl>
              </Box>

              {filteredUses.length ===
                0 ? (
                <Alert
                  severity="info"
                  variant="outlined"
                >
                  No Assessment relationships match the current filters.
                </Alert>
              ) : (
                <TableContainer
                  sx={{
                    border:
                      1,
                    borderColor:
                      'divider',
                    borderRadius:
                      2,
                    overflowX:
                      'auto',
                  }}
                >
                  <Table
                    size="small"
                    sx={{
                      minWidth:
                        1320,
                    }}
                  >
                    <TableHead>
                      <TableRow>
                        <TableCell>
                          Assessment Name
                        </TableCell>

                        <TableCell>
                          Type
                        </TableCell>

                        <TableCell>
                          Status
                        </TableCell>

                        <TableCell>
                          Primary Resources
                        </TableCell>

                        <TableCell>
                          Artifact Due Date
                        </TableCell>

                        <TableCell>
                          Submission Status
                        </TableCell>

                        <TableCell>
                          Last Activity
                        </TableCell>

                        <TableCell
                          align="right"
                        >
                          Action
                        </TableCell>
                      </TableRow>
                    </TableHead>

                    <TableBody>
                      {filteredUses.map(
                        usage => (
                          <TableRow
                            key={
                              usage.associationId
                            }
                            hover
                          >
                            <TableCell>
                              <Stack
                                spacing={0.25}
                              >
                                <Typography
                                  variant="body2"
                                  sx={{
                                    fontWeight:
                                      750,
                                  }}
                                >
                                  {
                                    usage.assessmentName
                                      ?.trim() ||
                                    'Assessment'
                                  }
                                </Typography>

                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {
                                    usage
                                      .assessmentFrameworkNodeIds
                                      .length
                                  } Objective reference{
                                    usage
                                      .assessmentFrameworkNodeIds
                                      .length ===
                                    1
                                      ? ''
                                      : 's'
                                  }
                                </Typography>
                              </Stack>
                            </TableCell>

                            <TableCell>
                              {
                                usage.assessmentType ??
                                '—'
                              }
                            </TableCell>

                            <TableCell>
                              {usage.assessmentStatus ? (
                                <Chip
                                  size="small"
                                  variant="outlined"
                                  label={
                                    usage.assessmentStatus
                                  }
                                />
                              ) : (
                                '—'
                              )}
                            </TableCell>

                            <TableCell>
                              <PrimaryResources
                                usage={
                                  usage
                                }
                              />
                            </TableCell>

                            <TableCell>
                              {
                                formatDate(
                                  usage.artifactDueDate,
                                )
                              }
                            </TableCell>

                            <TableCell>
                              <Stack
                                spacing={0.35}
                                sx={{
                                  alignItems:
                                    'flex-start',
                                }}
                              >
                                <Chip
                                  size="small"
                                  label={
                                    usage.submissionStatus ??
                                    'Associated'
                                  }
                                />

                                {
                                  (
                                    usage.evidenceRequestCount ??
                                    0
                                  ) > 0 && (
                                    <Typography
                                      variant="caption"
                                      color="text.secondary"
                                    >
                                      {
                                        usage.evidenceRequestCount
                                      } Evidence Request{
                                        usage.evidenceRequestCount ===
                                        1
                                          ? ''
                                          : 's'
                                      }
                                    </Typography>
                                  )
                                }
                              </Stack>
                            </TableCell>

                            <TableCell>
                              {
                                formatDateTime(
                                  usage.lastActivityAtUtc ??
                                  usage.linkedAtUtc,
                                )
                              }
                            </TableCell>

                            <TableCell
                              align="right"
                            >
                              <Button
                                size="small"
                                variant="text"
                                endIcon={
                                  <OpenInNewRoundedIcon />
                                }
                                onClick={() =>
                                  navigate(
                                    `/assessments/${encodeURIComponent(
                                      usage.assessmentId,
                                    )}`,
                                  )
                                }
                                sx={{
                                  whiteSpace:
                                    'nowrap',
                                }}
                              >
                                Go to Assessment
                              </Button>
                            </TableCell>
                          </TableRow>
                        ),
                      )}
                    </TableBody>
                  </Table>
                </TableContainer>
              )}
            </>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}