import {
  useState,
} from 'react'

import ContentCopyRoundedIcon from '@mui/icons-material/ContentCopyRounded'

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

type Props = {
  artifact:
    OrganizationArtifactLibraryItem
  busy: boolean
  error: string | null
  onCancel: () => void
  onConfirm: (
    name: string,
    operationId: string,
  ) => void
}

export default function OrganizationArtifactDuplicateDialog(
  props: Props,
) {
  const [
    name,
    setName,
  ] =
    useState(
      () =>
        `${props.artifact.name} Copy`,
    )

  /*
   * Kept stable for the lifetime of this dialog so network retries
   * remain idempotent instead of creating multiple copies.
   */
  const [
    operationId,
  ] =
    useState(
      () =>
        crypto.randomUUID(),
    )

  const [
    validationError,
    setValidationError,
  ] =
    useState<
      string | null
    >(null)

  function submit() {
    const normalized =
      name.trim()

    if (!normalized) {
      setValidationError(
        'A name is required for the duplicated Artifact.',
      )

      return
    }

    if (
      normalized.length >
      250
    ) {
      setValidationError(
        'Artifact name cannot exceed 250 characters.',
      )

      return
    }

    setValidationError(
      null,
    )

    props.onConfirm(
      normalized,
      operationId,
    )
  }

  return (
    <Dialog
      open
      fullWidth
      maxWidth="sm"
      onClose={
        props.busy
          ? undefined
          : props.onCancel
      }
    >
      <DialogTitle>
        Duplicate Organization Artifact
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

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Create a new canonical Artifact from "{props.artifact.name}".
          </Typography>

          <Alert
            severity="info"
            variant="outlined"
          >
            Type, description, mappings, applicability, metadata, collection instructions, reviewer guidance, and allowed file expectations are copied. Versions/files, Assessment bindings, evidence, approval state, audit history, archive/delete state, and Automation bindings are not copied.
          </Alert>

          <TextField
            autoFocus
            fullWidth
            required
            label="New Artifact Name"
            value={name}
            slotProps={{
              htmlInput: {
                maxLength:
                  250,
              },
            }}
            onChange={
              event =>
                setName(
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
          startIcon={
            props.busy
              ? (
                  <CircularProgress
                    size={16}
                    color="inherit"
                  />
                )
              : (
                  <ContentCopyRoundedIcon />
                )
          }
          onClick={
            submit
          }
        >
          {props.busy
            ? 'Duplicating...'
            : 'Duplicate Artifact'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
