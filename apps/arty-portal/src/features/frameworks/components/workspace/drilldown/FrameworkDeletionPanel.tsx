import {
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
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import DeleteForeverRoundedIcon from '@mui/icons-material/DeleteForeverRounded'

import {
  deleteUnusedFramework,
  getFrameworkDeletionEligibility,
  type FrameworkDeletionEligibility,
  type FrameworkDetail,
} from '../../../../../services/api/frameworks'

type Props = {
  organizationId: string
  framework: FrameworkDetail
  onDeleted: () => void
}

function errorMessage(
  error: unknown,
) {
  if (
    typeof error === 'object' &&
    error !== null &&
    'response' in error
  ) {
    const response =
      (
        error as {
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
      'The Framework could not be deleted.'
    )
  }

  if (error instanceof Error) {
    return error.message
  }

  return 'The Framework could not be deleted.'
}

export default function FrameworkDeletionPanel(
  props: Props,
) {
  const {
    organizationId,
    framework,
    onDeleted,
  } = props

  const [
    eligibility,
    setEligibility,
  ] =
    useState<
      FrameworkDeletionEligibility |
      null
    >(null)

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    deleting,
    setDeleting,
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
    dialogOpen,
    setDialogOpen,
  ] =
    useState(false)

  const [
    confirmation,
    setConfirmation,
  ] =
    useState('')

  useEffect(
    () => {
      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                setLoading(true)
                setError(null)

                try {
                  const result =
                    await getFrameworkDeletionEligibility(
                      organizationId,
                      framework.id,
                    )

                  if (!cancelled) {
                    setEligibility(
                      result,
                    )
                  }
                }
                catch (caught) {
                  if (!cancelled) {
                    setError(
                      errorMessage(
                        caught,
                      ),
                    )
                  }
                }
                finally {
                  if (!cancelled) {
                    setLoading(false)
                  }
                }
              }

            void load()
          },
          0,
        )

      return () => {
        cancelled =
          true

        window.clearTimeout(
          timer,
        )
      }
    },
    [
      framework.id,
      organizationId,
    ],
  )

  const confirmationMatches =
    confirmation.trim() ===
    framework.code

  const referenceItems =
    useMemo(
      () => {
        if (!eligibility) {
          return []
        }

        return [
          [
            'Assessments',
            eligibility.references
              .assessmentCount,
          ],
          [
            'Assessment lineage',
            eligibility.references
              .assessmentLineageCount,
          ],
          [
            'Assessment nodes',
            eligibility.references
              .assessmentNodeCount,
          ],
          [
            'Artifact definitions',
            eligibility.references
              .artifactDefinitionMappingCount,
          ],
          [
            'Organization artifacts',
            eligibility.references
              .organizationArtifactMappingCount,
          ],
          [
            'Evidence bindings',
            eligibility.references
              .evidenceBindingCount,
          ],
          [
            'Source documents',
            eligibility.references
              .sourceDocumentLinkCount,
          ],
          [
            'Semantic bridges',
            eligibility.references
              .semanticBridgeCount,
          ],
        ] as const
      },
      [
        eligibility,
      ],
    )

  async function handleDelete() {
    if (
      !eligibility ||
      !eligibility.canDeletePermanently ||
      !confirmationMatches
    ) {
      return
    }

    setDeleting(true)
    setError(null)

    try {
      await deleteUnusedFramework(
        organizationId,
        framework.id,
        eligibility.concurrencyToken,
      )

      setDialogOpen(false)
      setConfirmation('')
      onDeleted()
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )

      /*
       * Re-read eligibility because a downstream reference or
       * concurrency token may have changed after the dialog opened.
       */
      try {
        const refreshed =
          await getFrameworkDeletionEligibility(
            organizationId,
            framework.id,
          )

        setEligibility(
          refreshed,
        )
      }
      catch {
        // Preserve the authoritative deletion error above.
      }
    }
    finally {
      setDeleting(false)
    }
  }

  return (
    <>
      <Card
        variant="outlined"
        sx={{
          borderColor:
            eligibility?.canDeletePermanently
              ? 'warning.main'
              : 'divider',
        }}
      >
        <CardContent>
          <Stack spacing={1.5}>
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight: 800,
                }}
              >
                Permanent deletion
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt: 0.5,
                }}
              >
                Permanent deletion is restricted to organization-authored Frameworks that have never been published and have no downstream or historical references.
              </Typography>
            </Box>

            {error && (
              <Alert severity="error">
                {error}
              </Alert>
            )}

            {loading ? (
              <Typography
                variant="body2"
                color="text.secondary"
              >
                Checking deletion eligibility...
              </Typography>
            ) : eligibility ? (
              <>
                <Alert
                  severity={
                    eligibility.canDeletePermanently
                      ? 'warning'
                      : 'info'
                  }
                  variant="outlined"
                >
                  {eligibility.message}
                </Alert>

                {eligibility.references
                  .totalReferenceCount >
                  0 && (
                  <Stack
                    direction="row"
                    spacing={0.75}
                    sx={{
                      flexWrap: 'wrap',
                    }}
                  >
                    {referenceItems
                      .filter(
                        (
                          [
                            ,
                            count,
                          ],
                        ) =>
                          count >
                          0,
                      )
                      .map(
                        (
                          [
                            label,
                            count,
                          ],
                        ) => (
                          <Chip
                            key={label}
                            size="small"
                            variant="outlined"
                            label={`${label}: ${count}`}
                          />
                        ),
                      )}
                  </Stack>
                )}

                <Button
                  color="error"
                  variant="outlined"
                  startIcon={
                    <DeleteForeverRoundedIcon />
                  }
                  disabled={
                    !eligibility.canDeletePermanently
                  }
                  onClick={() => {
                    setConfirmation('')
                    setDialogOpen(true)
                  }}
                  sx={{
                    alignSelf: 'flex-start',
                  }}
                >
                  Permanently delete Framework
                </Button>
              </>
            ) : null}
          </Stack>
        </CardContent>
      </Card>

      <Dialog
        open={dialogOpen}
        onClose={() => {
          if (!deleting) {
            setDialogOpen(false)
            setConfirmation('')
          }
        }}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Permanently delete Framework?
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt: 0.5,
            }}
          >
            <Alert severity="error">
              This operation permanently deletes the unused draft Framework, its draft versions, hierarchy nodes, and scoring configuration. It cannot be undone.
            </Alert>

            <Typography variant="body2">
              To confirm, type the Framework code:
              {' '}
              <strong>
                {framework.code}
              </strong>
            </Typography>

            <TextField
              autoFocus
              label="Framework code"
              value={confirmation}
              onChange={
                event =>
                  setConfirmation(
                    event.target.value,
                  )
              }
              error={
                confirmation.length >
                  0 &&
                !confirmationMatches
              }
              helperText={
                confirmation.length >
                  0 &&
                !confirmationMatches
                  ? 'The Framework code does not match.'
                  : 'Exact match required.'
              }
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            onClick={() => {
              setDialogOpen(false)
              setConfirmation('')
            }}
            disabled={deleting}
          >
            Cancel
          </Button>

          <Button
            color="error"
            variant="contained"
            startIcon={
              <DeleteForeverRoundedIcon />
            }
            disabled={
              deleting ||
              !confirmationMatches ||
              !eligibility
                ?.canDeletePermanently
            }
            onClick={() =>
              void handleDelete()
            }
          >
            Delete permanently
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}