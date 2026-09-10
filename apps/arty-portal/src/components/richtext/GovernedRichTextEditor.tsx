import {
  Alert,
  Box,
  Button,
  Tooltip,
  IconButton,
  LinearProgress,
  Slider,
  DialogTitle,
  DialogActions,
  Checkbox,
  FormControlLabel,
  DialogContent,
  Dialog,
  Divider,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'
import CloseFullscreenRoundedIcon
  from '@mui/icons-material/CloseFullscreenRounded'

import {
  EditorContent,
  useEditor,
} from '@tiptap/react'

import {
  TableKit,
} from '@tiptap/extension-table'

import StarterKit
  from '@tiptap/starter-kit'

import {
  useEffect,
  useRef,
  useState,
  type KeyboardEvent as ReactKeyboardEvent,
} from 'react'

import {
  createGovernedRichTextImageExtension,
} from './GovernedRichTextImageExtension'

import GovernedRichTextImageLightbox
  from './GovernedRichTextImageLightbox'

import GovernedRichTextImageAssetPicker
  from './GovernedRichTextImageAssetPicker'

import {
  createGovernedRichTextAttachmentExtension,
} from './GovernedRichTextAttachmentExtension'

import type {
  GovernedRichTextAttachmentAssetContext,
} from './GovernedRichTextAttachmentExtension'

import useGovernedRichTextAttachmentAuthoring
  from './useGovernedRichTextAttachmentAuthoring'

import {
  GovernedRichTextCommentExtension,
} from './GovernedRichTextCommentExtension'

import useGovernedRichTextCommentAuthoring
  from './useGovernedRichTextCommentAuthoring'

import {
  createGovernedRichTextFindReplaceExtension,
} from './GovernedRichTextFindReplaceExtension'

import useGovernedRichTextFindReplace
  from './useGovernedRichTextFindReplace'

import type {
  GovernedRichTextCommentContext,
} from '../../services/api/governedRichTextComments'

import GovernedRichTextToolbar
  from './GovernedRichTextToolbar'

import {
  createGovernedRichTextPresentationExtensions,
} from './GovernedRichTextPresentationExtension'

import {
  createGovernedRichTextPasteNormalizationExtension,
} from './GovernedRichTextPasteNormalization'

import {
  createGovernedRichTextReferenceExtensions,
  governedReferenceAttrs,
} from './GovernedRichTextReferenceExtension'

import type {
  GovernedRichTextReferenceContext,
  GovernedRichTextReferenceTarget,
} from './GovernedRichTextReferenceExtension'

import GovernedRichTextReferencePicker
  from './GovernedRichTextReferencePicker'

import type {
  GovernedRichTextReferencePickerMode,
} from './GovernedRichTextReferencePicker'

import {
  resolveGovernedRichTextToolbarProfile,
} from './GovernedRichTextToolbarProfiles'

import type {
  GovernedRichTextToolbarProfileId,
} from './GovernedRichTextToolbarProfiles'

import type {
  GovernedRichTextImageAssetContext,
  GovernedRichTextImageOpenRequest,
} from './GovernedRichTextImageExtension'

import type {
  OrganizationArtifactRichTextAssetCatalogItem,
} from '../../services/api/organizationArtifacts'
import {
  uploadOrganizationArtifactRichTextImage,
  waitForOrganizationArtifactRichTextImageSecurityRelease,
} from '../../features/artifacts/services/organizationArtifactRichTextImageUpload'

import type {
  OrganizationArtifactRichTextImageUploadProgress,
} from '../../features/artifacts/services/organizationArtifactRichTextImageUpload'

const governedImageContentTypes =
  new Set([
    'image/png',
    'image/jpeg',
    'image/webp',
  ])

const governedImageExtensions:
  Record<
    string,
    string
  > = {
    'image/png':
      'png',
    'image/jpeg':
      'jpg',
    'image/webp':
      'webp',
  }

function normalizeGovernedImageContentType(
  value: string,
) {
  return value
    .trim()
    .toLowerCase()
}

function ensurePastedImageFileName(
  file: File,
  index: number,
) {
  if (
    file.name
      .trim()
  ) {
    return file
  }

  const contentType =
    normalizeGovernedImageContentType(
      file.type,
    )

  const extension =
    governedImageExtensions[
      contentType
    ] ??
    'bin'

  return new File(
    [
      file,
    ],
    `pasted-image-${index + 1}.${extension}`,
    {
      type:
        file.type,
      lastModified:
        file.lastModified ||
        Date.now(),
    },
  )
}

function extractGovernedImagePasteFiles(
  event: ClipboardEvent,
) {
  const clipboard =
    event.clipboardData

  if (!clipboard) {
    return []
  }

  const imageItems =
    Array.from(
      clipboard.items,
    )
      .filter(
        item =>
          item.kind ===
            'file' &&
          normalizeGovernedImageContentType(
            item.type,
          ).startsWith(
            'image/',
          ),
      )
      .map(
        item =>
          item.getAsFile(),
      )
      .filter(
        (
          file,
        ): file is File =>
          Boolean(
            file,
          ),
      )

  /*
   * Prefer DataTransferItemList when available so the same image
   * is not processed twice through both items and files.
   */
  const source =
    imageItems.length >
    0
      ? imageItems
      : Array.from(
          clipboard.files,
        ).filter(
          file =>
            normalizeGovernedImageContentType(
              file.type,
            ).startsWith(
              'image/',
            ),
        )

  return source.map(
    (
      file,
      index,
    ) =>
      ensurePastedImageFileName(
        file,
        index,
      ),
  )
}
export type GovernedRichTextDocument = {
  schemaVersion: number
  contentJson: string
}


export type GovernedRichTextEditorProps = {
  label: string
  value:
    GovernedRichTextDocument | null
  disabled?: boolean
  minHeight?: number
  expandable?: boolean
  profile?:
    GovernedRichTextToolbarProfileId
  imageAssets?:
    GovernedRichTextImageAssetContext

  attachmentAssets?:
    GovernedRichTextAttachmentAssetContext
  referenceContext?:
    GovernedRichTextReferenceContext
  commentContext?:
    GovernedRichTextCommentContext
  onChange: (
    value:
      GovernedRichTextDocument | null,
  ) => void
  onRequestFlush?: () =>
    void |
    Promise<void>
}

function emptyDocument() {
  return {
    type: 'doc',
    content: [
      {
        type: 'paragraph',
      },
    ],
  }
}

function parseDocument(
  value:
    GovernedRichTextDocument | null,
) {
  if (
    !value?.contentJson
  ) {
    return emptyDocument()
  }

  try {
    const parsed =
      JSON.parse(
        value.contentJson,
      )

    if (
      !parsed ||
      typeof parsed !==
        'object' ||
      Array.isArray(
        parsed,
      ) ||
      parsed.type !==
        'doc'
    ) {
      return emptyDocument()
    }

    return parsed
  } catch {
    return emptyDocument()
  }
}


type GovernedRichTextEditorCoreProps =
  GovernedRichTextEditorProps & {
    expanded: boolean
    onToggleExpanded?: () => void
  }
function GovernedRichTextEditorCore({
  label,
  value,
  disabled = false,
  minHeight = 260,
  profile =
    'enterpriseNarrative',
  imageAssets,
  attachmentAssets,
  referenceContext,
  commentContext,
  onChange,
  onRequestFlush,
  expanded,
  onToggleExpanded,
}: GovernedRichTextEditorCoreProps) {
  const findReplaceEnabled =
    resolveGovernedRichTextToolbarProfile(
      profile,
    ).commands.includes(
      'findReplace',
    )

  const editorSurfaceFocusedRef =
    useRef(
      false,
    )

  const editorSurfaceBlurTimerRef =
    useRef<
      number |
      null
    >(
      null,
    )

  useEffect(
    () =>
      () => {
        if (
          editorSurfaceBlurTimerRef.current !==
          null
        ) {
          window.clearTimeout(
            editorSurfaceBlurTimerRef.current,
          )

          editorSurfaceBlurTimerRef.current =
            null
        }
      },
    [],
  )
  const [
    findReplaceOpen,
    setFindReplaceOpen,
  ] =
    useState(
      false,
    )

  const [
    linkHref,
    setLinkHref,
  ] =
    useState('')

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
    referencePickerMode,
    setReferencePickerMode,
  ] =
    useState<
      GovernedRichTextReferencePickerMode |
      null
    >(
      null,
    )

  const [
    referenceSelectedText,
    setReferenceSelectedText,
  ] =
    useState(
      '',
    )
  const [
    linkDialogOpen,
    setLinkDialogOpen,
  ] =
    useState(
      false,
    )

  const [
    linkOpenNewTab,
    setLinkOpenNewTab,
  ] =
    useState(
      false,
    )

  const [
    linkDisplayText,
    setLinkDisplayText,
  ] =
    useState(
      '',
    )
  const [
    imageUploadState,
    setImageUploadState,
  ] =
    useState<
      (
        OrganizationArtifactRichTextImageUploadProgress & {
          fileName: string
          error?: string
        }
      ) |
      null
    >(
      null,
    )

  const imageInputRef =
    useRef<
      HTMLInputElement |
      null
    >(
      null,
    )

  const imageAbortRef =
    useRef<
      AbortController |
      null
    >(
      null,
    )
  type SelectedGovernedImage = {
    assetId: string
    alt: string
    caption: string
    widthPct: number
    alignment:
      | 'left'
      | 'center'
      | 'right'
  }

  const [
    imagePreview,
    setImagePreview,
  ] =
    useState<
      GovernedRichTextImageOpenRequest |
      null
    >(
      null,
    )
  const [
    selectedGovernedImage,
    setSelectedGovernedImage,
  ] =
    useState<
      SelectedGovernedImage |
      null
    >(
      null,
    )

  const [
    imageAltDraft,
    setImageAltDraft,
  ] =
    useState(
      '',
    )

  const [
    imageCaptionDraft,
    setImageCaptionDraft,
  ] =
    useState(
      '',
    )

  const [
    imageInsertDialogOpen,
    setImageInsertDialogOpen,
  ] =
    useState(
      false,
    )

  const [
    imageAssetPickerOpen,
    setImageAssetPickerOpen,
  ] =
    useState(
      false,
    )

  const replaceImageInputRef =
    useRef<
      HTMLInputElement |
      null
    >(
      null,
    )
  const [
    initialContent,
  ] =
    useState(
      () =>
        parseDocument(
          value,
        ),
    )

  const editor =
    useEditor({
      extensions: [
        StarterKit.configure({

          code:
            false,
          codeBlock:
            false,


          heading: {
            levels: [
              1,
              2,
              3,
            ],
          },
          link: {
            openOnClick:
              false,
            autolink:
              false,
          },
        }),
        createGovernedRichTextPasteNormalizationExtension(),

        ...createGovernedRichTextPresentationExtensions(),

        createGovernedRichTextFindReplaceExtension({
          enabled:
            findReplaceEnabled,
          onRequestOpen:
            () =>
              setFindReplaceOpen(
                true,
              ),
        }),

        ...(
          referenceContext
            ? createGovernedRichTextReferenceExtensions({
                ...referenceContext,
                interactionMode:
                  disabled
                    ? 'view'
                    : 'edit',
              })
            : []
        ),
        ...(
          attachmentAssets
            ? [
                createGovernedRichTextAttachmentExtension({
                  ...attachmentAssets,
                  interactionMode:
                    disabled
                      ? 'view'
                      : 'edit',
                }),
              ]
            : []
        ),
        GovernedRichTextCommentExtension,
        TableKit,
        ...(
          imageAssets
            ? [
                createGovernedRichTextImageExtension({
                  ...imageAssets,
                  interactionMode:
                    'edit',
                  onOpenImage:
                    request =>
                      setImagePreview(
                        request,
                      ),
                }),
              ]
            : []
        ),
      ],
      content:
        initialContent,
      editable:
        !disabled,

      editorProps: {
        handlePaste: (
          _view,
          event,
        ) => {
          if (
            disabled ||
            !imageAssets
          ) {
            return false
          }

          const pastedImages =
            extractGovernedImagePasteFiles(
              event,
            )

          if (
            pastedImages.length ===
            0
          ) {
            return false
          }

          /*
           * A clipboard image must never be inserted by the browser
           * as a data/blob/remote URL. Once image binary content is
           * detected, Arty exclusively owns the paste operation.
           */
          event.preventDefault()

          void uploadImages(
            pastedImages,
          )

          return true
        },
      },

      onUpdate: ({
        editor:
          currentEditor,
      }) => {
        if (
          currentEditor.isEmpty
        ) {
          onChange(
            null,
          )

          return
        }

        onChange({
          schemaVersion:
            1,
          contentJson:
            JSON.stringify(
              currentEditor.getJSON(),
            ),
        })
      },
    })

  const findReplaceAuthoring =
    useGovernedRichTextFindReplace({
      editor,
      disabled,
      open:
        findReplaceOpen,
      onOpenChange:
        setFindReplaceOpen,
    })

  const attachmentAuthoring =
    useGovernedRichTextAttachmentAuthoring({
      editor,
      disabled,
      attachmentAssets,
    })

  const commentAuthoring =
    useGovernedRichTextCommentAuthoring({
      editor,
      commentContext,
      onRequestFlush,
    })

  useEffect(
    () => {
      if (!editor) {
        return
      }

      editor.setEditable(
        !disabled,
      )
    },
    [
      disabled,
      editor,
    ],
  )

  useEffect(
    () => {
      if (!editor) {
        return
      }

      const next =
        parseDocument(
          value,
        )

      const current =
        editor.getJSON()

      if (
        JSON.stringify(
          current,
        ) ===
        JSON.stringify(
          next,
        )
      ) {
        return
      }

      editor.commands.setContent(
        next,
        {
          emitUpdate:
            false,
          errorOnInvalidContent:
            true,
        },
      )
    },
    [
      editor,
      value,
    ],
  )

  useEffect(
    () => {
      return () => {
        imageAbortRef
          .current
          ?.abort()
      }
    },
    [],
  )

  function countGovernedImages() {
    if (!editor) {
      return 0
    }

    let count =
      0

    editor.state.doc.descendants(
      node => {
        if (
          node.type.name ===
            'governedImage'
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
        !imageAssets
      ) {
        return
      }

      const syncGovernedImageSelection =
        () => {
          if (
            !editor.isActive(
              'governedImage',
            )
          ) {
            setSelectedGovernedImage(
              null,
            )

            return
          }

          const attributes =
            editor.getAttributes(
              'governedImage',
            )

          const assetId =
            typeof attributes
                .assetId ===
              'string'
              ? attributes
                  .assetId
              : ''

          if (!assetId) {
            setSelectedGovernedImage(
              null,
            )

            return
          }

          const numericWidth =
            Number(
              attributes
                .widthPct,
            )

          const widthPct =
            Number.isFinite(
              numericWidth,
            )
              ? Math.max(
                  20,
                  Math.min(
                    100,
                    Math.round(
                      numericWidth,
                    ),
                  ),
                )
              : 100

          const alignment =
            attributes
                .alignment ===
              'left' ||
            attributes
                .alignment ===
              'right'
              ? attributes
                  .alignment
              : 'center'

          const alt =
            typeof attributes
                .alt ===
              'string'
              ? attributes
                  .alt
                  .slice(
                    0,
                    500,
                  )
              : ''

          const caption =
            typeof attributes
                .caption ===
              'string'
              ? attributes
                  .caption
                  .slice(
                    0,
                    1000,
                  )
              : ''

          setSelectedGovernedImage({
            assetId,
            alt,
            caption,
            widthPct,
            alignment,
          })

          setImageAltDraft(
            alt,
          )

          setImageCaptionDraft(
            caption,
          )
        }

      editor.on(
        'selectionUpdate',
        syncGovernedImageSelection,
      )

      editor.on(
        'transaction',
        syncGovernedImageSelection,
      )

      return () => {
        editor.off(
          'selectionUpdate',
          syncGovernedImageSelection,
        )

        editor.off(
          'transaction',
          syncGovernedImageSelection,
        )
      }
    },
    [
      editor,
      imageAssets,
    ],
  )
  async function uploadImages(
    files:
      FileList |
      readonly File[] |
      null,
  ) {
    if (
      !editor ||
      disabled ||
      !imageAssets ||
      !files ||
      files.length ===
        0
    ) {
      return
    }

    const selected =
      Array.from(
        files,
      )

    const unsupportedImage =
      selected.find(
        file =>
          !governedImageContentTypes.has(
            normalizeGovernedImageContentType(
              file.type,
            ),
          ),
      )

    if (unsupportedImage) {
      setImageUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          unsupportedImage.size,
        fileName:
          unsupportedImage.name ||
          'Pasted image',
        error:
          'Only PNG, JPEG, and WebP images can be inserted.',
      })

      return
    }

    if (
      countGovernedImages() +
        selected.length >
      50
    ) {
      setImageUploadState({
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
          'Image selection',
        error:
          'A governed rich-text field can contain no more than 50 images.',
      })

      return
    }

    imageAbortRef
      .current
      ?.abort()

    const controller =
      new AbortController()

    imageAbortRef.current =
      controller

    let activeFileName =
      selected[0]
        ?.name ??
      'Image'

    let lastCompletedBytes =
      0

    let lastTotalBytes =
      selected[0]
        ?.size ??
      0

    try {
      for (
        const file
        of selected
      ) {
        activeFileName =
          file.name

        lastCompletedBytes =
          0

        lastTotalBytes =
          file.size

        if (
          !governedImageContentTypes.has(
            normalizeGovernedImageContentType(
              file.type,
            ),
          )
        ) {
          throw new Error(
            'Only PNG, JPEG, and WebP images can be inserted.',
          )
        }

        const uploaded =
          await uploadOrganizationArtifactRichTextImage({
            organizationId:
              imageAssets.organizationId,
            artifactId:
              imageAssets.artifactId,
            file,
            signal:
              controller.signal,
            onProgress:
              progress => {
                lastCompletedBytes =
                  progress.completedBytes

                lastTotalBytes =
                  progress.totalBytes

                setImageUploadState({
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
            await waitForOrganizationArtifactRichTextImageSecurityRelease({
              organizationId:
                imageAssets.organizationId,
              artifactId:
                imageAssets.artifactId,
              asset:
                released,
              signal:
                controller.signal,
              onProgress:
                progress => {
                  lastCompletedBytes =
                    progress.completedBytes

                  lastTotalBytes =
                    progress.totalBytes

                  setImageUploadState({
                    ...progress,
                    fileName:
                      file.name,
                  })
                },
            })
        }

        if (
          released.status !==
            'Released'
        ) {
          throw new Error(
            released.errorMessage ??
            (
              released.status ===
                'Rejected'
                ? 'The image was rejected by governed security validation.'
                : 'The image has not completed governed security release.'
            ),
          )
        }

        const inserted =
          editor
            .chain()
            .focus()
            .insertContent({
              type:
                'governedImage',
              attrs: {
                assetId:
                  released.assetId,
                alt:
                  file.name.slice(
                    0,
                    500,
                  ),
                caption:
                  '',
                widthPct:
                  100,
                alignment:
                  'center',
              },
            })
            .run()

        if (!inserted) {
          throw new Error(
            'The released image could not be inserted into the rich-text document.',
          )
        }

        setImageUploadState({
          stage:
            'released',
          completedBytes:
            file.size,
          totalBytes:
            file.size,
          fileName:
            file.name,
          asset:
            released,
        })
      }
    } catch (caught) {
      if (
        !controller
          .signal
          .aborted
      ) {
        setImageUploadState({
          stage:
            'failed',
          completedBytes:
            lastCompletedBytes,
          totalBytes:
            lastTotalBytes,
          fileName:
            activeFileName,
          error:
            caught instanceof
              Error
              ? caught.message
              : 'Unable to insert governed image.',
        })
      }
    } finally {
      if (
        imageAbortRef.current ===
          controller
      ) {
        imageAbortRef.current =
          null
      }
    }
  }
  function insertExistingGovernedImage(
    item:
      OrganizationArtifactRichTextAssetCatalogItem,
  ) {
    if (
      !editor ||
      disabled ||
      !imageAssets
    ) {
      return
    }

    if (
      countGovernedImages() >=
      50
    ) {
      setImageUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          item.fileSizeBytes,
        fileName:
          item.fileName,
        error:
          'A governed rich-text field can contain no more than 50 images.',
      })

      return
    }

    const inserted =
      editor
        .chain()
        .focus()
        .insertContent({
          type:
            'governedImage',
          attrs: {
            assetId:
              item.assetId,
            alt:
              item.fileName.slice(
                0,
                500,
              ),
            caption:
              '',
            widthPct:
              100,
            alignment:
              'center',
          },
        })
        .run()

    if (!inserted) {
      setImageUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          item.fileSizeBytes,
        fileName:
          item.fileName,
        error:
          'The selected released image could not be inserted into the rich-text document.',
      })

      return
    }

    setImageUploadState(
      null,
    )

    setImageAssetPickerOpen(
      false,
    )
  }
  function updateSelectedGovernedImage(
    attributes:
      Partial<{
        alt: string
        caption: string
        widthPct: number
        alignment:
          | 'left'
          | 'center'
          | 'right'
      }>,
  ) {
    if (
      !editor ||
      disabled ||
      !editor.isActive(
        'governedImage',
      )
    ) {
      return
    }

    editor
      .chain()
      .focus()
      .updateAttributes(
        'governedImage',
        attributes,
      )
      .run()
  }

  function commitSelectedImageAlt() {
    if (
      !selectedGovernedImage
    ) {
      return
    }

    const normalized =
      Array.from(
        imageAltDraft,
      )
        .map(
          character => {
            const codePoint =
              character.codePointAt(
                0,
              ) ??
              0

            return (
              codePoint < 32 ||
              codePoint === 127
                ? ' '
                : character
            )
          },
        )
        .join('')
        .slice(
          0,
          500,
        )

    setImageAltDraft(
      normalized,
    )

    updateSelectedGovernedImage({
      alt:
        normalized,
    })
  }

  function commitSelectedImageCaption() {
    if (
      !selectedGovernedImage
    ) {
      return
    }

    const normalized =
      Array.from(
        imageCaptionDraft,
      )
        .map(
          character => {
            const codePoint =
              character.codePointAt(
                0,
              ) ??
              0

            return (
              codePoint < 32 ||
              codePoint ===
                127
                ? ' '
                : character
            )
          },
        )
        .join('')
        .slice(
          0,
          1000,
        )

    setImageCaptionDraft(
      normalized,
    )

    updateSelectedGovernedImage({
      caption:
        normalized,
    })
  }
  function removeSelectedGovernedImage() {
    if (
      !editor ||
      disabled ||
      !selectedGovernedImage ||
      !editor.isActive(
        'governedImage',
      )
    ) {
      return
    }

    editor
      .chain()
      .focus()
      .deleteSelection()
      .run()

    setSelectedGovernedImage(
      null,
    )
  }

  async function replaceSelectedGovernedImage(
    file:
      File |
      null,
  ) {
    if (
      !file ||
      !editor ||
      disabled ||
      !imageAssets ||
      !selectedGovernedImage ||
      !editor.isActive(
        'governedImage',
      )
    ) {
      return
    }

    if (
      !governedImageContentTypes.has(
        normalizeGovernedImageContentType(
          file.type,
        ),
      )
    ) {
      setImageUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          file.size,
        fileName:
          file.name,
        error:
          'Only PNG, JPEG, and WebP images can be inserted.',
      })

      return
    }

    const targetPosition =
      editor.state
        .selection
        .from

    const targetNode =
      editor.state.doc.nodeAt(
        targetPosition,
      )

    if (
      !targetNode ||
      targetNode.type.name !==
        'governedImage' ||
      targetNode.attrs
        .assetId !==
        selectedGovernedImage
          .assetId
    ) {
      setImageUploadState({
        stage:
          'failed',
        completedBytes:
          0,
        totalBytes:
          file.size,
        fileName:
          file.name,
        error:
          'The selected governed image changed before replacement could begin.',
      })

      return
    }

    imageAbortRef
      .current
      ?.abort()

    const controller =
      new AbortController()

    imageAbortRef.current =
      controller

    let completedBytes =
      0

    try {
      const uploaded =
        await uploadOrganizationArtifactRichTextImage({
          organizationId:
            imageAssets.organizationId,
          artifactId:
            imageAssets.artifactId,
          file,
          signal:
            controller.signal,
          onProgress:
            progress => {
              completedBytes =
                progress.completedBytes

              setImageUploadState({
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
          await waitForOrganizationArtifactRichTextImageSecurityRelease({
            organizationId:
              imageAssets.organizationId,
            artifactId:
              imageAssets.artifactId,
            asset:
              released,
            signal:
              controller.signal,
            onProgress:
              progress => {
                completedBytes =
                  progress.completedBytes

                setImageUploadState({
                  ...progress,
                  fileName:
                    file.name,
                })
              },
          })
      }

      if (
        released.status !==
          'Released'
      ) {
        throw new Error(
          released.errorMessage ??
          (
            released.status ===
              'Rejected'
              ? 'The replacement image was rejected by governed security validation.'
              : 'The replacement image has not completed governed security release.'
          ),
        )
      }

      const currentNode =
        editor.state.doc.nodeAt(
          targetPosition,
        )

      if (
        !currentNode ||
        currentNode.type.name !==
          'governedImage' ||
        currentNode.attrs
          .assetId !==
          selectedGovernedImage
            .assetId
      ) {
        throw new Error(
          'The selected governed image changed while the replacement was being processed.',
        )
      }

      const transaction =
        editor.state.tr
          .setNodeMarkup(
            targetPosition,
            undefined,
            {
              ...currentNode.attrs,
              assetId:
                released.assetId,
              alt:
                file.name.slice(
                  0,
                  500,
                ),
            },
          )

      editor.view.dispatch(
        transaction,
      )

      editor
        .chain()
        .focus()
        .setNodeSelection(
          targetPosition,
        )
        .run()

      setImageUploadState({
        stage:
          'released',
        completedBytes:
          file.size,
        totalBytes:
          file.size,
        fileName:
          file.name,
        asset:
          released,
      })
    } catch (caught) {
      if (
        !controller
          .signal
          .aborted
      ) {
        setImageUploadState({
          stage:
            'failed',
          completedBytes,
          totalBytes:
            file.size,
          fileName:
            file.name,
          error:
            caught instanceof
              Error
              ? caught.message
              : 'Unable to replace governed image.',
        })
      }
    } finally {
      if (
        imageAbortRef.current ===
          controller
      ) {
        imageAbortRef.current =
          null
      }
    }
  }
  function openReferencePicker(
    mode:
      GovernedRichTextReferencePickerMode,
  ) {
    if (
      !editor ||
      disabled ||
      !referenceContext
    ) {
      return
    }

    const {
      from,
      to,
    } =
      editor.state.selection

    setReferenceSelectedText(
      editor.state.doc.textBetween(
        from,
        to,
        ' ',
      ),
    )

    setReferencePickerMode(
      mode,
    )
  }

  function insertReferenceTarget(
    target:
      GovernedRichTextReferenceTarget,
  ) {
    if (
      !editor ||
      disabled ||
      !referencePickerMode
    ) {
      return
    }

    const attrs =
      governedReferenceAttrs(
        target,
      )

    if (
      referencePickerMode ===
        'mention'
    ) {
      editor
        .chain()
        .focus()
        .insertContent({
          type:
            'artyReference',
          attrs,
        })
        .run()
    } else {
      const selection =
        editor.state.selection

      if (selection.empty) {
        editor
          .chain()
          .focus()
          .insertContent({
            type:
              'text',
            text:
              target.displayLabel,
            marks: [
              {
                type:
                  'artyInternalLink',
                attrs,
              },
            ],
          })
          .run()
      } else {
        editor
          .chain()
          .focus()
          .setMark(
            'artyInternalLink',
            attrs,
          )
          .run()
      }
    }

    setReferencePickerMode(
      null,
    )
  }
  function openLinkDialog() {
    if (
      !editor ||
      disabled
    ) {
      return
    }

    const attributes =
      editor.getAttributes(
        'link',
      )

    const {
      from,
      to,
    } =
      editor.state.selection

    setLinkDisplayText(
      editor.state.doc.textBetween(
        from,
        to,
        ' ',
      ),
    )

    setLinkHref(
      typeof attributes.href ===
        'string'
        ? attributes.href
        : '',
    )

    setLinkOpenNewTab(
      attributes.target ===
        '_blank',
    )

    setLinkError(
      null,
    )

    setLinkDialogOpen(
      true,
    )
  }
  function applyLink() {
    if (
      !editor ||
      disabled
    ) {
      return
    }

    const normalizedHref =
      linkHref.trim()

    if (!normalizedHref) {
      if (
        editor.isActive(
          'link',
        )
      ) {
        editor
          .chain()
          .focus()
          .unsetLink()
          .run()
      }

      setLinkError(
        null,
      )

      setLinkDialogOpen(
        false,
      )

      return
    }

    if (
      !/^(https?:\/\/|mailto:)/i.test(
        normalizedHref,
      )
    ) {
      setLinkError(
        'Use an HTTP, HTTPS, or mailto link.',
      )

      return
    }

    const target =
      linkOpenNewTab
        ? '_blank'
        : null

    const rel =
      linkOpenNewTab
        ? 'noopener noreferrer'
        : null

    const {
      from,
      to,
    } =
      editor.state.selection

    const selectedText =
      editor.state.doc.textBetween(
        from,
        to,
        ' ',
      )

    const displayText =
      linkDisplayText.trim()

    if (
      displayText &&
      displayText !==
        selectedText
    ) {
      editor
        .chain()
        .focus()
        .insertContent({
          type:
            'text',
          text:
            displayText,
          marks: [
            {
              type:
                'link',
              attrs: {
                href:
                  normalizedHref,
                target,
                rel,
              },
            },
          ],
        })
        .run()
    } else {
      editor
        .chain()
        .focus()
        .extendMarkRange(
          'link',
        )
        .setLink({
          href:
            normalizedHref,
          target,
          rel,
        })
        .run()
    }

    setLinkError(
      null,
    )

    setLinkDialogOpen(
      false,
    )
  }
  return (
    <Paper
      variant="outlined"
      onFocusCapture={() => {
        editorSurfaceFocusedRef.current =
          true

        if (
          editorSurfaceBlurTimerRef.current !==
          null
        ) {
          window.clearTimeout(
            editorSurfaceBlurTimerRef.current,
          )

          editorSurfaceBlurTimerRef.current =
            null
        }
      }}
      onBlurCapture={event => {
        const nextTarget =
          event.relatedTarget

        if (
          nextTarget instanceof
            Node &&
          event.currentTarget.contains(
            nextTarget,
          )
        ) {
          return
        }

        editorSurfaceFocusedRef.current =
          false

        if (
          editorSurfaceBlurTimerRef.current !==
          null
        ) {
          window.clearTimeout(
            editorSurfaceBlurTimerRef.current,
          )
        }

        editorSurfaceBlurTimerRef.current =
          window.setTimeout(
            () => {
              editorSurfaceBlurTimerRef.current =
                null

              if (
                editorSurfaceFocusedRef.current
              ) {
                return
              }

              void onRequestFlush?.()
            },
            0,
          )
      }}
      sx={{
        overflow:
          'hidden',
      }}
    >
      <Box
        sx={{
          px:
            2,
          pt:
            1.5,
          pb:
            1,
        }}
      >
        <Typography
          variant="subtitle2"
          sx={{
            fontWeight:
              750,
          }}
        >
          {label}
        </Typography>
      </Box>

      <Divider />

      {imageAssets && (
        <input
          ref={
            imageInputRef
          }
          type="file"
          accept="image/png,image/jpeg,image/webp"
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

              void uploadImages(
                files,
              )
            }
          }
        />
      )}

      <GovernedRichTextToolbar
        editor={
          editor
        }
        profile={
          profile
        }
        disabled={
          disabled
        }
        imageEnabled={
          Boolean(
            imageAssets,
          )
        }
        attachmentEnabled={
          attachmentAuthoring.enabled
        }
        commentEnabled={
          commentAuthoring.canCreate
        }
        referenceEnabled={
          Boolean(
            referenceContext,
          )
        }
        imageBusy={
          Boolean(
            imageUploadState &&
            imageUploadState.stage !==
              'released' &&
            imageUploadState.stage !==
              'rejected' &&
            imageUploadState.stage !==
              'failed',
          )
        }
        attachmentBusy={
          attachmentAuthoring.busy
        }
        commentBusy={
          commentAuthoring.busy
        }
        findReplaceEnabled={
          findReplaceEnabled &&
          findReplaceAuthoring.enabled
        }
        findReplaceOpen={
          findReplaceAuthoring.open
        }
        expanded={
          expanded
        }
        onRequestExternalLink={
          openLinkDialog
        }
        onRequestInternalLink={() =>
          openReferencePicker(
            'internalLink',
          )
        }
        onRequestReference={() =>
          openReferencePicker(
            'mention',
          )
        }
        onRequestImage={() =>
          setImageInsertDialogOpen(
            true,
          )
        }
        onRequestAttachment={
          attachmentAuthoring.onRequestAttachment
        }
        onRequestComment={
          commentAuthoring.onRequestComment
        }
        onRequestFindReplace={
          findReplaceAuthoring.onRequestOpen
        }
        onToggleExpanded={
          onToggleExpanded
        }
      />

      {findReplaceAuthoring.surface}

      {commentAuthoring.surface}

      {attachmentAuthoring.surface}

      {imageAssets &&
        imageUploadState && (
          <Box
            sx={{
              px:
                1.5,
              py:
                1.25,
              bgcolor:
                'background.paper',
            }}
          >
            <Stack spacing={0.75}>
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
                    imageUploadState
                      .fileName
                  }
                </Typography>

                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  Governed image security processing
                </Typography>
              </Stack>

              <LinearProgress
                variant="determinate"
                value={
                  imageUploadState
                    .totalBytes >
                  0
                    ? Math.max(
                        0,
                        Math.min(
                          100,
                          Math.round(
                            (
                              imageUploadState
                                .completedBytes /
                              imageUploadState
                                .totalBytes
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
                  imageUploadState.stage ===
                    'hashing'
                    ? 'Verifying image integrity'
                    : imageUploadState.stage ===
                        'starting'
                      ? 'Starting governed upload'
                      : imageUploadState.stage ===
                          'uploading'
                        ? (
                            imageUploadState
                              .partNumber &&
                            imageUploadState
                              .partCount
                              ? `Uploading part ${imageUploadState.partNumber} of ${imageUploadState.partCount}`
                              : 'Uploading governed image'
                          )
                        : imageUploadState.stage ===
                            'completing'
                          ? 'Completing governed upload'
                          : imageUploadState.stage ===
                              'quarantined'
                            ? 'Image quarantined for security validation'
                            : imageUploadState.stage ===
                                'scanning'
                              ? 'Malware scan in progress'
                              : imageUploadState.stage ===
                                  'released'
                                ? 'Image released and inserted'
                                : imageUploadState.stage ===
                                    'rejected'
                                  ? 'Image rejected by security validation'
                                  : 'Governed image processing failed'
                }
              </Typography>

              {imageUploadState.error && (
                <Alert
                  severity="error"
                  variant="outlined"
                >
                  {
                    imageUploadState
                      .error
                  }
                </Alert>
              )}
            </Stack>
          </Box>
        )}

      {imageAssets &&
        selectedGovernedImage && (
          <Box
            role="region"
            aria-label="Selected governed image controls"
            sx={{
              px:
                1.5,
              py:
                1.5,
              bgcolor:
                'background.default',
              borderTop:
                1,
              borderColor:
                'divider',
            }}
          >
            <Stack spacing={1.5}>
              <Stack
                direction={{
                  xs:
                    'column',
                  md:
                    'row',
                }}
                spacing={1}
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
                    variant="subtitle2"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    Selected governed image
                  </Typography>

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    {
                      `${selectedGovernedImage.widthPct}% width · ${selectedGovernedImage.alignment} aligned`
                    }
                  </Typography>
                </Box>

                <Stack
                  direction="row"
                  role="toolbar"
                  aria-label="Governed image contextual toolbar"
                  spacing={0.75}
                  sx={{
                    flexWrap:
                      'wrap',
                    gap:
                      0.75,
                  }}
                >
                  <Button
                    size="small"
                    variant="outlined"
                    aria-label="Open governed image at full resolution"
                    disabled={
                      disabled
                    }
                    onClick={() =>
                      setImagePreview({
                        assetId:
                          selectedGovernedImage.assetId,
                        alt:
                          selectedGovernedImage.alt,
                      })
                    }
                  >
                    Open full resolution
                  </Button>

                  {(
                    [
                      25,
                      50,
                      75,
                      100,
                    ] as const
                  ).map(
                    widthPct => (
                      <Button
                        key={
                          `width-${widthPct}`
                        }
                        size="small"
                        aria-label={`Set governed image width to ${widthPct} percent`}
                        aria-pressed={
                          selectedGovernedImage
                            .widthPct ===
                          widthPct
                        }
                        variant={
                          selectedGovernedImage
                            .widthPct ===
                          widthPct
                            ? 'contained'
                            : 'outlined'
                        }
                        disabled={
                          disabled
                        }
                        onClick={() =>
                          updateSelectedGovernedImage({
                            widthPct,
                          })
                        }
                      >
                        {
                          `${widthPct}%`
                        }
                      </Button>
                    ),
                  )}

                  {(
                    [
                      'left',
                      'center',
                      'right',
                    ] as const
                  ).map(
                    alignment => (
                      <Button
                        key={
                          alignment
                        }
                        size="small"
                        aria-label={`Align governed image ${alignment}`}
                        aria-pressed={
                          selectedGovernedImage
                            .alignment ===
                          alignment
                        }
                        variant={
                          selectedGovernedImage
                            .alignment ===
                          alignment
                            ? 'contained'
                            : 'outlined'
                        }
                        disabled={
                          disabled
                        }
                        onClick={() =>
                          updateSelectedGovernedImage({
                            alignment,
                          })
                        }
                        sx={{
                          textTransform:
                            'capitalize',
                        }}
                      >
                        {
                          alignment
                        }
                      </Button>
                    ),
                  )}
                </Stack>
              </Stack>

              <Box>
                <Stack
                  direction="row"
                  sx={{
                    justifyContent:
                      'space-between',
                  }}
                >
                  <Typography
                    variant="caption"
                    sx={{
                      fontWeight:
                        700,
                    }}
                  >
                    Image width
                  </Typography>

                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    {
                      `${selectedGovernedImage.widthPct}%`
                    }
                  </Typography>
                </Stack>

                <Slider
                  size="small"
                  aria-label="Governed image width"
                  getAriaValueText={
                    value =>
                      `${value} percent`
                  }
                  min={
                    20
                  }
                  max={
                    100
                  }
                  step={
                    5
                  }
                  value={
                    selectedGovernedImage
                      .widthPct
                  }
                  valueLabelDisplay="auto"
                  disabled={
                    disabled
                  }
                  onChange={(
                    _event,
                    value,
                  ) => {
                    if (
                      typeof value ===
                        'number'
                    ) {
                      updateSelectedGovernedImage({
                        widthPct:
                          value,
                      })
                    }
                  }}
                />

                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{
                    display:
                      'block',
                    mt:
                      0.5,
                  }}
                >
                  Drag the visible image resize handle for pointer sizing. Quick-size buttons and the slider remain available for keyboard-accessible sizing.
                </Typography>
              </Box>

              <TextField
                size="small"
                label="Alt text"
                value={
                  imageAltDraft
                }
                disabled={
                  disabled
                }
                onChange={
                  event =>
                    setImageAltDraft(
                      event.target
                        .value
                        .slice(
                          0,
                          500,
                        ),
                    )
                }
                onBlur={
                  commitSelectedImageAlt
                }
                slotProps={{
                  htmlInput: {
                    maxLength:
                      500,
                  },
                }}
                helperText="Describe the screenshot or diagram for accessibility. Maximum 500 characters."
                fullWidth
              />

              <TextField
                size="small"
                label="Caption"
                value={
                  imageCaptionDraft
                }
                disabled={
                  disabled
                }
                onChange={
                  event =>
                    setImageCaptionDraft(
                      event.target
                        .value
                        .slice(
                          0,
                          1000,
                        ),
                    )
                }
                onBlur={
                  commitSelectedImageCaption
                }
                slotProps={{
                  htmlInput: {
                    maxLength:
                      1000,
                  },
                }}
                helperText="Optional visible caption. Maximum 1000 characters."
                fullWidth
              />

              <Stack
                direction={{
                  xs:
                    'column',
                  sm:
                    'row',
                }}
                spacing={1}
              >
                <input
                  ref={
                    replaceImageInputRef
                  }
                  type="file"
                  accept="image/png,image/jpeg,image/webp"
                  style={{
                    display:
                      'none',
                  }}
                  onChange={
                    event => {
                      const file =
                        event.target
                          .files
                          ?.[0] ??
                        null

                      event.target.value =
                        ''

                      void replaceSelectedGovernedImage(
                        file,
                      )
                    }
                  }
                />

                <Button
                  size="small"
                  variant="outlined"
                  disabled={
                    disabled ||
                    Boolean(
                      imageUploadState &&
                      imageUploadState.stage !==
                        'released' &&
                      imageUploadState.stage !==
                        'rejected' &&
                      imageUploadState.stage !==
                        'failed',
                    )
                  }
                  onClick={() =>
                    replaceImageInputRef
                      .current
                      ?.click()
                  }
                >
                  Replace image
                </Button>

                <Button
                  size="small"
                  variant="outlined"
                  color="error"
                  disabled={
                    disabled
                  }
                  onClick={
                    removeSelectedGovernedImage
                  }
                >
                  Remove image
                </Button>
              </Stack>
            </Stack>
          </Box>
        )}
      <Divider />

      <Dialog
        open={
          linkDialogOpen
        }
        onClose={() =>
          setLinkDialogOpen(
            false,
          )
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          External Hyperlink
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            <TextField
              label="Display Text"
              value={
                linkDisplayText
              }
              onChange={
                event =>
                  setLinkDisplayText(
                    event.target.value,
                  )
              }
              fullWidth
            />

            <TextField
              label="URL"
              placeholder="https://..."
              value={
                linkHref
              }
              error={
                Boolean(
                  linkError,
                )
              }
              helperText={
                linkError ??
                'HTTP, HTTPS, and mailto links are supported.'
              }
              onChange={
                event =>
                  setLinkHref(
                    event.target.value,
                  )
              }
              fullWidth
            />

            <FormControlLabel
              control={
                <Checkbox
                  checked={
                    linkOpenNewTab
                  }
                  onChange={
                    event =>
                      setLinkOpenNewTab(
                        event.target.checked,
                      )
                  }
                />
              }
              label="Open in new tab"
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          {editor?.isActive(
            'link',
          ) && (
            <Button
              onClick={() => {
                editor
                  .chain()
                  .focus()
                  .unsetLink()
                  .run()

                setLinkHref(
                  '',
                )

                setLinkDialogOpen(
                  false,
                )
              }}
            >
              Remove Link
            </Button>
          )}

          <Button
            onClick={() =>
              setLinkDialogOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            onClick={
              applyLink
            }
          >
            Apply Link
          </Button>
        </DialogActions>
      </Dialog>

      <Divider />

      <Box
        sx={{
          minHeight,
          px:
            2,
          py:
            1.5,
          bgcolor:
            disabled
              ? 'action.disabledBackground'
              : 'background.paper',

          '& .tiptap': {
            outline:
              'none',
            minHeight:
              minHeight - 24,
            fontSize:
              '0.95rem',
            lineHeight:
              1.65,
          },

          '& .tiptap p': {
            my:
              1,
          },

          '& .tiptap h2': {
            mt:
              2,
            mb:
              1,
            fontSize:
              '1.25rem',
          },

          '& .tiptap h3': {
            mt:
              1.75,
            mb:
              0.75,
            fontSize:
              '1.08rem',
          },

          '& .tiptap h1': {
            mt:
              2.25,
            mb:
              1,
            fontSize:
              '1.5rem',
            fontWeight:
              800,
          },

          '& .tiptap blockquote': {
            my:
              1.5,
            pl:
              2,
            borderLeft:
              '4px solid',
            borderColor:
              'primary.main',
            color:
              'text.secondary',
          },

          '& .tiptap hr': {
            my:
              2,
            border:
              0,
            borderTop:
              '1px solid',
            borderColor:
              'divider',
          },

          '& .tiptap [data-paragraph-style="emphasis"]': {
            fontStyle:
              'italic',
            color:
              'text.secondary',
          },

          '& .tiptap [data-text-align="center"]': {
            textAlign:
              'center',
          },

          '& .tiptap [data-text-align="right"]': {
            textAlign:
              'right',
          },

          '& .tiptap [data-text-align="justify"]': {
            textAlign:
              'justify',
          },

          '& .tiptap [data-indent-level="1"]': {
            ml:
              3,
          },

          '& .tiptap [data-indent-level="2"]': {
            ml:
              6,
          },

          '& .tiptap [data-indent-level="3"]': {
            ml:
              9,
          },

          '& .tiptap [data-indent-level="4"]': {
            ml:
              12,
          },

          '& .tiptap [data-indent-level="5"]': {
            ml:
              15,
          },

          '& .tiptap [data-indent-level="6"]': {
            ml:
              18,
          },

          '& .tiptap [data-list-style="disc"]': {
            listStyleType:
              'disc',
          },

          '& .tiptap [data-list-style="circle"]': {
            listStyleType:
              'circle',
          },

          '& .tiptap [data-list-style="square"]': {
            listStyleType:
              'square',
          },

          '& .tiptap [data-list-style="decimal"]': {
            listStyleType:
              'decimal',
          },

          '& .tiptap [data-list-style="lower-alpha"]': {
            listStyleType:
              'lower-alpha',
          },

          '& .tiptap [data-list-style="upper-alpha"]': {
            listStyleType:
              'upper-alpha',
          },

          '& .tiptap [data-list-style="lower-roman"]': {
            listStyleType:
              'lower-roman',
          },

          '& .tiptap [data-list-style="upper-roman"]': {
            listStyleType:
              'upper-roman',
          },

          '& .tiptap [data-font-family="aptos"]': {
            fontFamily:
              '"Aptos","Segoe UI",sans-serif',
          },

          '& .tiptap [data-font-family="arial"]': {
            fontFamily:
              'Arial,sans-serif',
          },

          '& .tiptap [data-font-family="calibri"]': {
            fontFamily:
              'Calibri,"Segoe UI",sans-serif',
          },

          '& .tiptap [data-font-family="georgia"]': {
            fontFamily:
              'Georgia,serif',
          },

          '& .tiptap [data-font-family="times-new-roman"]': {
            fontFamily:
              '"Times New Roman",serif',
          },

          '& .tiptap [data-font-family="verdana"]': {
            fontFamily:
              'Verdana,sans-serif',
          },

          '& .tiptap [data-font-size="10"]': {
            fontSize:
              '10pt',
          },

          '& .tiptap [data-font-size="11"]': {
            fontSize:
              '11pt',
          },

          '& .tiptap [data-font-size="12"]': {
            fontSize:
              '12pt',
          },

          '& .tiptap [data-font-size="14"]': {
            fontSize:
              '14pt',
          },

          '& .tiptap [data-font-size="16"]': {
            fontSize:
              '16pt',
          },

          '& .tiptap [data-font-size="18"]': {
            fontSize:
              '18pt',
          },

          '& .tiptap [data-font-size="20"]': {
            fontSize:
              '20pt',
          },

          '& .tiptap [data-font-size="24"]': {
            fontSize:
              '24pt',
          },

          '& .tiptap [data-font-size="28"]': {
            fontSize:
              '28pt',
          },

          '& .tiptap [data-font-size="32"]': {
            fontSize:
              '32pt',
          },

          '& .tiptap [data-text-color="black"]': {
            color: theme =>
              theme.palette.mode ===
                'dark'
                ? theme.palette
                    .common.white
                : '#111827',
          },

          '& .tiptap [data-text-color="dark-gray"]': {
            color:
              'text.primary',
          },

          '& .tiptap [data-text-color="gray"]': {
            color:
              'text.secondary',
          },

          '& .tiptap [data-text-color="red"]': {
            color:
              'error.main',
          },

          '& .tiptap [data-text-color="orange"]': {
            color:
              'warning.main',
          },

          '& .tiptap [data-text-color="yellow"]': {
            color: theme =>
              theme.palette.mode ===
                'dark'
                ? '#fde047'
                : '#a16207',
          },

          '& .tiptap [data-text-color="green"]': {
            color:
              'success.main',
          },

          '& .tiptap [data-text-color="blue"]': {
            color:
              'primary.main',
          },

          '& .tiptap [data-text-color="purple"]': {
            color: theme =>
              theme.palette.mode ===
                'dark'
                ? '#c4b5fd'
                : '#7c3aed',
          },

          '& .tiptap mark[data-highlight-color="yellow"]': {
            bgcolor: theme =>
              theme.palette.mode ===
                'dark'
                ? '#713f12'
                : '#fef08a',
          },

          '& .tiptap mark[data-highlight-color="green"]': {
            bgcolor: theme =>
              theme.palette.mode ===
                'dark'
                ? '#14532d'
                : '#bbf7d0',
          },

          '& .tiptap mark[data-highlight-color="blue"]': {
            bgcolor: theme =>
              theme.palette.mode ===
                'dark'
                ? '#1e3a8a'
                : '#bfdbfe',
          },

          '& .tiptap mark[data-highlight-color="pink"]': {
            bgcolor: theme =>
              theme.palette.mode ===
                'dark'
                ? '#831843'
                : '#fbcfe8',
          },

          '& .tiptap mark[data-highlight-color="orange"]': {
            bgcolor: theme =>
              theme.palette.mode ===
                'dark'
                ? '#7c2d12'
                : '#fed7aa',
          },

          '& .tiptap mark[data-highlight-color="gray"]': {
            bgcolor: theme =>
              theme.palette.mode ===
                'dark'
                ? '#374151'
                : '#d1d5db',
          },

          '& .tiptap mark': {
            color:
              'inherit',
            borderRadius:
              0.35,
            px:
              0.1,
          },
          '& .tiptap [data-arty-reference-runtime="true"]': {
            border:
              '1px solid',
            borderColor:
              'primary.main',
            bgcolor:
              'action.hover',
            color:
              'primary.main',
            borderRadius:
              999,
            px:
              0.75,
            py:
              0.15,
            font:
              'inherit',
            fontWeight:
              700,
            cursor:
              'pointer',
          },

          '& .tiptap .arty-governed-find-match': {
            bgcolor:
              'warning.light',
            borderRadius:
              0.25,
            boxShadow:
              'inset 0 -2px 0 rgba(161,98,7,.35)',
          },

          '& .tiptap .arty-governed-find-current': {
            bgcolor:
              'warning.main',
            color:
              'warning.contrastText',
            boxShadow:
              'inset 0 0 0 1px rgba(120,53,15,.45)',
          },

          '& .tiptap [data-arty-comment-anchor="true"]': {
            bgcolor:
              'action.selected',
            textDecoration:
              'underline',
            textDecorationStyle:
              'dotted',
            textDecorationThickness:
              '2px',
            textUnderlineOffset:
              '3px',
            cursor:
              'pointer',
          },

          '& .tiptap [data-arty-internal-link="true"]': {
            color:
              'primary.main',
            textDecoration:
              'underline',
            textDecorationStyle:
              'dotted',
            textUnderlineOffset:
              '3px',
            cursor:
              'pointer',
          },
          '& .tiptap [data-governed-image-runtime="true"]': {
            maxWidth:
              '100%',
            minWidth:
              0,
            boxSizing:
              'border-box',
          },

          '& .tiptap [data-governed-image-runtime="true"] img': {
            maxWidth:
              '100%',
            height:
              'auto',
          },

          '& .tiptap [data-governed-image-caption="true"]': {
            maxWidth:
              '100%',
            overflowWrap:
              'anywhere',
            wordBreak:
              'break-word',
          },

          '@media (pointer: coarse)': {
            '& .tiptap [data-governed-image-resize-handle]': {
              width:
                '32px !important',
              height:
                '44px !important',
            },
          },
          '& .tiptap .tableWrapper': {
            maxWidth:
              '100%',
            overflowX:
              'auto',
          },

          '& .tiptap table': {
            width:
              '100%',
            minWidth:
              640,
            borderCollapse:
              'collapse',
            my:
              1.5,
          },

          '& .tiptap th, & .tiptap td': {
            border:
              '1px solid',
            borderColor:
              'divider',
            px:
              1,
            py:
              0.75,
            verticalAlign:
              'top',
          },

          '& .tiptap th': {
            bgcolor:
              'action.hover',
            fontWeight:
              700,
          },

          '& .tiptap a': {
            color:
              'primary.main',
            textDecoration:
              'underline',
          },
        }}
      >
        <EditorContent
          editor={
            editor
          }
        />
      </Box>
      {referenceContext &&
        referencePickerMode && (
          <GovernedRichTextReferencePicker
            open
            mode={
              referencePickerMode
            }
            context={
              referenceContext
            }
            selectedText={
              referenceSelectedText
            }
            onClose={() =>
              setReferencePickerMode(
                null,
              )
            }
            onSelect={
              insertReferenceTarget
            }
          />
        )}
      {imageAssets && (
        <Dialog
          open={
            imageInsertDialogOpen
          }
          onClose={() =>
            setImageInsertDialogOpen(
              false,
            )
          }
          fullWidth
          maxWidth="sm"
        >
          <DialogTitle>
            Insert Governed Image
          </DialogTitle>

          <DialogContent>
            <Stack
              spacing={
                1.5
              }
              sx={{
                pt:
                  1,
              }}
            >
              <Typography
                variant="body2"
                color="text.secondary"
              >
                Upload a new image through the governed security pipeline or reuse an image already released for this Artifact.
              </Typography>

              <Button
                variant="contained"
                onClick={() => {
                  setImageInsertDialogOpen(
                    false,
                  )

                  imageInputRef
                    .current
                    ?.click()
                }}
              >
                Upload New Image
              </Button>

              <Button
                variant="outlined"
                onClick={() => {
                  setImageInsertDialogOpen(
                    false,
                  )

                  setImageAssetPickerOpen(
                    true,
                  )
                }}
              >
                Select Existing
              </Button>
            </Stack>
          </DialogContent>

          <DialogActions>
            <Button
              onClick={() =>
                setImageInsertDialogOpen(
                  false,
                )
              }
            >
              Cancel
            </Button>
          </DialogActions>
        </Dialog>
      )}

      {imageAssets &&
        imageAssetPickerOpen && (
          <GovernedRichTextImageAssetPicker
            imageAssets={
              imageAssets
            }
            onClose={() =>
              setImageAssetPickerOpen(
                false,
              )
            }
            onSelect={
              insertExistingGovernedImage
            }
          />
        )}
      {imageAssets && (
        <GovernedRichTextImageLightbox
          open={Boolean(
            imagePreview,
          )}
          imageAssets={
            imageAssets
          }
          assetId={
            imagePreview
              ?.assetId ??
            null
          }
          alt={
            imagePreview
              ?.alt ??
            ''
          }
          onClose={() =>
            setImagePreview(
              null,
            )
          }
        />
      )}
    </Paper>
  )
}

const expandedWorkspaceFocusableSelector =
  [
    'a[href]',
    'button:not([disabled])',
    'input:not([disabled]):not([type="hidden"])',
    'select:not([disabled])',
    'textarea:not([disabled])',
    '[contenteditable="true"]',
    '[tabindex]:not([tabindex="-1"])',
  ].join(
    ',',
  )

export default function GovernedRichTextEditor(
  props:
    GovernedRichTextEditorProps,
) {
  const [
    expanded,
    setExpanded,
  ] =
    useState(
      false,
    )

  const onRequestFlush =
    props.onRequestFlush

  const expandedRootRef =
    useRef<
      HTMLDivElement |
      null
    >(
      null,
    )

  const expandedReturnFocusRef =
    useRef<
      HTMLElement |
      null
    >(
      null,
    )

  const previousExpandedRef =
    useRef(
      expanded,
    )

  useEffect(
    () => {
      const previousExpanded =
        previousExpandedRef.current

      previousExpandedRef.current =
        expanded

      if (
        previousExpanded &&
        !expanded
      ) {
        void onRequestFlush?.()
      }
    },
    [
      expanded,
      onRequestFlush,
    ],
  )
  useEffect(
    () => {
      if (!expanded) {
        return
      }

      const activeElement =
        document.activeElement

      if (
        activeElement instanceof
          HTMLElement
      ) {
        expandedReturnFocusRef.current =
          activeElement
      }

      const body =
        document.body

      const previousOverflow =
        body.style.overflow

      const previousPaddingRight =
        body.style.paddingRight

      if (
        previousOverflow !==
        'hidden'
      ) {
        const scrollbarWidth =
          Math.max(
            0,
            window.innerWidth -
              document
                .documentElement
                .clientWidth,
          )

        if (
          scrollbarWidth >
          0
        ) {
          const currentPaddingRight =
            Number.parseFloat(
              window
                .getComputedStyle(
                  body,
                )
                .paddingRight,
            ) ||
            0

          body.style.paddingRight =
            `${currentPaddingRight + scrollbarWidth}px`
        }

        body.style.overflow =
          'hidden'
      }

      const focusFrame =
        window.requestAnimationFrame(
          () => {
            const currentRoot =
              expandedRootRef.current

            if (!currentRoot) {
              return
            }

            const currentActive =
              document.activeElement

            if (
              !(
                currentActive instanceof
                  HTMLElement
              ) ||
              !currentRoot.contains(
                currentActive,
              )
            ) {
              currentRoot.focus({
                preventScroll:
                  true,
              })
            }
          },
        )

      return () => {
        window.cancelAnimationFrame(
          focusFrame,
        )

        body.style.overflow =
          previousOverflow

        body.style.paddingRight =
          previousPaddingRight

        const returnFocus =
          expandedReturnFocusRef.current

        expandedReturnFocusRef.current =
          null

        if (
          returnFocus?.isConnected
        ) {
          window.requestAnimationFrame(
            () => {
              if (
                returnFocus.isConnected
              ) {
                returnFocus.focus({
                  preventScroll:
                    true,
                })
              }
            },
          )
        }
      }
    },
    [
      expanded,
    ],
  )

  function closeExpandedWorkspace() {
    if (!expanded) {
      return
    }

    setExpanded(
      false,
    )
  }

  function handleExpandedWorkspaceKeyDown(
    event:
      ReactKeyboardEvent<HTMLDivElement>,
  ) {
    if (
      !expanded ||
      event.defaultPrevented
    ) {
      return
    }

    if (
      event.key ===
      'Escape'
    ) {
      event.preventDefault()
      event.stopPropagation()

      closeExpandedWorkspace()

      return
    }

    if (
      event.key !==
      'Tab'
    ) {
      return
    }

    const root =
      expandedRootRef.current

    if (!root) {
      return
    }

    const focusable =
      Array.from(
        root.querySelectorAll<HTMLElement>(
          expandedWorkspaceFocusableSelector,
        ),
      ).filter(
        element => {
          if (
            element.getAttribute(
              'aria-hidden',
            ) ===
            'true'
          ) {
            return false
          }

          const style =
            window.getComputedStyle(
              element,
            )

          return (
            style.display !==
              'none' &&
            style.visibility !==
              'hidden'
          )
        },
      )

    if (
      focusable.length ===
      0
    ) {
      event.preventDefault()

      root.focus({
        preventScroll:
          true,
      })

      return
    }

    const first =
      focusable[0]

    const last =
      focusable[
        focusable.length -
        1
      ]

    const active =
      document.activeElement

    const activeWithinRoot =
      active instanceof
        Node &&
      root.contains(
        active,
      )

    if (
      event.shiftKey
    ) {
      if (
        !activeWithinRoot ||
        active ===
          first ||
        active ===
          root
      ) {
        event.preventDefault()

        last?.focus({
          preventScroll:
            true,
        })
      }

      return
    }

    if (
      !activeWithinRoot ||
      active ===
        last ||
      active ===
        root
    ) {
      event.preventDefault()

      first?.focus({
        preventScroll:
          true,
      })
    }
  }
  const expandable =
    props.expandable ??
    true

  return (
    <Box
      ref={
        expandedRootRef
      }
      role={
        expanded
          ? 'dialog'
          : undefined
      }
      aria-modal={
        expanded
          ? true
          : undefined
      }
      aria-label={
        expanded
          ? `Expanded ${props.label} editor`
          : undefined
      }
      tabIndex={
        expanded
          ? -1
          : undefined
      }
      data-arty-expanded-rich-text-workspace={
        expanded
          ? 'true'
          : undefined
      }
      onKeyDownCapture={
        expanded
          ? handleExpandedWorkspaceKeyDown
          : undefined
      }
      sx={
        expanded
          ? {
              position:
                'fixed',
              inset:
                0,
              height:
                '100dvh',
              maxHeight:
                '100dvh',
              overflow:
                'hidden',
              overscrollBehavior:
                'contain',
              zIndex: theme =>
                theme.zIndex
                  .modal +
                2,
              display:
                'flex',
              flexDirection:
                'column',
              bgcolor:
                'background.default',
            }
          : {
              position:
                'relative',
            }
      }
    >
      <Box
        sx={{
          display:
            expanded
              ? 'flex'
              : 'none',
          alignItems:
            'center',
          justifyContent:
            'space-between',
          gap:
            2,
          px:
            2,
          py:
            1.25,
          borderBottom:
            1,
          borderColor:
            'divider',
          bgcolor:
            'background.paper',
        }}
      >
        <Box>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                800,
            }}
          >
            {props.label}
          </Typography>

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Expanded Arty rich-text editing workspace
          </Typography>
        </Box>

        <Tooltip title="Exit expanded editor">
          <IconButton
            aria-label={`Close expanded ${props.label} editor`}
            onClick={
              closeExpandedWorkspace
            }
          >
            <CloseFullscreenRoundedIcon />
          </IconButton>
        </Tooltip>
      </Box>

      <Box
        sx={
          expanded
            ? {
                flex:
                  1,
                minHeight:
                  0,
                minWidth:
                  0,
                overflowY:
                  'auto',
                overscrollBehavior:
                  'contain',
                p: {
                  xs:
                    1,
                  md:
                    2.5,
                },
              }
            : {}
        }
      >
        <Box
          sx={{
            width:
              '100%',
            maxWidth:
              expanded
                ? 1700
                : 'none',
            mx:
              'auto',
          }}
        >
          <GovernedRichTextEditorCore
            {...props}
            expanded={
              expanded
            }
            onToggleExpanded={
              expandable
                ? () =>
                    setExpanded(
                      value =>
                        !value,
                    )
                : undefined
            }
            minHeight={
              expanded
                ? Math.max(
                    props.minHeight ??
                    260,
                    640,
                  )
                : props.minHeight
            }
          />
        </Box>
      </Box>
    </Box>
  )
}
