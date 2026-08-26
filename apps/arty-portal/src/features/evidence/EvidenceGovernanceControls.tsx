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
  Divider,
  FormControlLabel,
  MenuItem,
  Stack,
  Switch,
  TextField,
  Typography,
} from '@mui/material'

import DownloadRoundedIcon from '@mui/icons-material/DownloadRounded'
import GavelRoundedIcon from '@mui/icons-material/GavelRounded'
import LinkRoundedIcon from '@mui/icons-material/LinkRounded'
import SaveRoundedIcon from '@mui/icons-material/SaveRounded'

import {
  authorizeEvidenceDownload,
  listEvidenceReuseCandidates,
  reuseEvidence,
  updateEvidenceRetention,
  type EvidenceReuseCandidate,
} from '../../services/api/evidenceGovernance'

import {
  type EvidenceDecision,
  type EvidenceRetention,
  type EvidenceReuseLineage,
} from '../../services/api/evidence'

type WritableDownload = {
  write:
    (
      data: Uint8Array,
    ) => Promise<void>

  close:
    () => Promise<void>

  abort:
    (
      reason?: unknown,
    ) => Promise<void>
}

type SaveFileHandle = {
  createWritable:
    () => Promise<WritableDownload>
}

type SaveFilePicker = (
  options: {
    suggestedName: string
  },
) => Promise<SaveFileHandle>

type WindowWithSavePicker =
  Window & {
    showSaveFilePicker?:
      SaveFilePicker
  }

type Props = {
  organizationId: string
  assessmentId: string
  artifactId: string
  versionId: string
  retention: EvidenceRetention | null
  downloadDecision:
    EvidenceDecision | null
  reuses: EvidenceReuseLineage[]
  canDownload: boolean
  canManageRetention: boolean
  canReuse: boolean
  readOnly: boolean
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
      'The evidence governance operation failed.'
    )
  }

  return caught instanceof Error
    ? caught.message
    : 'The evidence governance operation failed.'
}

function toLocalInput(
  value: string | null | undefined,
) {
  if (!value) {
    return ''
  }

  const date =
    new Date(value)

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return ''
  }

  const local =
    new Date(
      date.getTime() -
      date.getTimezoneOffset() *
        60_000,
    )

  return local
    .toISOString()
    .slice(
      0,
      16,
    )
}

function shortId(
  value:
    string | null | undefined,
) {
  if (!value) {
    return 'Unknown'
  }

  return value.length > 12
    ? `${value.slice(0, 8)}...`
    : value
}

async function
  executeAuthorizedDownload(
    downloadUri: string,
    expiresAtUtc: string,
    requiredHeaders:
      Record<string, string>,
    fileName: string,
  ) {
  const url =
    new URL(
      downloadUri,
    )

  if (
    url.protocol !== 'https:'
  ) {
    throw new Error(
      'The storage provider returned an insecure download URL.',
    )
  }

  const expiresAt =
    new Date(
      expiresAtUtc,
    )

  if (
    Number.isNaN(
      expiresAt.getTime(),
    ) ||
    expiresAt.getTime() <=
      Date.now()
  ) {
    throw new Error(
      'The secure download authorization has already expired.',
    )
  }

  const headerEntries =
    Object.entries(
      requiredHeaders,
    )

  if (
    headerEntries.length === 0
  ) {
    const anchor =
      document.createElement(
        'a',
      )

    anchor.href =
      url.toString()

    anchor.target =
      '_blank'

    anchor.rel =
      'noopener noreferrer'

    anchor.download =
      fileName

    document.body.appendChild(
      anchor,
    )

    anchor.click()
    anchor.remove()

    return
  }

  const picker =
    (
      window as
        WindowWithSavePicker
    ).showSaveFilePicker

  if (!picker) {
    throw new Error(
      'This storage provider requires header-bound streaming. Use a supported Chromium-based browser for large secure downloads.',
    )
  }

  const handle =
    await picker({
      suggestedName:
        fileName,
    })

  const writable =
    await handle.createWritable()

  try {
    const response =
      await fetch(
        url.toString(),
        {
          method: 'GET',
          headers:
            requiredHeaders,
          credentials:
            'omit',
          cache:
            'no-store',
          redirect:
            'follow',
          referrerPolicy:
            'no-referrer',
        },
      )

    if (
      !response.ok ||
      !response.body
    ) {
      throw new Error(
        `Storage download failed with HTTP ${response.status}.`,
      )
    }

    const reader =
      response.body
        .getReader()

    while (true) {
      const {
        done,
        value,
      } =
        await reader.read()

      if (done) {
        break
      }

      if (value) {
        await writable.write(
          value,
        )
      }
    }

    await writable.close()
  } catch (caught) {
    await writable
      .abort(caught)
      .catch(() => undefined)

    throw caught
  }
}

