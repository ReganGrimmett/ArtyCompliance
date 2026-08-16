import {
  useState,
} from 'react'

import {
  Alert,
  Button,
  Card,
  CardContent,
  Stack,
  Typography,
} from '@mui/material'

import DeleteForeverRoundedIcon from '@mui/icons-material/DeleteForeverRounded'

import {
  purgeEvidence,
} from '../../services/api/evidenceGovernance'

import {
  type EvidenceDecision,
} from '../../services/api/evidence'

import {
  canExecuteEvidencePurge,
} from './evidenceModel'

type Props = {
  organizationId: string
  assessmentId: string
  artifactId: string
  versionId: string
  purgeDecision:
    EvidenceDecision | null
  canManageRetention: boolean
  onChanged:
    () => Promise<void>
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
      'Evidence purge failed.'
    )
  }

  return caught instanceof Error
    ? caught.message
    : 'Evidence purge failed.'
}

export default function
  EvidencePurgeControl({
    organizationId,
    assessmentId,
    artifactId,
    versionId,
    purgeDecision,
    canManageRetention,
    onChanged,
  }: Props) {
  const [
    confirmationPending,
    setConfirmationPending,
  ] =
    useState(false)

  const [
    busy,
    setBusy,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(null)

  const [
    notice,
    setNotice,
  ] =
    useState<
      string | null
    >(null)

  if (!canManageRetention) {
    return null
  }

  const canPurge =
    canExecuteEvidencePurge(
      canManageRetention,
      purgeDecision
        ?.allowed ??
        false,
    )

  async function handlePurge() {
    if (!canPurge) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      const result =
        await purgeEvidence(
          organizationId,
          assessmentId,
          artifactId,
          versionId,
        )

      setConfirmationPending(
        false,
      )

      if (
        result.wasAlreadyPurged
      ) {
        setNotice(
          'Evidence storage was already purged.',
        )
      } else if (
        result.physicalObjectDeleteRequired
      ) {
        setNotice(
          'Evidence object purged. Immutable metadata, integrity history, and audit records were retained.',
        )
      } else {
        setNotice(
          'Reused evidence was logically purged. Immutable lineage was retained and the shared source object was not deleted.',
        )
      }

      await onChanged()
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <Card>
      <CardContent>
        <Stack spacing={1.5}>
          <Typography variant="h6">
            Retention purge
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Purge permanently removes the
            governed physical evidence object
            when retention permits. Arty
            retains immutable metadata,
            hashes, lifecycle history,
            lineage, and audit records.
          </Typography>

          {error && (
            <Alert
              severity="error"
              onClose={() =>
                setError(null)
              }
            >
              {error}
            </Alert>
          )}

          {notice && (
            <Alert
              severity="success"
              onClose={() =>
                setNotice(null)
              }
            >
              {notice}
            </Alert>
          )}

          {purgeDecision &&
            !purgeDecision.allowed && (
              <Alert severity="info">
                Purge is currently blocked:{' '}
                {purgeDecision.message ??
                  purgeDecision.reason ??
                  purgeDecision.code}
              </Alert>
            )}

          {confirmationPending ? (
            <Alert severity="warning">
              <Stack spacing={1.25}>
                <Typography variant="body2">
                  This permanently removes
                  the retained evidence object
                  when physical deletion is
                  required. This operation
                  cannot be reversed.
                </Typography>

                <Stack
                  direction="row"
                  spacing={1}
                >
                  <Button
                    color="error"
                    variant="contained"
                    disabled={busy}
                    onClick={() =>
                      void handlePurge()
                    }
                  >
                    Confirm purge
                  </Button>

                  <Button
                    variant="outlined"
                    disabled={busy}
                    onClick={() =>
                      setConfirmationPending(
                        false,
                      )
                    }
                  >
                    Cancel
                  </Button>
                </Stack>
              </Stack>
            </Alert>
          ) : (
            <Button
              color="error"
              variant="outlined"
              startIcon={
                <DeleteForeverRoundedIcon />
              }
              disabled={
                busy ||
                !canPurge
              }
              onClick={() =>
                setConfirmationPending(
                  true,
                )
              }
            >
              Purge evidence object
            </Button>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
