import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  Pagination,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  listOrganizationArtifactRichTextAttachments,
} from '../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactRichTextAttachmentCatalogItem,
} from '../../services/api/organizationArtifacts'

import type {
  GovernedRichTextAttachmentAssetContext,
} from './GovernedRichTextAttachmentExtension'

type Props = {
  attachmentAssets:
    GovernedRichTextAttachmentAssetContext
  onUploadNew: () => void
  onSelect: (
    item:
      OrganizationArtifactRichTextAttachmentCatalogItem,
  ) => void
  onClose: () => void
}

function formatBytes(
  value: number,
) {
  if (
    value <
    1024
  ) {
    return `${value} B`
  }

  if (
    value <
    1024 *
      1024
  ) {
    return `${(
      value /
      1024
    ).toFixed(
      1,
    )} KB`
  }

  return `${(
    value /
    (
      1024 *
      1024
    )
  ).toFixed(
    1,
  )} MB`
}

export default function GovernedRichTextAttachmentPicker({
  attachmentAssets,
  onUploadNew,
  onSelect,
  onClose,
}: Props) {
  const [
    searchDraft,
    setSearchDraft,
  ] =
    useState('')

  const [
    search,
    setSearch,
  ] =
    useState('')

  const [
    page,
    setPage,
  ] =
    useState(
      1,
    )

  const [
    items,
    setItems,
  ] =
    useState<
      OrganizationArtifactRichTextAttachmentCatalogItem[]
    >(
      [],
    )

  const [
    totalCount,
    setTotalCount,
  ] =
    useState(
      0,
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      true,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            setSearch(
              searchDraft.trim(),
            )

            setPage(
              1,
            )
          },
          250,
        )

      return () => {
        window.clearTimeout(
          timer,
        )
      }
    },
    [
      searchDraft,
    ],
  )

  useEffect(
    () => {
      const controller =
        new AbortController()

      const timer =
        window.setTimeout(
          () => {
            setLoading(
              true,
            )

            setError(
              null,
            )

            void (
              async () => {
                try {
                  const result =
                    await listOrganizationArtifactRichTextAttachments(
                      attachmentAssets.organizationId,
                      attachmentAssets.artifactId,
                      {
                        search,
                        page,
                        pageSize:
                          12,
                      },
                      controller.signal,
                    )

                  if (
                    controller
                      .signal
                      .aborted
                  ) {
                    return
                  }

                  setItems(
                    result.items,
                  )

                  setTotalCount(
                    result.totalCount,
                  )
                } catch (
                  caught
                ) {
                  if (
                    controller
                      .signal
                      .aborted
                  ) {
                    return
                  }

                  setItems(
                    [],
                  )

                  setTotalCount(
                    0,
                  )

                  setError(
                    caught instanceof
                      Error
                      ? caught.message
                      : 'Unable to load released governed attachments.',
                  )
                } finally {
                  if (
                    !controller
                      .signal
                      .aborted
                  ) {
                    setLoading(
                      false,
                    )
                  }
                }
              }
            )()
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
      attachmentAssets.artifactId,
      attachmentAssets.organizationId,
      page,
      search,
    ],
  )

  const totalPages =
    useMemo(
      () =>
        Math.max(
          1,
          Math.ceil(
            totalCount /
            12,
          ),
        ),
      [
        totalCount,
      ],
    )

  return (
    <Dialog
      open
      onClose={
        onClose
      }
      fullWidth
      maxWidth="md"
    >
      <DialogTitle>
        Insert Governed Attachment
      </DialogTitle>

      <DialogContent>
        <Stack
          spacing={2}
          sx={{
            pt:
              1,
          }}
        >
          <Typography
            variant="body2"
            color="text.secondary"
          >
            Only released, malware-clean attachments owned by this exact Organization Artifact are selectable.
          </Typography>

          <Stack
            direction={{
              xs:
                'column',
              sm:
                'row',
            }}
            spacing={1}
          >
            <Button
              variant="contained"
              onClick={
                onUploadNew
              }
            >
              Upload New Attachment
            </Button>

            <TextField
              size="small"
              label="Search released attachments"
              value={
                searchDraft
              }
              onChange={
                event =>
                  setSearchDraft(
                    event.target
                      .value,
                  )
              }
              fullWidth
            />
          </Stack>

          <Divider />

          {error && (
            <Alert
              severity="error"
              role="alert"
            >
              {error}
            </Alert>
          )}

          {loading ? (
            <Box
              sx={{
                minHeight:
                  160,
                display:
                  'grid',
                placeItems:
                  'center',
              }}
            >
              <CircularProgress
                size={28}
                aria-label="Loading released governed attachments"
              />
            </Box>
          ) : items.length ===
              0 ? (
            <Typography
              variant="body2"
              color="text.secondary"
            >
              No released attachments match this search.
            </Typography>
          ) : (
            <Stack
              spacing={1}
            >
              {items.map(
                item => (
                  <Button
                    key={
                      item.attachmentId
                    }
                    variant="outlined"
                    onClick={() =>
                      onSelect(
                        item,
                      )
                    }
                    sx={{
                      justifyContent:
                        'flex-start',
                      textAlign:
                        'left',
                      py:
                        1.25,
                      px:
                        1.5,
                    }}
                  >
                    <Stack
                      spacing={0.25}
                      sx={{
                        minWidth:
                          0,
                        width:
                          '100%',
                      }}
                    >
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            750,
                          overflow:
                            'hidden',
                          textOverflow:
                            'ellipsis',
                          whiteSpace:
                            'nowrap',
                        }}
                      >
                        {
                          item.fileName
                        }
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {
                          `${item.contentType} · ${formatBytes(
                            item.fileSizeBytes,
                          )}`
                        }
                      </Typography>
                    </Stack>
                  </Button>
                ),
              )}
            </Stack>
          )}

          {totalPages >
            1 && (
            <Pagination
              page={
                page
              }
              count={
                totalPages
              }
              onChange={(
                _event,
                value,
              ) =>
                setPage(
                  value,
                )
              }
            />
          )}
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          onClick={
            onClose
          }
        >
          Cancel
        </Button>
      </DialogActions>
    </Dialog>
  )
}
