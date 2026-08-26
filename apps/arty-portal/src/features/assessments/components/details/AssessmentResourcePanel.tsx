import {
  useCallback,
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
  Checkbox,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControlLabel,
  MenuItem,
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

import PersonAddRoundedIcon from '@mui/icons-material/PersonAddRounded'

import {
  assignAssessmentResource,
  endAssessmentResource,
  listAssessmentResources,
  listResourceRoles,
  setAssessmentResourcePrimary,
  type AssessmentResourceAssignment,
  type ResourceRoleDefinition,
} from '../../../../services/api/assessmentResources'

type Props = {
  organizationId: string
  assessmentId: string
  isFinalized: boolean
  canView: boolean
  canAssign: boolean
  onChanged:
    () => void | Promise<void>
}

function currentLocalDateTime() {
  const now =
    new Date()

  const local =
    new Date(
      now.getTime() -
      now.getTimezoneOffset() *
        60_000,
    )

  return local
    .toISOString()
    .slice(
      0,
      16,
    )
}

function formatDateTime(
  value: string | null,
) {
  if (!value) {
    return 'Open ended'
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

  return parsed
    .toLocaleString()
}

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
      'Resource operation failed.'
    )
  }

  return caught instanceof Error
    ? caught.message
    : 'Resource operation failed.'
}

