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
} from 'react'

import {
  createGovernedRichTextImageExtension,
} from './GovernedRichTextImageExtension'

import GovernedRichTextImageLightbox
  from './GovernedRichTextImageLightbox'

import GovernedRichTextToolbar
  from './GovernedRichTextToolbar'

import {
  createGovernedRichTextPresentationExtensions,
} from './GovernedRichTextPresentationExtension'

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

import type {
  GovernedRichTextToolbarProfileId,
} from './GovernedRichTextToolbarProfiles'

import type {
  GovernedRichTextImageAssetContext,
  GovernedRichTextImageOpenRequest,
} from './GovernedRichTextImageExtension'

import {
  uploadOrganizationArtifactRichTextImage,
  waitForOrganizationArtifactRichTextImageSecurityRelease,
} from '../../features/artifacts/services/organizationArtifactRichTextImageUpload'

import type {
  OrganizationArtifactRichTextImageUploadProgress,
} from '../../features/artifacts/services/organizationArtifactRichTextImageUpload'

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

  referenceContext?:
    GovernedRichTextReferenceContext
  onChange: (
    value:
      GovernedRichTextDocument | null,
  ) => void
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
  referenceContext,
  onChange,
  expanded,
  onToggleExpanded,
}: GovernedRichTextEditorCoreProps) {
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
        ...createGovernedRichTextPresentationExtensions(),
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

          setSelectedGovernedImage({
            assetId,
            alt,
            widthPct,
            alignment,
          })

          setImageAltDraft(
            alt,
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
          ![
            'image/png',
            'image/jpeg',
            'image/webp',
          ].includes(
            file.type,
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
  function updateSelectedGovernedImage(
    attributes:
      Partial<{
        alt: string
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
      ![
        'image/png',
        'image/jpeg',
        'image/webp',
      ].includes(
        file.type,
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
          imageInputRef
            .current
            ?.click()
        }
        onToggleExpanded={
          onToggleExpanded
        }
      />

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
                  spacing={0.75}
                  sx={{
                    flexWrap:
                      'wrap',
                    gap:
                      0.75,
                  }}
                >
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

  const expandable =
    props.expandable ??
    true

  return (
    <Box
      sx={
        expanded
          ? {
              position:
                'fixed',
              inset:
                0,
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
            onClick={() =>
              setExpanded(
                false,
              )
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
                overflowY:
                  'auto',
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
