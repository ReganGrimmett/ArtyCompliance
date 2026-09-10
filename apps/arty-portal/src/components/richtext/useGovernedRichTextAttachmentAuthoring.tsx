import {
  Alert,
  Box,
  Button,
  LinearProgress,
  Stack,
  Typography,
} from '@mui/material'

import type {
  Editor,
} from '@tiptap/react'

import {
  useEffect,
  useRef,
  useState,
} from 'react'

import GovernedRichTextAttachmentPicker
  from './GovernedRichTextAttachmentPicker'

import type {
  GovernedRichTextAttachmentAssetContext,
} from './GovernedRichTextAttachmentExtension'

import type {
  OrganizationArtifactRichTextAttachmentCatalogItem,
} from '../../services/api/organizationArtifacts'

import {
  downloadOrganizationArtifactRichTextAttachment,
} from '../../features/artifacts/services/organizationArtifactRichTextAttachmentDownload'

import {
  uploadOrganizationArtifactRichTextAttachment,
  waitForOrganizationArtifactRichTextAttachmentSecurityRelease,
} from '../../features/artifacts/services/organizationArtifactRichTextAttachmentUpload'

import type {
  OrganizationArtifactRichTextAttachmentUploadProgress,
} from '../../features/artifacts/services/organizationArtifactRichTextAttachmentUpload'

type Options = {
  editor:
    Editor |
    null
  disabled: boolean
  attachmentAssets?:
    GovernedRichTextAttachmentAssetContext
}