export default function AssessmentResourcePanel({
  organizationId,
  assessmentId,
  isFinalized,
  canView,
  canAssign,
  onChanged,
}: Props) {
  const [
    roles,
    setRoles,
  ] =
    useState<
      ResourceRoleDefinition[]
    >([])

  const [
    assignments,
    setAssignments,
  ] =
    useState<
      AssessmentResourceAssignment[]
    >([])

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    busy,
    setBusy,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const [
    selectedRoleId,
    setSelectedRoleId,
  ] =
    useState('')

  const [
    assignedUserId,
    setAssignedUserId,
  ] =
    useState('')

  const [
    effectiveFrom,
    setEffectiveFrom,
  ] =
    useState(
      currentLocalDateTime,
    )

  const [
    effectiveTo,
    setEffectiveTo,
  ] =
    useState('')

  const [
    assignmentReason,
    setAssignmentReason,
  ] =
    useState('')

  const [
    initialPrimary,
    setInitialPrimary,
  ] =
    useState(false)

  const [
    endingAssignment,
    setEndingAssignment,
  ] =
    useState<
      AssessmentResourceAssignment |
      null
    >(null)

  const canMutate =
    canAssign &&
    !isFinalized

  const load =
    useCallback(
      async () => {
        if (!canView) {
          setRoles([])
          setAssignments([])
          setLoading(false)
          return
        }

        setLoading(true)
        setError(null)

        try {
          const [
            roleResult,
            assignmentResult,
          ] =
            await Promise.all([
              listResourceRoles(
                organizationId,
              ),
              listAssessmentResources(
                organizationId,
                assessmentId,
              ),
            ])

          setRoles(
            roleResult.filter(
              item =>
                !item.isArchived,
            ),
          )

          setAssignments(
            assignmentResult,
          )
        }
        catch (caught) {
          setError(
            errorMessage(
              caught,
            ),
          )
        }
        finally {
          setLoading(false)
        }
      },
      [
        assessmentId,
        canView,
        organizationId,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void load()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      load,
    ],
  )

  const roleById =
    useMemo(
      () =>
        new Map(
          roles.map(
            role => [
              role.id,
              role.name,
            ],
          ),
        ),
      [
        roles,
      ],
    )

  async function addResource() {
    if (
      !canMutate ||
      !selectedRoleId ||
      !assignedUserId.trim() ||
      !effectiveFrom
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await assignAssessmentResource(
        organizationId,
        assessmentId,
        {
          resourceRoleDefinitionId:
            selectedRoleId,
          assignedUserId:
            assignedUserId.trim(),
          effectiveFromUtc:
            new Date(
              effectiveFrom,
            ).toISOString(),
          effectiveToUtc:
            effectiveTo
              ? new Date(
                  effectiveTo,
                ).toISOString()
              : null,
          assignmentReason:
            assignmentReason.trim()
              ? assignmentReason.trim()
              : null,
          allowScheduleConflictOverride:
            false,
          scheduleConflictOverrideReason:
            null,
          isPrimary:
            initialPrimary,
        },
      )

      setAssignedUserId('')
      setAssignmentReason('')
      setEffectiveTo('')
      setInitialPrimary(false)

      await load()
      await onChanged()
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    }
    finally {
      setBusy(false)
    }
  }

  async function togglePrimary(
    assignment:
      AssessmentResourceAssignment,
    isPrimary: boolean,
  ) {
    if (!canMutate) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      const updated =
        await setAssessmentResourcePrimary(
          organizationId,
          assignment.id,
          {
            expectedConcurrencyToken:
              assignment
                .concurrencyToken,
            isPrimary,
          },
        )

      setAssignments(
        current =>
          current.map(
            item =>
              item.id === updated.id
                ? updated
                : item,
          ),
      )

      await onChanged()
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    }
    finally {
      setBusy(false)
    }
  }

  async function confirmEnd() {
    if (
      !endingAssignment ||
      !canMutate
    ) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      await endAssessmentResource(
        organizationId,
        endingAssignment.id,
        {
          expectedConcurrencyToken:
            endingAssignment
              .concurrencyToken,
          reason: null,
        },
      )

      setEndingAssignment(
        null,
      )

      await load()
      await onChanged()
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    }
    finally {
      setBusy(false)
    }
  }

  if (!canView) {
    return (
      <Alert severity="info">
        Resource assignments are not available in the current permission context.
      </Alert>
    )
  }

  return (
    <>
      <Card variant="outlined">
        <CardContent>
          <Stack spacing={2.5}>
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight: 700,
                }}
              >
                Assigned Provider Resources
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
              >
                Assign resources using the provider-defined role catalog and independently designate Primary resources.
              </Typography>
            </Box>

            {isFinalized && (
              <Alert severity="info">
                Resource assignments are read-only while the assessment is finalized.
              </Alert>
            )}

            {error && (
              <Alert severity="error">
                {error}
              </Alert>
            )}

            {canMutate && (
              <Box
                sx={{
                  display: 'grid',
                  gridTemplateColumns: {
                    xs: '1fr',
                    lg:
                      'minmax(180px, 1fr) minmax(240px, 1.4fr) minmax(190px, 1fr) minmax(190px, 1fr)',
                  },
                  gap: 2,
                }}
              >
                <TextField
                  select
                  label="Resource Role"
                  value={selectedRoleId}
                  onChange={event =>
                    setSelectedRoleId(
                      event.target.value,
                    )
                  }
                >
                  {roles.map(
                    role => (
                      <MenuItem
                        key={role.id}
                        value={role.id}
                      >
                        {role.name}
                      </MenuItem>
                    ),
                  )}
                </TextField>

                <TextField
                  label="Canonical User ID"
                  value={assignedUserId}
                  onChange={event =>
                    setAssignedUserId(
                      event.target.value,
                    )
                  }
                  helperText="Identity display names will use the Arty directory projection rather than being stored in assessment assignments."
                />

                <TextField
                  label="Effective From"
                  type="datetime-local"
                  value={effectiveFrom}
                  onChange={event =>
                    setEffectiveFrom(
                      event.target.value,
                    )
                  }
                  slotProps={{
                    inputLabel: {
                      shrink: true,
                    },
                  }}
                />

                <TextField
                  label="Effective To"
                  type="datetime-local"
                  value={effectiveTo}
                  onChange={event =>
                    setEffectiveTo(
                      event.target.value,
                    )
                  }
                  slotProps={{
                    inputLabel: {
                      shrink: true,
                    },
                  }}
                />

                <TextField
                  label="Assignment Reason"
                  value={assignmentReason}
                  onChange={event =>
                    setAssignmentReason(
                      event.target.value,
                    )
                  }
                  sx={{
                    gridColumn: {
                      lg: '1 / span 2',
                    },
                  }}
                />

                <FormControlLabel
                  control={
                    <Checkbox
                      checked={
                        initialPrimary
                      }
                      onChange={event =>
                        setInitialPrimary(
                          event.target.checked,
                        )
                      }
                    />
                  }
                  label="Primary Resource"
                />

                <Box
                  sx={{
                    display: 'flex',
                    alignItems: 'center',
                  }}
                >
                  <Button
                    variant="contained"
                    startIcon={
                      <PersonAddRoundedIcon />
                    }
                    disabled={
                      busy ||
                      !selectedRoleId ||
                      !assignedUserId.trim() ||
                      !effectiveFrom
                    }
                    onClick={() =>
                      void addResource()
                    }
                  >
                    Assign Resource
                  </Button>
                </Box>
              </Box>
            )}

            {loading ? (
              <Box
                sx={{
                  display: 'flex',
                  justifyContent: 'center',
                  py: 4,
                }}
              >
                <CircularProgress
                  size={28}
                />
              </Box>
            ) : assignments.length ===
              0 ? (
              <Alert severity="info">
                No active resources are assigned to this assessment.
              </Alert>
            ) : (
              <TableContainer>
                <Table
                  size="small"
                  aria-label="Assessment resource assignments"
                >
                  <TableHead>
                    <TableRow>
                      <TableCell>
                        Resource Role
                      </TableCell>

                      <TableCell>
                        User
                      </TableCell>

                      <TableCell>
                        Effective From
                      </TableCell>

                      <TableCell>
                        Effective To
                      </TableCell>

                      <TableCell
                        align="center"
                      >
                        Primary
                      </TableCell>

                      <TableCell
                        align="right"
                      >
                        Actions
                      </TableCell>
                    </TableRow>
                  </TableHead>

                  <TableBody>
                    {assignments.map(
                      assignment => (
                        <TableRow
                          key={assignment.id}
                        >
                          <TableCell>
                            {roleById.get(
                              assignment
                                .resourceRoleDefinitionId,
                            ) ??
                              assignment
                                .resourceRoleDefinitionId}
                          </TableCell>

                          <TableCell>
                            {
                              assignment
                                .assignedUserId
                            }
                          </TableCell>

                          <TableCell>
                            {formatDateTime(
                              assignment
                                .effectiveFromUtc,
                            )}
                          </TableCell>

                          <TableCell>
                            {formatDateTime(
                              assignment
                                .effectiveToUtc,
                            )}
                          </TableCell>

                          <TableCell
                            align="center"
                          >
                            <Checkbox
                              checked={
                                assignment
                                  .isPrimary
                              }
                              disabled={
                                !canMutate ||
                                busy
                              }
                              slotProps={{
                                input: {
                                  'aria-label':
                                    `Primary designation for ${assignment.assignedUserId}`,
                                },
                              }}
                              onChange={
                                event =>
                                  void togglePrimary(
                                    assignment,
                                    event.target
                                      .checked,
                                  )
                              }
                            />
                          </TableCell>

                          <TableCell
                            align="right"
                          >
                            <Button
                              size="small"
                              disabled={
                                !canMutate ||
                                busy
                              }
                              onClick={() =>
                                setEndingAssignment(
                                  assignment,
                                )
                              }
                            >
                              End Assignment
                            </Button>
                          </TableCell>
                        </TableRow>
                      ),
                    )}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </Stack>
        </CardContent>
      </Card>

      <Dialog
        open={
          endingAssignment !== null
        }
        onClose={() =>
          setEndingAssignment(
            null,
          )
        }
      >
        <DialogTitle>
          End Resource Assignment
        </DialogTitle>

        <DialogContent>
          <Typography
            variant="body2"
            color="text.secondary"
          >
            End this resource assignment? Historical assignment and audit records will be retained.
          </Typography>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={busy}
            onClick={() =>
              setEndingAssignment(
                null,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={busy}
            onClick={() =>
              void confirmEnd()
            }
          >
            End Assignment
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}
