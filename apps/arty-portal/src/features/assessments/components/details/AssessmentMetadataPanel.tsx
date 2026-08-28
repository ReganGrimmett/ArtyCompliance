import {
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import SaveRoundedIcon from '@mui/icons-material/SaveRounded'

import {
  updateAssessment,
  type AssessmentDetail,
} from '../../../../services/api/assessments'

import {
  assessmentDateForInput,
  createAssessmentUpdateRequest,
} from '../../models/assessmentDetailsModel'

import {
  assessmentTypeOptions,
  isAssessmentTypeOption,
} from '../../models/assessmentTypes'
type Props = {
  organizationId: string
  assessment: AssessmentDetail
  canManage: boolean
  onSaved:
    (
      assessment: AssessmentDetail,
    ) => void | Promise<void>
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
      'Assessment details could not be saved.'
    )
  }

  return caught instanceof Error
    ? caught.message
    : 'Assessment details could not be saved.'
}

export default function AssessmentMetadataPanel({
  organizationId,
  assessment,
  canManage,
  onSaved,
}: Props) {
  const [
    name,
    setName,
  ] =
    useState(
      assessment.name,
    )

  const [
    description,
    setDescription,
  ] =
    useState(
      assessment.description ?? '',
    )

  const [
    assessmentType,
    setAssessmentType,
  ] =
    useState(
      assessment.assessmentType,
    )

  const [
    assessmentDate,
    setAssessmentDate,
  ] =
    useState(
      assessmentDateForInput(
        assessment.assessmentDate,
      ),
    )

  const [
    qaPolicy,
    setQaPolicy,
  ] =
    useState<
      'inherit' |
      'required' |
      'not-required'
    >(
      assessment
        .requireArtifactQaApproval ===
        true
        ? 'required'
        : assessment
            .requireArtifactQaApproval ===
            false
          ? 'not-required'
          : 'inherit',
    )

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
    notice,
    setNotice,
  ] =
    useState<string | null>(
      null,
    )

  const editable =
    canManage &&
    !assessment.isFinalized

  async function save() {
    if (
      !editable ||
      !name.trim() ||
      !assessmentType.trim()
    ) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      const updated =
        await updateAssessment(
          organizationId,
          assessment.id,
          createAssessmentUpdateRequest(
            assessment,
            {
              name,
              description,
              assessmentType,
              assessmentDate,
              requireArtifactQaApproval:
                qaPolicy === 'required'
                  ? true
                  : qaPolicy ===
                      'not-required'
                    ? false
                    : null,
            },
          ),
        )

      await onSaved(
        updated,
      )

      setNotice(
        'Assessment details saved.',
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
      setBusy(false)
    }
  }

  const frameworkLabel =
    [
      assessment.framework,
      assessment.level
        ? `Level ${assessment.level}`
        : null,
      assessment.revision ||
        null,
    ]
      .filter(Boolean)
      .join(' · ')

  return (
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
              Assessment Information
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
            >
              Core assessment metadata and scheduling configuration.
            </Typography>
          </Box>

          {assessment.isFinalized && (
            <Alert severity="info">
              This assessment is finalized. Reopen it before changing assessment details.
            </Alert>
          )}

          {!canManage && (
            <Alert severity="info">
              Assessment details are read-only in the current permission context.
            </Alert>
          )}

          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          {notice && (
            <Alert severity="success">
              {notice}
            </Alert>
          )}

          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: {
                xs: '1fr',
                md:
                  'repeat(2, minmax(0, 1fr))',
              },
              gap: 2,
            }}
          >
            <TextField
              label="Target Organization"
              value={organizationId}
              disabled
              helperText="Organization is immutable after assessment creation."
            />

            <TextField
              label="Framework"
              value={frameworkLabel}
              disabled
            />

            <TextField
              label="Lifecycle Status"
              value={assessment.status}
              disabled
            />

            <TextField
              label="Assessment Name"
              value={name}
              disabled={!editable}
              onChange={event =>
                setName(
                  event.target.value,
                )
              }
            />

            <TextField
              select
              label="Assessment Type"
              value={assessmentType}
              disabled={!editable}
              onChange={event =>
                setAssessmentType(
                  event.target.value,
                )
              }
            >
              {assessmentType.trim() &&
                !isAssessmentTypeOption(
                  assessmentType,
                ) && (
                  <MenuItem
                    value={
                      assessmentType
                    }
                    disabled
                  >
                    {assessmentType} (legacy)
                  </MenuItem>
                )}

              {assessmentTypeOptions.map(
                option => (
                  <MenuItem
                    key={option}
                    value={option}
                  >
                    {option}
                  </MenuItem>
                ),
              )}
            </TextField>

            <TextField
              label="Assessment Date"
              type="date"
              value={assessmentDate}
              disabled={!editable}
              onChange={event =>
                setAssessmentDate(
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
              select
              label="Artifact QA Policy"
              value={qaPolicy}
              disabled={!editable}
              onChange={event =>
                setQaPolicy(
                  event.target.value as
                    | 'inherit'
                    | 'required'
                    | 'not-required',
                )
              }
            >
              <MenuItem value="inherit">
                Inherit organization policy
              </MenuItem>

              <MenuItem value="required">
                Require artifact QA
              </MenuItem>

              <MenuItem value="not-required">
                Do not require artifact QA
              </MenuItem>
            </TextField>

            <TextField
              label="Description"
              multiline
              minRows={3}
              value={description}
              disabled={!editable}
              onChange={event =>
                setDescription(
                  event.target.value,
                )
              }
              sx={{
                gridColumn: {
                  md: '1 / -1',
                },
              }}
            />
          </Box>

          {editable && (
            <Box>
              <Button
                variant="contained"
                startIcon={
                  <SaveRoundedIcon />
                }
                disabled={
                  busy ||
                  !name.trim() ||
                  !assessmentType.trim()
                }
                onClick={() =>
                  void save()
                }
              >
                Save Assessment Details
              </Button>
            </Box>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
