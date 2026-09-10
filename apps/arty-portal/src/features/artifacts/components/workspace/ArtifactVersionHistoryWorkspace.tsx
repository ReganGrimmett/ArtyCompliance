// Step 237H: canonical Organization Artifact version history workspace.

import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'

import {
  Alert,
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
  listOrganizationArtifactVersions,
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactLibraryItem,
  OrganizationArtifactVersionHistoryItem,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  organizationId: string
  artifact:
    OrganizationArtifactLibraryItem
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

export default function ArtifactVersionHistoryWorkspace(
  props: Props,
) {
  const [
    versions,
    setVersions,
  ] =
    useState<
      OrganizationArtifactVersionHistoryItem[]
    >([])

  const [
    loading,
    setLoading,
  ] =
    useState(false)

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
          const loaded =
            await listOrganizationArtifactVersions(
              props.organizationId,
              props.artifact
                .artifactId,
              signal,
            )

          if (
            signal?.aborted
          ) {
            return
          }

          setVersions(
            loaded,
          )
        } catch (caught) {
          if (
            signal?.aborted
          ) {
            return
          }

          setVersions([])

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

      const timeoutId =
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
          timeoutId,
        )

        controller.abort()
      }
    },
    [
      load,
    ],
  )

  return (
    <Paper
      variant="outlined"
      data-testid="artifact-version-history-workspace"
      sx={{
        borderRadius:
          3,
        overflow:
          'hidden',
      }}
    >
      <Stack
        direction={{
          xs:
            'column',
          sm:
            'row',
        }}
        spacing={1.5}
        sx={{
          px:
            2.5,
          py:
            2,
          alignItems: {
            xs:
              'stretch',
            sm:
              'center',
          },
          justifyContent:
            'space-between',
          borderBottom:
            1,
          borderColor:
            'divider',
        }}
      >
        <Stack spacing={0.35}>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                800,
            }}
          >
            Versions
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Immutable evidence-version history for this canonical Organization Artifact.
          </Typography>
        </Stack>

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

      {error && (
        <Alert
          severity="error"
          sx={{
            m:
              2,
          }}
        >
          {error}
        </Alert>
      )}

      {!loading &&
        !error &&
        versions.length ===
          0 && (
        <Alert
          severity="info"
          variant="outlined"
          sx={{
            m:
              2,
          }}
        >
          No Artifact evidence versions have been created yet.
        </Alert>
      )}

      {versions.length >
        0 && (
        <TableContainer>
          <Table
            size="small"
            aria-label="Organization Artifact version history"
            sx={{
              minWidth:
                1050,
            }}
          >
            <TableHead>
              <TableRow>
                <TableCell>Version</TableCell>
                <TableCell>File</TableCell>
                <TableCell>Lifecycle</TableCell>
                <TableCell>Storage</TableCell>
                <TableCell>Size</TableCell>
                <TableCell>Created</TableCell>
                <TableCell>Finalized</TableCell>
                <TableCell>SHA-256</TableCell>
                <TableCell>Replaces</TableCell>
              </TableRow>
            </TableHead>

            <TableBody>
              {versions.map(
                version => (
                  <TableRow
                    key={
                      version.versionId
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
                          v{version.versionNumber}
                        </Typography>

                        {props.artifact
                          .currentVersionId ===
                          version.versionId && (
                          <Chip
                            size="small"
                            label="Current"
                          />
                        )}

                        {props.artifact
                          .currentFinalizedVersionId ===
                          version.versionId && (
                          <Chip
                            size="small"
                            variant="outlined"
                            label="Current Finalized"
                          />
                        )}
                      </Stack>
                    </TableCell>

                    <TableCell>
                      <Stack spacing={0.2}>
                        <Typography
                          variant="body2"
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {version.fileName}
                        </Typography>

                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          {version.contentType}
                        </Typography>
                      </Stack>
                    </TableCell>

                    <TableCell>
                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          version.lifecycleState
                        }
                      />
                    </TableCell>

                    <TableCell>
                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          version.storageState
                        }
                      />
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

                    <TableCell>
                      {version.replacesVersionId ??
                        '—'}
                    </TableCell>
                  </TableRow>
                ),
              )}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Paper>
  )
}