const attachmentContentTypes =
  new Map([
    [
      'pdf',
      'application/pdf',
    ],
    [
      'docx',
      'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    ],
    [
      'xlsx',
      'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    ],
    [
      'pptx',
      'application/vnd.openxmlformats-officedocument.presentationml.presentation',
    ],
  ])

const genericBrowserContentTypes =
  new Set([
    '',
    'application/octet-stream',
    'application/zip',
  ])

function extensionOf(
  fileName: string,
) {
  const index =
    fileName.lastIndexOf(
      '.',
    )

  return index >=
      0
    ? fileName
        .slice(
          index +
            1,
        )
        .trim()
        .toLowerCase()
    : ''
}

function normalizeAttachmentFile(
  file: File,
) {
  const extension =
    extensionOf(
      file.name,
    )

  const canonicalContentType =
    attachmentContentTypes.get(
      extension,
    )

  if (!canonicalContentType) {
    throw new Error(
      'Only PDF, DOCX, XLSX, and PPTX attachments can be inserted.',
    )
  }

  const browserContentType =
    file.type
      .trim()
      .toLowerCase()

  if (
    browserContentType &&
    browserContentType !==
      canonicalContentType &&
    !genericBrowserContentTypes.has(
      browserContentType,
    )
  ) {
    throw new Error(
      `The selected ${extension.toUpperCase()} file has an unexpected browser content type.`,
    )
  }

  if (
    browserContentType ===
      canonicalContentType
  ) {
    return file
  }

  return new File(
    [
      file,
    ],
    file.name,
    {
      type:
        canonicalContentType,
      lastModified:
        file.lastModified,
    },
  )
}

function processingLabel(
  stage:
    OrganizationArtifactRichTextAttachmentUploadProgress[
      'stage'
    ],
) {
  switch (stage) {
    case 'hashing':
      return 'Verifying attachment integrity'

    case 'starting':
      return 'Starting governed attachment upload'

    case 'uploading':
      return 'Uploading governed attachment'

    case 'completing':
      return 'Completing governed attachment upload'

    case 'quarantined':
      return 'Attachment quarantined for security validation'

    case 'scanning':
      return 'Malware scan in progress'

    case 'released':
      return 'Attachment released and inserted'

    case 'rejected':
      return 'Attachment rejected by security validation'

    default:
      return 'Governed attachment processing failed'
  }
}

export default function useGovernedRichTextAttachmentAuthoring({
  editor,
  disabled,
  attachmentAssets,
}: Options) {
  const [
    uploadState,
    setUploadState,
  ] =
    useState<
      (
        OrganizationArtifactRichTextAttachmentUploadProgress & {
          fileName: string
          error?: string
        }
      ) |
      null
    >(
      null,
    )

  const [
    pickerOpen,
    setPickerOpen,
  ] =
    useState(
      false,
    )

  const [
    selectedAttachmentId,
    setSelectedAttachmentId,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    actionError,
    setActionError,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    downloadBusy,
    setDownloadBusy,
  ] =
    useState(
      false,
    )

  const inputRef =
    useRef<
      HTMLInputElement |
      null
    >(
      null,
    )

  const abortRef =
    useRef<
      AbortController |
      null
    >(
      null,
    )

  useEffect(
    () => {
      return () => {
        abortRef
          .current
          ?.abort()
      }
    },
    [],
  )

  function countAttachments() {
    if (!editor) {
      return 0
    }

    let count =
      0

    editor.state.doc.descendants(
      node => {
        if (
          node.type.name ===
            'governedAttachment'
        ) {
          count +=
            1
        }
      },
    )

    return count
  }

  useEffect(
    () => {
      if (
        !editor ||
        !attachmentAssets
      ) {
        return
      }

      const syncSelection =
        () => {
          if (
            !editor.isActive(
              'governedAttachment',
            )
          ) {
            setSelectedAttachmentId(
              null,
            )

            return
          }

          const attrs =
            editor.getAttributes(
              'governedAttachment',
            )

          const attachmentId =
            typeof attrs
                .attachmentId ===
              'string'
              ? attrs
                  .attachmentId
              : ''

          setSelectedAttachmentId(
            attachmentId ||
            null,
          )
        }

      editor.on(
        'selectionUpdate',
        syncSelection,
      )

      editor.on(
        'transaction',
        syncSelection,
      )

      return () => {
        editor.off(
          'selectionUpdate',
          syncSelection,
        )

        editor.off(
          'transaction',
          syncSelection,
        )
      }
    },
    [
      attachmentAssets,
      editor,
    ],
  )

  async function uploadAttachments(
    source:
      FileList |
      readonly File[] |
      null,
  ) {
    if (
      !editor ||
      disabled ||
      !attachmentAssets ||
      !source ||
      source.length ===
        0
    ) {
      return
    }

    const selected =
      Array.from(
        source,
      )

    let normalized:
      File[]

    try {
      /*
       * Entire batch is validated before the first upload begins.
       * Unsupported selections therefore cannot cause a partially
       * authored document.
       */
      normalized =
        selected.map(
          normalizeAttachmentFile,
        )
    } catch (
      caught
    ) {
      setUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          selected.reduce(
            (
              total,
              file,
            ) =>
              total +
              file.size,
            0,
          ),
        fileName:
          'Attachment selection',
        error:
          caught instanceof
            Error
            ? caught.message
            : 'Unable to validate selected attachments.',
      })

      return
    }

    if (
      countAttachments() +
        normalized.length >
      25
    ) {
      setUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          normalized.reduce(
            (
              total,
              file,
            ) =>
              total +
              file.size,
            0,
          ),
        fileName:
          'Attachment selection',
        error:
          'A governed rich-text field can contain no more than 25 attachments.',
      })

      return
    }

    abortRef
      .current
      ?.abort()

    const controller =
      new AbortController()

    abortRef.current =
      controller

    const releasedAttachments:
      Array<{
        attachmentId: string
        fileName: string
        fileSizeBytes: number
      }> =
        []

    let activeFileName =
      normalized[0]
        ?.name ??
      'Attachment'

    let completedBytes =
      0

    let totalBytes =
      normalized[0]
        ?.size ??
      0

    try {
      for (
        const file
        of normalized
      ) {
        activeFileName =
          file.name

        completedBytes =
          0

        totalBytes =
          file.size

        const uploaded =
          await uploadOrganizationArtifactRichTextAttachment({
            organizationId:
              attachmentAssets.organizationId,
            artifactId:
              attachmentAssets.artifactId,
            file,
            signal:
              controller.signal,
            onProgress:
              progress => {
                completedBytes =
                  progress.completedBytes

                totalBytes =
                  progress.totalBytes

                setUploadState({
                  ...progress,
                  fileName:
                    file.name,
                })
              },
          })

        let released =
          uploaded

        if (
          released.status !==
            'Released' &&
          released.status !==
            'Rejected'
        ) {
          released =
            await waitForOrganizationArtifactRichTextAttachmentSecurityRelease({
              organizationId:
                attachmentAssets.organizationId,
              artifactId:
                attachmentAssets.artifactId,
              asset:
                released,
              signal:
                controller.signal,
              onProgress:
                progress => {
                  completedBytes =
                    progress.completedBytes

                  totalBytes =
                    progress.totalBytes

                  setUploadState({
                    ...progress,
                    fileName:
                      file.name,
                  })
                },
            })
        }

        if (
          released.status !==
            'Released' ||
          released.securityState !==
            'Released' ||
          released.scanStatus !==
            'Clean' ||
          !released.signatureVerified ||
          !released.releasedAtUtc
        ) {
          throw new Error(
            released.errorMessage ??
            (
              released.status ===
                'Rejected'
                ? 'The attachment was rejected by governed security validation.'
                : 'The attachment has not completed governed security release.'
            ),
          )
        }

        releasedAttachments.push({
          attachmentId:
            released.attachmentId,
          fileName:
            released.fileName,
          fileSizeBytes:
            released.fileSizeBytes,
        })
      }

      /*
       * Insert only after every selected file has completed release.
       * This prevents a multi-file operation from leaving half of
       * the selected nodes in document JSON.
       */
      const inserted =
        editor
          .chain()
          .focus()
          .insertContent(
            releasedAttachments.map(
              item => ({
                type:
                  'governedAttachment',
                attrs: {
                  attachmentId:
                    item.attachmentId,
                },
              }),
            ),
          )
          .run()

      if (!inserted) {
        throw new Error(
          'Released attachments could not be inserted into the rich-text document.',
        )
      }

      const last =
        releasedAttachments[
          releasedAttachments.length -
            1
        ]

      setUploadState({
        stage:
          'released',
        completedBytes:
          last?.fileSizeBytes ??
          0,
        totalBytes:
          last?.fileSizeBytes ??
          0,
        fileName:
          last?.fileName ??
          'Attachment',
      })

      setPickerOpen(
        false,
      )
    } catch (
      caught
    ) {
      if (
        !controller
          .signal
          .aborted
      ) {
        setUploadState({
          stage:
            'failed',
          completedBytes,
          totalBytes,
          fileName:
            activeFileName,
          error:
            caught instanceof
              Error
              ? caught.message
              : 'Unable to insert governed attachment.',
        })
      }
    } finally {
      if (
        abortRef.current ===
          controller
      ) {
        abortRef.current =
          null
      }
    }
  }

  function insertExisting(
    item:
      OrganizationArtifactRichTextAttachmentCatalogItem,
  ) {
    if (
      !editor ||
      disabled ||
      !attachmentAssets
    ) {
      return
    }

    if (
      countAttachments() >=
      25
    ) {
      setUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          item.fileSizeBytes,
        fileName:
          item.fileName,
        error:
          'A governed rich-text field can contain no more than 25 attachments.',
      })

      return
    }

    const inserted =
      editor
        .chain()
        .focus()
        .insertContent({
          type:
            'governedAttachment',
          attrs: {
            attachmentId:
              item.attachmentId,
          },
        })
        .run()

    if (!inserted) {
      setUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          item.fileSizeBytes,
        fileName:
          item.fileName,
        error:
          'The selected released attachment could not be inserted.',
      })

      return
    }

    setUploadState(
      null,
    )

    setPickerOpen(
      false,
    )
  }

  function removeSelected() {
    if (
      !editor ||
      disabled ||
      !selectedAttachmentId ||
      !editor.isActive(
        'governedAttachment',
      )
    ) {
      return
    }

    editor
      .chain()
      .focus()
      .deleteSelection()
      .run()

    setSelectedAttachmentId(
      null,
    )

    setActionError(
      null,
    )
  }

  async function downloadSelected() {
    if (
      !attachmentAssets ||
      !selectedAttachmentId ||
      downloadBusy
    ) {
      return
    }

    setDownloadBusy(
      true,
    )

    setActionError(
      null,
    )

    try {
      await downloadOrganizationArtifactRichTextAttachment(
        attachmentAssets.organizationId,
        attachmentAssets.artifactId,
        selectedAttachmentId,
      )
    } catch (
      caught
    ) {
      setActionError(
        caught instanceof
          Error
          ? caught.message
          : 'Unable to download governed attachment.',
      )
    } finally {
      setDownloadBusy(
        false,
      )
    }
  }

  const busy =
    Boolean(
      uploadState &&
      uploadState.stage !==
        'released' &&
      uploadState.stage !==
        'rejected' &&
      uploadState.stage !==
        'failed',
    )

  const surface =
    attachmentAssets
      ? (
          <>
            <input
              ref={
                inputRef
              }
              type="file"
              accept=".pdf,.docx,.xlsx,.pptx,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet,application/vnd.openxmlformats-officedocument.presentationml.presentation"
              multiple
              style={{
                display:
                  'none',
              }}
              onChange={
                event => {
                  const files =
                    event.target.files

                  event.target.value =
                    ''

                  void uploadAttachments(
                    files,
                  )
                }
              }
            />

            {uploadState && (
              <Box
                role={
                  uploadState.error
                    ? 'alert'
                    : 'status'
                }
                aria-live="polite"
                sx={{
                  px:
                    1.5,
                  py:
                    1.25,
                  borderTop:
                    1,
                  borderColor:
                    'divider',
                  bgcolor:
                    'background.paper',
                }}
              >
                <Stack
                  spacing={0.75}
                >
                  <Stack
                    direction={{
                      xs:
                        'column',
                      sm:
                        'row',
                    }}
                    spacing={1}
                    sx={{
                      justifyContent:
                        'space-between',
                    }}
                  >
                    <Typography
                      variant="caption"
                      sx={{
                        fontWeight:
                          750,
                      }}
                    >
                      {
                        uploadState.fileName
                      }
                    </Typography>

                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      Governed attachment security processing
                    </Typography>
                  </Stack>

                  <LinearProgress
                    variant="determinate"
                    value={
                      uploadState.totalBytes >
                        0
                        ? Math.max(
                            0,
                            Math.min(
                              100,
                              Math.round(
                                (
                                  uploadState.completedBytes /
                                  uploadState.totalBytes
                                ) *
                                100,
                              ),
                            ),
                          )
                        : 0
                    }
                  />

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    {
                      uploadState.stage ===
                        'uploading' &&
                      uploadState.partNumber &&
                      uploadState.partCount
                        ? `Uploading attachment part ${uploadState.partNumber} of ${uploadState.partCount}`
                        : processingLabel(
                            uploadState.stage,
                          )
                    }
                  </Typography>

                  {uploadState.error && (
                    <Alert
                      severity="error"
                      variant="outlined"
                    >
                      {
                        uploadState.error
                      }
                    </Alert>
                  )}
                </Stack>
              </Box>
            )}

            {selectedAttachmentId && (
              <Box
                role="region"
                aria-label="Selected governed attachment controls"
                sx={{
                  px:
                    1.5,
                  py:
                    1.25,
                  borderTop:
                    1,
                  borderColor:
                    'divider',
                  bgcolor:
                    'background.default',
                }}
              >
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
                      sm:
                        'center',
                    },
                    justifyContent:
                      'space-between',
                  }}
                >
                  <Box>
                    <Typography
                      variant="subtitle2"
                      sx={{
                        fontWeight:
                          800,
                      }}
                    >
                      Selected governed attachment
                    </Typography>

                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      Download authorization is refreshed and revalidated for every open.
                    </Typography>
                  </Box>

                  <Stack
                    direction="row"
                    spacing={1}
                  >
                    <Button
                      size="small"
                      variant="outlined"
                      disabled={
                        downloadBusy
                      }
                      onClick={() =>
                        void downloadSelected()
                      }
                    >
                      {
                        downloadBusy
                          ? 'Authorizing...'
                          : 'Download'
                      }
                    </Button>

                    <Button
                      size="small"
                      variant="outlined"
                      color="error"
                      disabled={
                        disabled
                      }
                      onClick={
                        removeSelected
                      }
                    >
                      Remove
                    </Button>
                  </Stack>
                </Stack>

                {actionError && (
                  <Alert
                    severity="error"
                    variant="outlined"
                    sx={{
                      mt:
                        1,
                    }}
                  >
                    {actionError}
                  </Alert>
                )}
              </Box>
            )}

            {pickerOpen && (
              <GovernedRichTextAttachmentPicker
                attachmentAssets={
                  attachmentAssets
                }
                onUploadNew={() => {
                  setPickerOpen(
                    false,
                  )

                  inputRef
                    .current
                    ?.click()
                }}
                onSelect={
                  insertExisting
                }
                onClose={() =>
                  setPickerOpen(
                    false,
                  )
                }
              />
            )}
          </>
        )
      : null

  return {
    enabled:
      Boolean(
        attachmentAssets,
      ),

    busy,

    onRequestAttachment:
      () =>
        setPickerOpen(
          true,
        ),

    surface,
  }
}
