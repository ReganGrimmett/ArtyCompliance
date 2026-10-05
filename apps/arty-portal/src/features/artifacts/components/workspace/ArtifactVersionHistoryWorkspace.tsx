import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'

import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material'

import {
  listOrganizationArtifactPublicationRevisions,
  listOrganizationArtifactVersions,
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactLibraryItem,
  OrganizationArtifactPublicationRevision,
  OrganizationArtifactPublicationStateResult,
  OrganizationArtifactVersionHistoryItem,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  organizationId: string
  focusedEvidenceVersionId?: string | null
  artifact:
    OrganizationArtifactLibraryItem
  publication:
    OrganizationArtifactPublicationStateResult | null
}

function formatDate(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return '—'
  }

  const parsed =
    new Date(
      value,
    )

  return Number.isNaN(
    parsed.getTime(),
  )
    ? value
    : parsed.toLocaleString()
}

function formatBytes(
  bytes: number,
) {
  if (
    !Number.isFinite(
      bytes,
    ) ||
    bytes <
      0
  ) {
    return '—'
  }

  if (bytes < 1024) {
    return `${bytes} B`
  }

  const units =
    [
      'KB',
      'MB',
      'GB',
      'TB',
    ]

  let value =
    bytes /
    1024

  let unit =
    0

  while (
    value >=
      1024 &&
    unit <
      units.length -
        1
  ) {
    value =
      value /
      1024

    unit +=
      1
  }

  return `${value.toFixed(
    value >=
      10
      ? 1
      : 2,
  )} ${units[unit]}`
}

