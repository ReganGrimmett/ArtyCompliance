import {
  useState,
} from 'react'

import {
  Alert,
  Button,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  OrganizationArtifactLibraryItem,
} from '../../../../services/api/organizationArtifacts'

export type OrganizationArtifactLifecycleDialogAction =
  | 'archive'
  | 'delete'
  | 'restore-deleted'

type Props = {
  open: boolean
  action:
    OrganizationArtifactLifecycleDialogAction | null
  artifact:
    OrganizationArtifactLibraryItem | null
  busy: boolean
  error: string | null
  onCancel: () => void
  onConfirm: (
    reason: string,
  ) => void
}

export default function OrganizationArtifactLifecycleDialog(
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

  const deleting =
    props.action ===
    'delete'

  const restoringDeleted =
    props.action ===
    'restore-deleted'

  function confirm() {
    const normalized =
      reason.trim()

    if (
      deleting &&
      !normalized
    ) {
      setValidationError(
        'A deletion reason is required.',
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
      open={props.open}
      fullWidth
      maxWidth="sm"
      onClose={
        props.busy
          ? undefined
          : props.onCancel
      }
    >
      <DialogTitle>
        {restoringDeleted
          ? 'Restore Deleted Organization Artifact'
          : deleting
            ? 'Delete Organization Artifact'
            : 'Archive Organization Artifact'}
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={2}>
          {(props.error ||
            validationError) && (
            <Alert severity="error">
              {
                props.error ??
                validationError
              }
            </Alert>
          )}

          <Typography>
            {restoringDeleted
              ? `Restore "${props.artifact?.name ?? 'this Artifact'}"?`
              : deleting
                ? `Delete "${props.artifact?.name ?? 'this Artifact'}"?`
                : `Archive "${props.artifact?.name ?? 'this Artifact'}"?`}
          </Typography>

          {restoringDeleted
            ? (
              <Alert severity="info">
                Restore removes the governance tombstone and returns the Artifact to its preserved lifecycle state. Versions, mappings, audit history, and historical Assessment evidence references remain unchanged.
              </Alert>
            )
            : deleting
              ? (
                <Alert severity="warning">
                  Delete creates a recoverable governance tombstone. The Artifact and its versions, audit history, mappings, and historical evidence remain preserved. Arty rejects deletion while an active Assessment association still exists.
                </Alert>
              )
              : (
                <Alert severity="info">
                  Archive is reversible. The Artifact remains preserved and can be shown through Show Archived, but active collection, upload, and new Assessment selection are disabled until it is restored.
                </Alert>
              )}

          {!restoringDeleted && (
            <TextField
              fullWidth
              multiline
              minRows={3}
              required={deleting}
              label={
                deleting
                  ? 'Deletion Reason'
                  : 'Archive Reason'
              }
              value={reason}
              slotProps={{
                htmlInput: {
                  maxLength:
                    2000,
                },
              }}
              helperText={
                deleting
                  ? 'Required for the governance audit trail.'
                  : 'Optional, but recommended for lifecycle traceability.'
              }
              onChange={
                event =>
                  setReason(
                    event.target.value,
                  )
              }
            />
          )}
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
          color={
            deleting
              ? 'error'
              : 'primary'
          }
          disabled={
            props.busy
          }
          startIcon={
            props.busy
              ? (
                  <CircularProgress
                    size={16}
                    color="inherit"
                  />
                )
              : undefined
          }
          onClick={
            confirm
          }
        >
          {props.busy
            ? 'Applying...'
            : restoringDeleted
              ? 'Restore Deleted Artifact'
              : deleting
                ? 'Delete Artifact'
                : 'Archive Artifact'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
