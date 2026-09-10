import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  useEffect,
  useState,
} from 'react'

import {
  listOrganizationArtifactRichTextAssets,
} from '../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactRichTextAssetCatalogItem,
} from '../../services/api/organizationArtifacts'

import {
  loadOrganizationArtifactRichTextImagePreview,
} from '../../features/artifacts/services/organizationArtifactRichTextImagePreview'

import type {
  GovernedRichTextImageAssetContext,
} from './GovernedRichTextImageExtension'

type Props = {
  imageAssets:
    GovernedRichTextImageAssetContext
  onClose: () => void
  onSelect: (
    item:
      OrganizationArtifactRichTextAssetCatalogItem,
  ) => void
}

function formatBytes(
  value: number,
) {
  if (
    !Number.isFinite(
      value,
    ) ||
    value <=
      0
  ) {
    return '0 B'
  }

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

function formatDate(
  value: string,
) {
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

function GovernedImageCatalogPreview({
  imageAssets,
  item,
}: {
  imageAssets:
    GovernedRichTextImageAssetContext
  item:
    OrganizationArtifactRichTextAssetCatalogItem
}) {
  const [
    objectUrl,
    setObjectUrl,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    failed,
    setFailed,
  ] =
    useState(
      false,
    )

  useEffect(
    () => {
      const controller =
        new AbortController()

      let localObjectUrl:
        string |
        null =
          null

      const timer =
        globalThis.setTimeout(
          () => {
            void loadOrganizationArtifactRichTextImagePreview(
              imageAssets.organizationId,
              imageAssets.artifactId,
              item.assetId,
              controller.signal,
            )
              .then(
                preview => {
                  if (
                    controller
                      .signal
                      .aborted
                  ) {
                    return
                  }

                  localObjectUrl =
                    URL.createObjectURL(
                      preview.blob,
                    )

                  setObjectUrl(
                    localObjectUrl,
                  )
                },
              )
              .catch(
                () => {
                  if (
                    !controller
                      .signal
                      .aborted
                  ) {
                    setFailed(
                      true,
                    )
                  }
                },
              )
          },
          0,
        )

      return () => {
        globalThis.clearTimeout(
          timer,
        )

        controller.abort()

        if (localObjectUrl) {
          URL.revokeObjectURL(
            localObjectUrl,
          )
        }
      }
    },
    [
      imageAssets.artifactId,
      imageAssets.organizationId,
      item.assetId,
    ],
  )

  if (failed) {
    return (
      <Stack
        sx={{
          height:
            150,
          alignItems:
            'center',
          justifyContent:
            'center',
          bgcolor:
            'action.hover',
        }}
      >
        <Typography
          variant="caption"
          color="text.secondary"
        >
          Preview unavailable
        </Typography>
      </Stack>
    )
  }

  if (!objectUrl) {
    return (
      <Stack
        sx={{
          height:
            150,
          alignItems:
            'center',
          justifyContent:
            'center',
          bgcolor:
            'action.hover',
        }}
      >
        <CircularProgress
          size={
            24
          }
        />
      </Stack>
    )
  }

  return (
    <Box
      component="img"
      src={
        objectUrl
      }
      alt=""
      aria-hidden="true"
      draggable={
        false
      }
      sx={{
        display:
          'block',
        width:
          '100%',
        height:
          150,
        objectFit:
          'contain',
        bgcolor:
          'action.hover',
      }}
    />
  )
}

export default function GovernedRichTextImageAssetPicker(
  props: Props,
) {
  const [
    search,
    setSearch,
  ] =
    useState(
      '',
    )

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
      OrganizationArtifactRichTextAssetCatalogItem[]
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

  const pageSize =
    12

  useEffect(
    () => {
      const controller =
        new AbortController()

      const timer =
        globalThis.setTimeout(
          () => {
            setLoading(
              true,
            )

            setError(
              null,
            )

            void listOrganizationArtifactRichTextAssets(
              props.imageAssets
                .organizationId,
              props.imageAssets
                .artifactId,
              {
                search:
                  search.trim() ||
                  undefined,
                page,
                pageSize,
              },
              controller.signal,
            )
              .then(
                result => {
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
                },
              )
              .catch(
                caught => {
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
                      : 'Unable to load released governed images.',
                  )
                },
              )
              .finally(
                () => {
                  if (
                    !controller
                      .signal
                      .aborted
                  ) {
                    setLoading(
                      false,
                    )
                  }
                },
              )
          },
          250,
        )

      return () => {
        globalThis.clearTimeout(
          timer,
        )

        controller.abort()
      }
    },
    [
      page,
      props.imageAssets
        .artifactId,
      props.imageAssets
        .organizationId,
      search,
    ],
  )

  const pageCount =
    Math.max(
      1,
      Math.ceil(
        totalCount /
        pageSize,
      ),
    )

  return (
    <Dialog
      open
      onClose={
        props.onClose
      }
      fullWidth
      maxWidth="lg"
    >
      <DialogTitle>
        Select Existing Governed Image
      </DialogTitle>

      <DialogContent>
        <Stack
          spacing={
            2
          }
          sx={{
            pt:
              1,
          }}
        >
          <Alert
            severity="info"
            variant="outlined"
          >
            Only released, malware-clean images owned by this exact Organization Artifact are available for reuse.
          </Alert>

          <TextField
            size="small"
            label="Search images"
            placeholder="Search by file name"
            value={
              search
            }
            onChange={
              event => {
                setSearch(
                  event.target.value
                    .slice(
                      0,
                      200,
                    ),
                )

                setPage(
                  1,
                )
              }
            }
            slotProps={{
              htmlInput: {
                maxLength:
                  200,
              },
            }}
            fullWidth
          />

          {error && (
            <Alert
              severity="error"
              variant="outlined"
            >
              {error}
            </Alert>
          )}

          {loading ? (
            <Stack
              spacing={
                1
              }
              sx={{
                py:
                  7,
                alignItems:
                  'center',
              }}
            >
              <CircularProgress
                size={
                  28
                }
              />

              <Typography
                variant="body2"
                color="text.secondary"
              >
                Loading released governed images...
              </Typography>
            </Stack>
          ) : items.length ===
              0 ? (
            <Alert
              severity="info"
              variant="outlined"
            >
              No released governed images match the current search.
            </Alert>
          ) : (
            <Box
              sx={{
                display:
                  'grid',
                gridTemplateColumns: {
                  xs:
                    '1fr',
                  sm:
                    'repeat(2,minmax(0,1fr))',
                  lg:
                    'repeat(3,minmax(0,1fr))',
                },
                gap:
                  1.5,
              }}
            >
              {items.map(
                item => (
                  <Paper
                    key={
                      item.assetId
                    }
                    variant="outlined"
                    sx={{
                      overflow:
                        'hidden',
                      display:
                        'flex',
                      flexDirection:
                        'column',
                    }}
                  >
                    <GovernedImageCatalogPreview
                      imageAssets={
                        props.imageAssets
                      }
                      item={
                        item
                      }
                    />

                    <Stack
                      spacing={
                        1
                      }
                      sx={{
                        p:
                          1.5,
                        flex:
                          1,
                      }}
                    >
                      <Typography
                        variant="body2"
                        sx={{
                          fontWeight:
                            750,
                          overflowWrap:
                            'anywhere',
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
                          `${item.contentType} · ${formatBytes(item.fileSizeBytes)}`
                        }
                      </Typography>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {
                          `Released ${formatDate(item.releasedAtUtc)}`
                        }
                      </Typography>

                      <Button
                        size="small"
                        variant="contained"
                        onClick={() =>
                          props.onSelect(
                            item,
                          )
                        }
                        sx={{
                          mt:
                            'auto',
                          alignSelf:
                            'flex-start',
                        }}
                      >
                        Insert
                      </Button>
                    </Stack>
                  </Paper>
                ),
              )}
            </Box>
          )}

          {!loading &&
            totalCount >
              0 && (
            <Stack
              direction={{
                xs:
                  'column',
                sm:
                  'row',
              }}
              spacing={
                1
              }
              sx={{
                alignItems: {
                  xs:
                    'stretch',
                  sm:
                    'center',
                },
                justifyContent:
                  'space-between',
              }}
            >
              <Typography
                variant="caption"
                color="text.secondary"
              >
                {
                  `${totalCount} released image${totalCount === 1 ? '' : 's'} · Page ${page} of ${pageCount}`
                }
              </Typography>

              <Stack
                direction="row"
                spacing={
                  1
                }
              >
                <Button
                  size="small"
                  variant="outlined"
                  disabled={
                    page <=
                    1
                  }
                  onClick={() =>
                    setPage(
                      current =>
                        Math.max(
                          1,
                          current -
                            1,
                        ),
                    )
                  }
                >
                  Previous
                </Button>

                <Button
                  size="small"
                  variant="outlined"
                  disabled={
                    page >=
                    pageCount
                  }
                  onClick={() =>
                    setPage(
                      current =>
                        Math.min(
                          pageCount,
                          current +
                            1,
                        ),
                    )
                  }
                >
                  Next
                </Button>
              </Stack>
            </Stack>
          )}
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          onClick={
            props.onClose
          }
        >
          Cancel
        </Button>
      </DialogActions>
    </Dialog>
  )
}
