// Step 237H: governed Organization Artifact review dialog.

import {
  useState,
} from 'react'

import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  OrganizationArtifactReviewAction,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  open: boolean
  action:
    OrganizationArtifactReviewAction | null
  artifactName: string
  busy: boolean
  error: string | null
  onCancel: () => void
  onConfirm: (
    reason: string,
  ) => void
}

function actionConfiguration(
  action:
    OrganizationArtifactReviewAction | null,
) {
  switch (action) {
    case 'request-changes':
      return {
        title:
          'Request Artifact Changes',
        target:
          'Changes Requested',
        reasonLabel:
          'Change Request',
        reasonRequired:
          true,
        confirm:
          'Request Changes',
      }

    case 'reject':
      return {
        title:
          'Decline Artifact',
        target:
          'Rejected',
        reasonLabel:
          'Decline Reason',
        reasonRequired:
          true,
        confirm:
          'Decline',
      }

    case 'approve':
      return {
        title:
          'Approve Artifact',
        target:
          'Approved',
        reasonLabel:
          'Approval Note',
        reasonRequired:
          false,
        confirm:
          'Approve',
      }

    default:
      return {
        title:
          'Send Artifact to Review',
        target:
          'In Review',
        reasonLabel:
          'Submission Note',
        reasonRequired:
          false,
        confirm:
          'Send to Review',
      }
  }
}

export default function OrganizationArtifactReviewDialog(
  props: Props,
) {
  const [
    reason,
    setReason,
  ] =
    useState('')

  const [
    validationError,
    setValidationError,
  ] =
    useState<
      string | null
    >(null)

  const config =
    actionConfiguration(
      props.action,
    )

  function confirm() {
    const normalized =
      reason.trim()

    if (
      config.reasonRequired &&
      !normalized
    ) {
      setValidationError(
        'A reason is required for this review disposition.',
      )

      return
    }

    setValidationError(
      null,
    )

    props.onConfirm(
      normalized,
    )
  }

  return (
    <Dialog
      open={
        props.open
      }
      fullWidth
      maxWidth="sm"
      data-testid="organization-artifact-review-dialog"
      onClose={
        props.busy
          ? undefined
          : props.onCancel
      }
    >
      <DialogTitle>
        {config.title}
      </DialogTitle>

      <DialogContent>
        <Stack
          spacing={2}
          sx={{
            pt:
              0.75,
          }}
        >
          <Typography
            variant="body2"
            color="text.secondary"
          >
            Artifact: {props.artifactName}
          </Typography>

          <Alert
            severity="info"
            variant="outlined"
          >
            Target lifecycle state: {config.target}
          </Alert>

          {props.error && (
            <Alert severity="error">
              {props.error}
            </Alert>
          )}

          {validationError && (
            <Alert severity="error">
              {validationError}
            </Alert>
          )}

          <TextField
            fullWidth
            multiline
            minRows={3}
            required={
              config.reasonRequired
            }
            label={
              config.reasonLabel
            }
            value={
              reason
            }
            slotProps={{
              htmlInput: {
                maxLength:
                  2000,
              },
            }}
            helperText={
              config.reasonRequired
                ? 'Required for the governance audit trail.'
                : 'Optional governance context.'
            }
            onChange={
              event =>
                setReason(
                  event.target.value,
                )
            }
          />
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          disabled={
            props.busy
          }
          onClick={
            props.onCancel
          }
        >
          Cancel
        </Button>

        <Button
          variant="contained"
          disabled={
            props.busy
          }
          onClick={
            confirm
          }
        >
          {config.confirm}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