export default function
  EvidenceGovernanceControls({
    organizationId,
    assessmentId,
    artifactId,
    versionId,
    retention,
    downloadDecision,
    reuses,
    canDownload,
    canManageRetention,
    canReuse,
    readOnly,
    onChanged,
  }: Props) {
  const [
    retainUntilLocal,
    setRetainUntilLocal,
  ] =
    useState(
      () =>
        toLocalInput(
          retention
            ?.retainUntilUtc,
        ),
    )

  const [
    legalHold,
    setLegalHold,
  ] =
    useState(
      () =>
        retention
          ?.legalHold ??
        false,
    )

  const [
    legalHoldReason,
    setLegalHoldReason,
  ] =
    useState(
      () =>
        retention
          ?.legalHoldReason ??
        '',
    )

  const [
    candidates,
    setCandidates,
  ] =
    useState<
      EvidenceReuseCandidate[]
    >([])

  const [
    candidateKey,
    setCandidateKey,
  ] =
    useState('')

  const [
    busy,
    setBusy,
  ] =
    useState(false)

  const [
    loadingCandidates,
    setLoadingCandidates,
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

  const selectedCandidate =
    useMemo(
      () =>
        candidates.find(
          candidate =>
            `${candidate.targetAssessmentArtifactRequirementId}:${candidate.sourceArtifactVersionId}` ===
            candidateKey,
        ) ?? null,
      [
        candidates,
        candidateKey,
      ],
    )

  const relevantLineage =
    useMemo(
      () =>
        reuses.filter(
          lineage =>
            lineage.targetArtifactId ===
              artifactId ||
            lineage.sourceArtifactId ===
              artifactId,
        ),
      [
        reuses,
        artifactId,
      ],
    )

  async function
    handleDownload() {
    if (
      !canDownload ||
      !downloadDecision
        ?.allowed
    ) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      const authorization =
        await authorizeEvidenceDownload(
          organizationId,
          assessmentId,
          artifactId,
          versionId,
        )

      await executeAuthorizedDownload(
        authorization.downloadUri,
        authorization.expiresAtUtc,
        authorization.requiredHeaders,
        authorization.fileName,
      )

      setNotice(
        'Secure download authorization issued.',
      )
    } catch (caught) {
      if (
        caught instanceof
          DOMException &&
        caught.name ===
          'AbortError'
      ) {
        setNotice(
          'Download canceled.',
        )

        return
      }

      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function
    handleRetentionSave() {
    if (
      !canManageRetention ||
      readOnly
    ) {
      return
    }

    if (
      legalHold &&
      !legalHoldReason.trim()
    ) {
      setError(
        'A legal-hold reason is required.',
      )

      return
    }

    let retainUntilUtc:
      string | null =
        null

    if (
      retainUntilLocal
    ) {
      const date =
        new Date(
          retainUntilLocal,
        )

      if (
        Number.isNaN(
          date.getTime(),
        )
      ) {
        setError(
          'Retention deadline is invalid.',
        )

        return
      }

      retainUntilUtc =
        date.toISOString()
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      await updateEvidenceRetention(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
        retainUntilUtc,
        legalHold,
        legalHold
          ? legalHoldReason.trim()
          : null,
        retention
          ?.concurrencyToken ??
          null,
      )

      setNotice(
        legalHold
          ? 'Retention and legal hold updated.'
          : 'Retention policy updated.',
      )

      await onChanged()
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setBusy(false)
    }
  }

  async function
    handleLoadCandidates() {
    if (
      !canReuse ||
      readOnly
    ) {
      return
    }

    setLoadingCandidates(
      true,
    )

    setError(null)
    setNotice(null)

    try {
      const result =
        await listEvidenceReuseCandidates(
          organizationId,
          assessmentId,
        )

      setCandidates(
        result,
      )

      setCandidateKey(
        '',
      )

      if (
        result.length === 0
      ) {
        setNotice(
          'No currently eligible finalized evidence matches an unfilled requirement in this assessment.',
        )
      }
    } catch (caught) {
      setError(
        errorMessage(caught),
      )
    } finally {
      setLoadingCandidates(
        false,
      )
    }
  }

  async function
    handleReuse() {
    if (
      !selectedCandidate ||
      !canReuse ||
      readOnly
    ) {
      return
    }

    setBusy(true)
    setError(null)
    setNotice(null)

    try {
      const result =
        await reuseEvidence(
          organizationId,
          assessmentId,
          selectedCandidate,
        )

      setNotice(
        result.wasCreated
          ? 'Finalized evidence was reused into the selected requirement. The target copy remains governed by this assessment lifecycle.'
          : 'This evidence reuse already exists.',
      )

      setCandidates([])
      setCandidateKey('')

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
    <Stack spacing={2}>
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

      <Card>
        <CardContent>
          <Stack
            direction={{
              xs: 'column',
              md: 'row',
            }}
            spacing={2}
            sx={{
              justifyContent:
                'space-between',
              alignItems: {
                xs: 'stretch',
                md: 'center',
              },
            }}
          >
            <Box>
              <Typography variant="h6">
                Secure evidence retrieval
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt: 0.5,
                }}
              >
                Arty authorizes the exact
                immutable evidence version
                against the active target
                tenant before the storage
                provider issues a short-lived
                retrieval authorization.
              </Typography>
            </Box>

            <Button
              variant="contained"
              startIcon={
                <DownloadRoundedIcon />
              }
              disabled={
                busy ||
                !canDownload ||
                !downloadDecision
                  ?.allowed
              }
              onClick={() =>
                void handleDownload()
              }
            >
              Download evidence
            </Button>
          </Stack>

          {!canDownload && (
            <Alert
              severity="info"
              sx={{
                mt: 2,
              }}
            >
              Your current permission set
              does not permit evidence
              downloads.
            </Alert>
          )}

          {canDownload &&
            downloadDecision &&
            !downloadDecision.allowed && (
              <Alert
                severity="warning"
                sx={{
                  mt: 2,
                }}
              >
                Download is currently
                blocked by evidence
                governance:{' '}
                {downloadDecision.message ??
                  downloadDecision.reason ??
                  downloadDecision.code}
              </Alert>
            )}
        </CardContent>
      </Card>

      {canManageRetention && (
        <Card>
          <CardContent>
            <Stack
              direction="row"
              spacing={1}
              sx={{
                alignItems:
                  'center',
              }}
            >
              <GavelRoundedIcon />

              <Typography variant="h6">
                Retention & legal hold
              </Typography>
            </Stack>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt: 0.75,
              }}
            >
              Retention applies to this
              immutable evidence version.
              A legal hold blocks purge
              regardless of the retention
              deadline.
            </Typography>

            {readOnly ? (
              <Alert
                severity="info"
                sx={{
                  mt: 2,
                }}
              >
                Governance changes are
                disabled in the current
                read-only assessment state.
              </Alert>
            ) : (
              <Stack
                spacing={2}
                sx={{
                  mt: 2,
                }}
              >
                <TextField
                  type="datetime-local"
                  label="Retain until"
                  value={
                    retainUntilLocal
                  }
                  onChange={event =>
                    setRetainUntilLocal(
                      event.target.value,
                    )
                  }
                  disabled={busy}
                  slotProps={{
                    inputLabel: {
                      shrink: true,
                    },
                  }}
                  helperText="Leave blank for indefinite retention."
                />

                <FormControlLabel
                  control={
                    <Switch
                      checked={
                        legalHold
                      }
                      onChange={event =>
                        setLegalHold(
                          event.target.checked,
                        )
                      }
                      disabled={busy}
                    />
                  }
                  label="Place this evidence version on legal hold"
                />

                {legalHold && (
                  <TextField
                    fullWidth
                    multiline
                    minRows={2}
                    label="Legal-hold reason"
                    value={
                      legalHoldReason
                    }
                    onChange={event =>
                      setLegalHoldReason(
                        event.target.value,
                      )
                    }
                    disabled={busy}
                    required
                  />
                )}

                <Stack
                  direction="row"
                  spacing={1}
                  sx={{
                    alignItems:
                      'center',
                    flexWrap:
                      'wrap',
                  }}
                >
                  <Button
                    variant="contained"
                    startIcon={
                      <SaveRoundedIcon />
                    }
                    disabled={busy}
                    onClick={() =>
                      void handleRetentionSave()
                    }
                  >
                    Save governance
                  </Button>

                  <Chip
                    size="small"
                    label={
                      retention
                        ?.hasExplicitPolicy
                        ? 'Version policy persisted'
                        : 'Default / indefinite'
                    }
                  />

                  {retention
                    ?.legalHold && (
                    <Chip
                      size="small"
                      label="Legal hold active"
                    />
                  )}
                </Stack>
              </Stack>
            )}
          </CardContent>
        </Card>
      )}

      <Card>
        <CardContent>
          <Stack
            direction="row"
            spacing={1}
            sx={{
              alignItems:
                'center',
            }}
          >
            <LinkRoundedIcon />

            <Typography variant="h6">
              Evidence reuse & lineage
            </Typography>
          </Stack>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt: 0.75,
            }}
          >
            Reuse preserves the immutable
            source version and creates a
            target-assessment evidence
            instance with its own workflow,
            retention, and QA lifecycle.
          </Typography>

          {canReuse &&
            !readOnly && (
              <Stack
                spacing={1.5}
                sx={{
                  mt: 2,
                }}
              >
                <Button
                  variant="outlined"
                  disabled={
                    busy ||
                    loadingCandidates
                  }
                  onClick={() =>
                    void handleLoadCandidates()
                  }
                >
                  {loadingCandidates
                    ? 'Finding eligible evidence...'
                    : 'Find reusable evidence'}
                </Button>

                {candidates.length >
                  0 && (
                  <>
                    <TextField
                      select
                      fullWidth
                      label="Reusable evidence"
                      value={
                        candidateKey
                      }
                      onChange={event =>
                        setCandidateKey(
                          event.target.value,
                        )
                      }
                      disabled={busy}
                    >
                      {candidates.map(
                        candidate => {
                          const key =
                            `${candidate.targetAssessmentArtifactRequirementId}:${candidate.sourceArtifactVersionId}`

                          return (
                            <MenuItem
                              key={key}
                              value={key}
                            >
                              {
                                candidate.targetName
                              }{' '}
                              ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚ Ãƒâ€šÃ‚Â{' '}
                              {
                                candidate.sourceAssessmentName
                              }{' '}
                              /{' '}
                              {
                                candidate.sourceArtifactName
                              }{' '}
                              (v
                              {
                                candidate.sourceVersionNumber
                              })
                            </MenuItem>
                          )
                        },
                      )}
                    </TextField>

                    {selectedCandidate && (
                      <Alert severity="info">
                        Source file:{' '}
                        {
                          selectedCandidate.sourceFileName
                        }
                        . The backend will
                        re-evaluate freshness,
                        malware verification,
                        exact definition version,
                        and tenant scope before
                        reuse.
                      </Alert>
                    )}

                    <Button
                      variant="contained"
                      disabled={
                        busy ||
                        !selectedCandidate
                      }
                      onClick={() =>
                        void handleReuse()
                      }
                    >
                      Reuse selected evidence
                    </Button>
                  </>
                )}
              </Stack>
            )}

          {readOnly &&
            canReuse && (
              <Alert
                severity="info"
                sx={{
                  mt: 2,
                }}
              >
                Evidence reuse is disabled
                because the assessment is
                read only.
              </Alert>
            )}

          <Divider
            sx={{
              my: 2,
            }}
          />

          <Typography variant="subtitle2">
            Lineage involving this evidence
          </Typography>

          <Stack
            spacing={1}
            sx={{
              mt: 1,
            }}
          >
            {relevantLineage.length ===
              0 && (
              <Typography
                variant="body2"
                color="text.secondary"
              >
                No reuse lineage is recorded
                for this evidence item.
              </Typography>
            )}

            {relevantLineage.map(
              lineage => (
                <Box
                  key={`${lineage.sourceArtifactVersionId}:${lineage.targetArtifactVersionId}`}
                  sx={{
                    p: 1.25,
                    border: 1,
                    borderColor:
                      'divider',
                    borderRadius: 1,
                  }}
                >
                  <Typography variant="body2">
                    Source assessment:{' '}
                    <strong>
                      {shortId(
                        lineage.sourceAssessmentId,
                      )}
                    </strong>
                  </Typography>

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    Source version{' '}
                    {shortId(
                      lineage.sourceArtifactVersionId,
                    )}
                    {' ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚ ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ '}
                    target version{' '}
                    {shortId(
                      lineage.targetArtifactVersionId,
                    )}
                  </Typography>
                </Box>
              ),
            )}
          </Stack>
        </CardContent>
      </Card>
    </Stack>
  )
}
