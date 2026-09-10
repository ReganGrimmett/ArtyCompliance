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

function configuration(
  action:
    OrganizationArtifactReviewAction | null,
) {
  switch (action) {
    case 'request-changes':
      return {
        title:
          'Request Changes',
        target:
          'Changes Requested',
        label:
          'Required Change Request',
        required:
          true,
        confirm:
          'Request Changes',
      }

    case 'reject':
      return {
        title:
          'Decline Published Version',
        target:
          'Declined',
        label:
          'Required Decline Reason',
        required:
          true,
        confirm:
          'Decline',
      }

    case 'approve':
      return {
        title:
          'Approve Published Version',
        target:
          'Approved',
        label:
          'Required Approval Comment',
        required:
          true,
        confirm:
          'Approve Version',
      }

    default:
      return {
        title:
          'Publish Artifact for Review',
        target:
          'Pending Approval',
        label:
          'Publication Note',
        required:
          false,
        confirm:
          'Publish for Review',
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
    configuration(
      props.action,
    )

  function confirm() {
    const normalized =
      reason.trim()

    if (
      config.required &&
      !normalized
    ) {
      setValidationError(
        'A review comment is required for this decision.',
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
            {props.action ===
              'publish'
              ? 'Publishing freezes the current Artifact configuration as an immutable version for governance review.'
              : `The decision applies to the exact version currently Pending Approval. Target state: ${config.target}.`}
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
              config.required
            }
            label={
              config.label
            }
            value={
              reason
            }
            slotProps={{
              htmlInput: {
                maxLength:
                  4000,
              },
            }}
            helperText={
              config.required
                ? 'Required and retained in the Artifact audit trail.'
                : 'Optional publication context.'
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
