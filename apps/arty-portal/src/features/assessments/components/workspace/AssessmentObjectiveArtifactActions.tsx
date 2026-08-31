import {
  useCallback,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  createArtifactEvidenceRequest,
} from '../../../../services/api/artifactEvidenceRequests'

import {
  linkOrganizationArtifactToAssessment,
  listOrganizationArtifacts,
  type OrganizationArtifactLibraryItem,
} from '../../../../services/api/organizationArtifacts'

import {
  createObjectiveEvidenceRequestCommand,
  createObjectiveExistingArtifactLinkCommand,
  type ObjectiveArtifactContext,
} from '../../models/assessmentArtifactEvidenceModel'

type Props = {
  organizationId: string
  assessmentId: string
  requirementNodeId: string | null
  objectiveNodeId: string
  objectiveCode: string
  canView: boolean
  onChanged: () => Promise<void> | void
}

function errorMessage(
  error: unknown,
  fallback: string,
) {
  if (
    error &&
    typeof error ===
      'object' &&
    'message' in error &&
    typeof error.message ===
      'string' &&
    error.message.trim()
  ) {
    return error.message
  }

  return fallback
}

export default function AssessmentObjectiveArtifactActions({
  organizationId,
  assessmentId,
  requirementNodeId,
  objectiveNodeId,
  objectiveCode,
  canView,
  onChanged,
}: Props) {
  const [
    requestOpen,
    setRequestOpen,
  ] =
    useState(
      false,
    )

  const [
    requestTitle,
    setRequestTitle,
  ] =
    useState(
      '',
    )

  const [
    evidenceNeeded,
    setEvidenceNeeded,
  ] =
    useState(
      '',
    )

  const [
    requestDescription,
    setRequestDescription,
  ] =
    useState(
      '',
    )

  const [
    requestSubmitting,
    setRequestSubmitting,
  ] =
    useState(
      false,
    )

  const [
    requestError,
    setRequestError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    linkOpen,
    setLinkOpen,
  ] =
    useState(
      false,
    )

  const [
    linkSearch,
    setLinkSearch,
  ] =
    useState(
      '',
    )

  const [
    artifactOptions,
    setArtifactOptions,
  ] =
    useState<
      OrganizationArtifactLibraryItem[]
    >(
      [],
    )

  const [
    selectedArtifactId,
    setSelectedArtifactId,
  ] =
    useState(
      '',
    )

  const [
    linkLoading,
    setLinkLoading,
  ] =
    useState(
      false,
    )

  const [
    linkSubmitting,
    setLinkSubmitting,
  ] =
    useState(
      false,
    )

  const [
    linkError,
    setLinkError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    success,
    setSuccess,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const normalizedRequirementNodeId =
    requirementNodeId?.trim() ||
    null

  const context =
    useMemo<
      ObjectiveArtifactContext
    >(
      () => ({
        organizationId,
        assessmentId,
        requirementNodeId:
          normalizedRequirementNodeId,
        objectiveNodeId,
        objectiveCode,
      }),
      [
        assessmentId,
        normalizedRequirementNodeId,
        objectiveCode,
        objectiveNodeId,
        organizationId,
      ],
    )

  const canMutate =
    canView &&
    Boolean(
      normalizedRequirementNodeId,
    )

  const trustedArtifactOptions =
    useMemo(
      () =>
        artifactOptions.filter(
          artifact =>
            Boolean(
              artifact
                .currentFinalizedVersionId,
            ),
        ),
      [
        artifactOptions,
      ],
    )

  const loadArtifactOptions =
    useCallback(
      async () => {
        setLinkLoading(
          true,
        )

        setLinkError(
          null,
        )

        try {
          const result =
            await listOrganizationArtifacts(
              organizationId,
              {
                search:
                  linkSearch.trim() ||
                  undefined,
                page:
                  1,
                pageSize:
                  50,
              },
            )

          setArtifactOptions(
            result.items,
          )

          setSelectedArtifactId(
            current =>
              result.items.some(
                artifact =>
                  artifact.artifactId ===
                    current &&
                  Boolean(
                    artifact
                      .currentFinalizedVersionId,
                  ),
              )
                ? current
                : '',
          )
        } catch (
          error
        ) {
          setArtifactOptions(
            [],
          )

          setSelectedArtifactId(
            '',
          )

          setLinkError(
            errorMessage(
              error,
              'Organization Artifacts could not be loaded in the current access context.',
            ),
          )
        } finally {
          setLinkLoading(
            false,
          )
        }
      },
      [
        linkSearch,
        organizationId,
      ],
    )


  function openEvidenceRequest() {
    setSuccess(
      null,
    )

    setRequestError(
      null,
    )

    setRequestTitle(
      `Evidence for ${objectiveCode}`,
    )

    setEvidenceNeeded(
      '',
    )

    setRequestDescription(
      '',
    )

    setRequestOpen(
      true,
    )
  }

  async function submitEvidenceRequest() {
    if (
      !canMutate ||
      !requestTitle.trim() ||
      !evidenceNeeded.trim()
    ) {
      setRequestError(
        !normalizedRequirementNodeId
          ? 'Parent Requirement context is required before an Objective Evidence Request can be created.'
          : 'Title and Evidence Needed are required.',
      )

      return
    }

    setRequestSubmitting(
      true,
    )

    setRequestError(
      null,
    )

    try {
      const command =
        createObjectiveEvidenceRequestCommand(
          context,
        )

      await createArtifactEvidenceRequest(
        command.organizationId,
        command.assessmentId,
        {
          ...command.request,
          title:
            requestTitle.trim(),
          evidenceNeeded:
            evidenceNeeded.trim(),
          description:
            requestDescription.trim() ||
            null,
        },
      )

      setRequestOpen(
        false,
      )

      setSuccess(
        'Evidence Request created for this Objective.',
      )

      await onChanged()
    } catch (
      error
    ) {
      setRequestError(
        errorMessage(
          error,
          'Evidence Request could not be created.',
        ),
      )
    } finally {
      setRequestSubmitting(
        false,
      )
    }
  }

  function openExistingArtifact() {
    setSuccess(
      null,
    )

    setLinkError(
      null,
    )

    setSelectedArtifactId(
      '',
    )

    setLinkOpen(
      true,
    )

    void loadArtifactOptions()
  }

  async function submitExistingArtifact() {
    if (!canMutate) {
      setLinkError(
        'Parent Requirement context is required before an Artifact can be linked to this Objective.',
      )

      return
    }

    const selectedArtifact =
      artifactOptions.find(
        artifact =>
          artifact.artifactId ===
          selectedArtifactId,
      )

    const artifactVersionId =
      selectedArtifact
        ?.currentFinalizedVersionId

    if (
      !selectedArtifact ||
      !artifactVersionId
    ) {
      setLinkError(
        'Select an Organization Artifact with a trusted finalized version.',
      )

      return
    }

    setLinkSubmitting(
      true,
    )

    setLinkError(
      null,
    )

    try {
      const command =
        createObjectiveExistingArtifactLinkCommand(
          context,
          artifactVersionId,
        )

      await linkOrganizationArtifactToAssessment(
        command.organizationId,
        selectedArtifact.artifactId,
        command.assessmentId,
        command.request,
      )

      setLinkOpen(
        false,
      )

      setSuccess(
        'Existing Organization Artifact linked to this Objective.',
      )

      await onChanged()
    } catch (
      error
    ) {
      setLinkError(
        errorMessage(
          error,
          'The Organization Artifact could not be linked.',
        ),
      )
    } finally {
      setLinkSubmitting(
        false,
      )
    }
  }

  if (!canView) {
    return null
  }

  return (
    <>
      <Stack
        spacing={1.25}
      >
        {!normalizedRequirementNodeId && (
          <Alert
            severity="warning"
          >
            Parent Requirement context is unavailable. Artifact mutations are disabled so Arty does not create incomplete Assessment relationships.
          </Alert>
        )}

        {success && (
          <Alert
            severity="success"
            onClose={() =>
              setSuccess(
                null,
              )
            }
          >
            {success}
          </Alert>
        )}

        <Stack
          direction={{
            xs:
              'column',
            sm:
              'row',
          }}
          spacing={1}
          sx={{
            alignItems: {
              xs:
                'stretch',
              sm:
                'center',
            },
            flexWrap:
              'wrap',
          }}
        >
          <Button
            variant="contained"
            disabled={
              !canMutate
            }
            onClick={
              openEvidenceRequest
            }
          >
            Create Evidence Request
          </Button>

          <Button
            variant="outlined"
            disabled={
              !canMutate
            }
            onClick={
              openExistingArtifact
            }
          >
            Link Existing Artifact
          </Button>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Existing evidence is related to this Assessment and Objective without creating another Artifact.
          </Typography>
        </Stack>
      </Stack>

      <Dialog
        open={
          requestOpen
        }
        onClose={() =>
          !requestSubmitting &&
          setRequestOpen(
            false,
          )
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Create Evidence Request
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            {requestError && (
              <Alert
                severity="error"
              >
                {requestError}
              </Alert>
            )}

            <TextField
              label="Title"
              value={
                requestTitle
              }
              required
              onChange={
                event =>
                  setRequestTitle(
                    event.target.value,
                  )
              }
            />

            <TextField
              label="Evidence Needed"
              value={
                evidenceNeeded
              }
              required
              multiline
              minRows={3}
              onChange={
                event =>
                  setEvidenceNeeded(
                    event.target.value,
                  )
              }
            />

            <TextField
              label="Description"
              value={
                requestDescription
              }
              multiline
              minRows={2}
              onChange={
                event =>
                  setRequestDescription(
                    event.target.value,
                  )
              }
            />

            <Alert
              severity="info"
            >
              The request will retain this Objective and its parent Requirement context.
            </Alert>
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              requestSubmitting
            }
            onClick={() =>
              setRequestOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              requestSubmitting ||
              !requestTitle.trim() ||
              !evidenceNeeded.trim()
            }
            onClick={() =>
              void submitEvidenceRequest()
            }
          >
            Create Evidence Request
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={
          linkOpen
        }
        onClose={() =>
          !linkSubmitting &&
          setLinkOpen(
            false,
          )
        }
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>
          Link Existing Organization Artifact
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            {linkError && (
              <Alert
                severity="error"
              >
                {linkError}
              </Alert>
            )}

            <Stack
              direction={{
                xs:
                  'column',
                sm:
                  'row',
              }}
              spacing={1}
            >
              <TextField
                label="Search Organization Artifacts"
                value={
                  linkSearch
                }
                fullWidth
                onChange={
                  event =>
                    setLinkSearch(
                      event.target.value,
                    )
                }
              />

              <Button
                variant="outlined"
                disabled={
                  linkLoading
                }
                onClick={() =>
                  void loadArtifactOptions()
                }
              >
                Search
              </Button>
            </Stack>

            <TextField
              select
              label="Organization Artifact"
              value={
                selectedArtifactId
              }
              disabled={
                linkLoading
              }
              helperText={
                linkLoading
                  ? 'Loading Organization Artifacts...'
                  : trustedArtifactOptions.length ===
                      0
                    ? 'No trusted finalized Organization Artifacts matched the current search.'
                    : 'Only Artifacts with a current finalized version are eligible for Objective reuse.'
              }
              onChange={
                event =>
                  setSelectedArtifactId(
                    event.target.value,
                  )
              }
            >
              {trustedArtifactOptions.map(
                artifact => (
                  <MenuItem
                    key={
                      artifact.artifactId
                    }
                    value={
                      artifact.artifactId
                    }
                  >
                    {artifact.name} — {artifact.status}
                  </MenuItem>
                ),
              )}
            </TextField>

            <Alert
              severity="info"
            >
              This creates relationships to the existing canonical Organization Artifact. The Artifact record and file are not copied.
            </Alert>
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              linkSubmitting
            }
            onClick={() =>
              setLinkOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              linkSubmitting ||
              !selectedArtifactId
            }
            onClick={() =>
              void submitExistingArtifact()
            }
          >
            Link Existing Artifact
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}