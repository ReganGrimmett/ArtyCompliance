import {
  Box,
  Typography,
} from '@mui/material'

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
  useState,
} from 'react'

import {
  createGovernedRichTextAttachmentExtension,
} from './GovernedRichTextAttachmentExtension'

import type {
  GovernedRichTextAttachmentAssetContext,
} from './GovernedRichTextAttachmentExtension'

import {
  GovernedRichTextCommentExtension,
} from './GovernedRichTextCommentExtension'

import useGovernedRichTextCommentAuthoring
  from './useGovernedRichTextCommentAuthoring'

import type {
  GovernedRichTextCommentContext,
} from '../../services/api/governedRichTextComments'

import {
  createGovernedRichTextImageExtension,
} from './GovernedRichTextImageExtension'

import GovernedRichTextImageLightbox
  from './GovernedRichTextImageLightbox'

import {
  createGovernedRichTextPresentationExtensions,
} from './GovernedRichTextPresentationExtension'

import {
  createGovernedRichTextReferenceExtensions,
} from './GovernedRichTextReferenceExtension'

import type {
  GovernedRichTextReferenceContext,
} from './GovernedRichTextReferenceExtension'

import type {
  GovernedRichTextImageAssetContext,
  GovernedRichTextImageOpenRequest,
} from './GovernedRichTextImageExtension'

import type {
  GovernedRichTextDocument,
} from './GovernedRichTextEditor'

type Props = {
  value:
    GovernedRichTextDocument | null
  emptyText?: string
  imageAssets?:
    GovernedRichTextImageAssetContext

  attachmentAssets?:
    GovernedRichTextAttachmentAssetContext
  referenceContext?:
    GovernedRichTextReferenceContext
  commentContext?:
    GovernedRichTextCommentContext
}

function emptyDocument() {
  return {
    type:
      'doc',
    content: [
      {
        type:
          'paragraph',
      },
    ],
  }
}

function parseDocument(
  value:
    GovernedRichTextDocument | null,
) {
  if (!value?.contentJson) {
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

export default function GovernedRichTextViewer({
  value,
  emptyText =
    'No content has been provided.',
  imageAssets,
  attachmentAssets,
  referenceContext,
  commentContext,
}: Props) {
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
              true,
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
                  'view',
              })
            : []
        ),
        ...(
          attachmentAssets
            ? [
                createGovernedRichTextAttachmentExtension({
                  ...attachmentAssets,
                  interactionMode:
                    'view',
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
                    'view',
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
        parseDocument(
          value,
        ),
      editable:
        false,
    })

  const commentAuthoring =
    useGovernedRichTextCommentAuthoring({
      editor,
      commentContext,
    })

  useEffect(
    () => {
      if (!editor) {
        return
      }

      editor.commands.setContent(
        parseDocument(
          value,
        ),
        {
          emitUpdate:
            false,
        },
      )
    },
    [
      editor,
      value,
    ],
  )

  if (!value) {
    return (
      <Box>
        <Typography
          variant="body2"
          color="text.secondary"
        >
          {emptyText}
        </Typography>

        {commentAuthoring.surface}
      </Box>
    )
  }

  return (
    <Box
      sx={{
        overflowWrap:
          'anywhere',

        '& .tiptap': {
          outline:
            'none',
          lineHeight:
            1.7,
          fontSize:
            '0.95rem',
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

      {commentAuthoring.surface}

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
    </Box>
  )
}