export default function ArtifactVersionHistoryWorkspace(props: Props) {
  return <VersionHistory key={`${props.organizationId}:${props.artifact.artifactId}`} {...props} />
}
function VersionHistory(props: Props) {
  const [
    revisions,
    setRevisions,
  ] =
    useState<
      OrganizationArtifactPublicationRevision[]
    >([])

  const [
    evidenceVersions,
    setEvidenceVersions,
  ] =
    useState<
      OrganizationArtifactVersionHistoryItem[]
    >([])

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(null)

  const load =
    useCallback(
      async (
        signal?: AbortSignal,
      ) => {
        setLoading(true)
        setError(null)

        try {
          const [
            publicationRows,
            evidenceRows,
          ] =
            await Promise.all([
              listOrganizationArtifactPublicationRevisions(
                props.organizationId,
                props.artifact
                  .artifactId,
                signal,
              ),
              listOrganizationArtifactVersions(
                props.organizationId,
                props.artifact
                  .artifactId,
                signal,
              ),
            ])

          if (
            signal?.aborted
          ) {
            return
          }

          setRevisions(
            publicationRows,
          )

          if (!Array.isArray(evidenceRows) || evidenceRows.some(row => row.artifactId !== props.artifact.artifactId)) throw new Error('Unexpected Artifact evidence version scope.')

          setEvidenceVersions(
            evidenceRows,
          )
        } catch (caught) {
          if (
            signal?.aborted
          ) {
            return
          }

          setRevisions([])
          setEvidenceVersions([])

          setError(
            caught instanceof
              Error
              ? caught.message
              : 'Unable to load Artifact version history.',
          )
        } finally {
          if (
            !signal?.aborted
          ) {
            setLoading(false)
          }
        }
      },
      [
        props.artifact
          .artifactId,
        props.organizationId,
      ],
    )

  useEffect(
    () => {
      const controller =
        new AbortController()

      const timer =
        window.setTimeout(
          () => {
            void load(
              controller.signal,
            )
          },
          0,
        )

      return () => {
        window.clearTimeout(
          timer,
        )

        controller.abort()
      }
    },
    [
      load,
    ],
  )

  const selectedEvidence = evidenceVersions.find(version => version.versionId === props.focusedEvidenceVersionId)

  return (
    <Stack
      spacing={2}
      data-testid="artifact-version-history-workspace"
    >
      <Paper
        variant="outlined"
        sx={{
          p:
            2.5,
          borderRadius:
            3,
        }}
      >
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={2}
          sx={{
            alignItems: {
              xs:
                'stretch',
              md:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <Box>
            <Typography
              variant="h5"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Artifact Versions
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  0.5,
              }}
            >
              Published Artifact configuration versions are immutable. Evidence/file versions remain a separate governed version stream.
            </Typography>
          </Box>

          <Button
            variant="outlined"
            startIcon={
              loading
                ? (
                    <CircularProgress
                      size={16}
                    />
                  )
                : (
                    <RefreshRoundedIcon />
                  )
            }
            disabled={
              loading
            }
            onClick={() =>
              void load()
            }
          >
            Refresh Versions
          </Button>
        </Stack>

        <Stack
          direction="row"
          spacing={1}
          useFlexGap
          sx={{
            mt:
              2,
            flexWrap:
              'wrap',
          }}
        >
          <Chip
            label={
              `Publication: ${
                props.publication
                  ?.state ??
                'Unknown'
              }`
            }
          />

          <Chip
            variant="outlined"
            label={
              props.publication
                ?.currentApprovedVersionNumber
                ? `Current Approved: v${props.publication.currentApprovedVersionNumber}`
                : 'Current Approved: None'
            }
          />

          {props.publication
            ?.pendingVersionNumber && (
            <Chip
              variant="outlined"
              label={
                `Pending Approval: v${props.publication.pendingVersionNumber}`
              }
            />
          )}
        </Stack>
      </Paper>

      {!loading && !error && props.focusedEvidenceVersionId && <Alert severity={selectedEvidence ? 'info' : 'warning'}>
        {selectedEvidence ? `Selected collection evidence: v${selectedEvidence.versionNumber} · ${selectedEvidence.storageState}` : 'The requested evidence version could not be verified for this Artifact.'}
        {selectedEvidence && <Button color="inherit" onClick={() => document.getElementById(`artifact-evidence-${selectedEvidence.versionId}`)?.scrollIntoView({ block: 'center' })}>Show collection version</Button>}
      </Alert>}
      {error && (
        <Alert severity="error">
          {error}
        </Alert>
      )}

      <Paper
        variant="outlined"
        sx={{
          borderRadius:
            3,
          overflow:
            'hidden',
        }}
      >
        <Box
          sx={{
            px:
              2.5,
            py:
              2,
            borderBottom:
              1,
            borderColor:
              'divider',
          }}
        >
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                800,
            }}
          >
            Published Configuration Versions
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Every Publish creates a numbered immutable review snapshot.
          </Typography>
        </Box>

        {!loading &&
          !error &&
          revisions.length ===
            0 && (
          <Alert
            severity="info"
            variant="outlined"
            sx={{
              m:
                2,
            }}
          >
            No Artifact configuration version has been published yet.
          </Alert>
        )}

        {revisions.length >
          0 && (
          <TableContainer>
            <Table
              size="small"
              aria-label="Published Artifact configuration versions"
              sx={{
                minWidth:
                  980,
              }}
            >
              <TableHead>
                <TableRow>
                  <TableCell>
                    Version
                  </TableCell>
                  <TableCell>
                    Review State
                  </TableCell>
                  <TableCell>
                    Change Summary
                  </TableCell>
                  <TableCell>
                    Published By
                  </TableCell>
                  <TableCell>
                    Published
                  </TableCell>
                  <TableCell>
                    Reviewed By
                  </TableCell>
                  <TableCell>
                    Reviewed
                  </TableCell>
                  <TableCell>
                    Review Comment
                  </TableCell>
                  <TableCell>
                    Fingerprint
                  </TableCell>
                </TableRow>
              </TableHead>

              <TableBody>
                {revisions.map(
                  revision => (
                    <TableRow
                      key={
                        revision.revisionId
                      }
                      hover
                    >
                      <TableCell>
                        <Stack
                          direction="row"
                          spacing={0.75}
                          useFlexGap
                          sx={{
                            alignItems:
                              'center',
                            flexWrap:
                              'wrap',
                          }}
                        >
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight:
                                800,
                            }}
                          >
                            v{revision.versionNumber}
                          </Typography>

                          {revision.isCurrentApproved && (
                            <Chip
                              size="small"
                              label="Current Approved"
                            />
                          )}

                          {revision.isPendingReview && (
                            <Chip
                              size="small"
                              variant="outlined"
                              label="Pending Review"
                            />
                          )}
                        </Stack>
                      </TableCell>

                      <TableCell>
                        <Chip
                          size="small"
                          variant="outlined"
                          label={
                            revision.reviewState
                          }
                        />
                      </TableCell>

                      <TableCell
                        sx={{
                          minWidth:
                            260,
                          maxWidth:
                            420,
                          whiteSpace:
                            'normal',
                        }}
                      >
                        {revision.changeSummary}
                      </TableCell>

                      <TableCell>
                        {
                          revision.publishedByDisplayName ??
                          revision.publishedByUserId
                        }
                      </TableCell>

                      <TableCell>
                        {formatDate(
                          revision.publishedAtUtc,
                        )}
                      </TableCell>

                      <TableCell>
                        {
                          revision.reviewedByDisplayName ??
                          (
                            revision.reviewedByUserId ??
                            '—'
                          )
                        }
                      </TableCell>

                      <TableCell>
                        {formatDate(
                          revision.reviewedAtUtc,
                        )}
                      </TableCell>

                      <TableCell
                        sx={{
                          maxWidth:
                            320,
                          whiteSpace:
                            'normal',
                        }}
                      >
                        {
                          revision.reviewComment ??
                          '—'
                        }
                      </TableCell>

                      <TableCell>
                        <Typography
                          variant="caption"
                          sx={{
                            fontFamily:
                              'monospace',
                          }}
                        >
                          {
                            revision.contentFingerprint
                              .slice(
                                0,
                                12,
                              )
                          }…
                        </Typography>
                      </TableCell>
                    </TableRow>
                  ),
                )}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </Paper>

      <Paper
        variant="outlined"
        sx={{
          borderRadius:
            3,
          overflow:
            'hidden',
        }}
      >
        <Box
          sx={{
            px:
              2.5,
            py:
              2,
            borderBottom:
              1,
            borderColor:
              'divider',
          }}
        >
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                800,
            }}
          >
            Evidence / File Versions
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Storage-backed evidence versions preserve file identity, integrity hashes, and evidence lifecycle separately from Artifact configuration publishing.
          </Typography>
        </Box>

        {!loading &&
          !error &&
          evidenceVersions.length ===
            0 && (
          <Alert
            severity="info"
            variant="outlined"
            sx={{
              m:
                2,
            }}
          >
            No evidence/file versions exist for this Artifact.
          </Alert>
        )}

        {evidenceVersions.length >
          0 && (
          <TableContainer>
            <Table
              size="small"
              aria-label="Artifact evidence file versions"
              sx={{
                minWidth:
                  900,
              }}
            >
              <TableHead>
                <TableRow>
                  <TableCell>
                    Evidence Version
                  </TableCell>
                  <TableCell>
                    File
                  </TableCell>
                  <TableCell>
                    Lifecycle
                  </TableCell>
                  <TableCell>
                    Storage
                  </TableCell>
                  <TableCell>
                    Size
                  </TableCell>
                  <TableCell>
                    Created
                  </TableCell>
                  <TableCell>
                    Finalized
                  </TableCell>
                  <TableCell>
                    SHA-256
                  </TableCell>
                </TableRow>
              </TableHead>

              <TableBody>
                {evidenceVersions.map(
                  version => (
                    <TableRow
                      key={
                        version.versionId
                      }
                      id={`artifact-evidence-${version.versionId}`}
                      selected={version.versionId === props.focusedEvidenceVersionId}
                      aria-label={`Evidence version ${version.versionNumber}`}
                      hover
                    >
                      <TableCell>
                        <Stack
                          direction="row"
                          spacing={0.75}
                          useFlexGap
                          sx={{
                            alignItems:
                              'center',
                            flexWrap:
                              'wrap',
                          }}
                        >
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight:
                                800,
                            }}
                          >
                            v{version.versionNumber}
                          </Typography>

                          {props.artifact
                            .currentVersionId ===
                            version.versionId && (
                            <Chip
                              size="small"
                              label="Current Evidence"
                            />
                          )}

                          {props.artifact
                            .currentFinalizedVersionId ===
                            version.versionId && (
                            <Chip
                              size="small"
                              variant="outlined"
                              label="Current Finalized Evidence"
                            />
                          )}
                        </Stack>
                      </TableCell>

                      <TableCell>
                        {version.fileName}
                      </TableCell>

                      <TableCell>
                        {version.lifecycleState}
                      </TableCell>

                      <TableCell>
                        {version.storageState}
                      </TableCell>

                      <TableCell>
                        {formatBytes(
                          version.fileSizeBytes,
                        )}
                      </TableCell>

                      <TableCell>
                        {formatDate(
                          version.createdAtUtc,
                        )}
                      </TableCell>

                      <TableCell>
                        {formatDate(
                          version.finalizedAtUtc,
                        )}
                      </TableCell>

                      <TableCell>
                        <Typography
                          variant="caption"
                          sx={{
                            fontFamily:
                              'monospace',
                            overflowWrap:
                              'anywhere',
                          }}
                        >
                          {version.sha256Hash}
                        </Typography>
                      </TableCell>
                    </TableRow>
                  ),
                )}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </Paper>
    </Stack>
  )
}
