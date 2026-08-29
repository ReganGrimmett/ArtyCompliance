import {
  Box,
  Button,
  Divider,
  Paper,
  Stack,
  TextField,
  ToggleButton,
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

import type {
  AssessmentObjectiveRichTextDocument,
} from '../../../../services/api/assessmentObjective'

type Props = {
  label: string
  value:
    AssessmentObjectiveRichTextDocument | null
  disabled?: boolean
  minHeight?: number
  onChange: (
    value:
      AssessmentObjectiveRichTextDocument | null,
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
    AssessmentObjectiveRichTextDocument | null,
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


export default function AssessmentObjectiveRichTextEditor({
  label,
  value,
  disabled = false,
  minHeight = 260,
  onChange,
}: Props) {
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
          blockquote:
            false,
          code:
            false,
          codeBlock:
            false,
          horizontalRule:
            false,
          strike:
            false,
          heading: {
            levels: [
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
        TableKit,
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

  function applyLink() {
    if (
      !editor ||
      disabled
    ) {
      return
    }

    const normalized =
      linkHref.trim()

    if (
      !normalized
    ) {
      editor
        .chain()
        .focus()
        .unsetLink()
        .run()

      setLinkError(
        null,
      )

      return
    }

    if (
      !/^https:\/\/|^mailto:/i.test(
        normalized,
      )
    ) {
      setLinkError(
        'Use an HTTPS or mailto link.',
      )

      return
    }

    editor
      .chain()
      .focus()
      .extendMarkRange(
        'link',
      )
      .setLink({
        href:
          normalized,
      })
      .run()

    setLinkError(
      null,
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

      <Box
        sx={{
          p:
            1,
          display:
            'flex',
          flexWrap:
            'wrap',
          gap:
            0.75,
          alignItems:
            'center',
          bgcolor:
            'action.hover',
        }}
      >
        <ToggleButton
          size="small"
          value="paragraph"
          selected={
            editor?.isActive(
              'paragraph',
            ) ??
            false
          }
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .setParagraph()
              .run()
          }
        >
          P
        </ToggleButton>

        <ToggleButton
          size="small"
          value="heading2"
          selected={
            editor?.isActive(
              'heading',
              {
                level:
                  2,
              },
            ) ??
            false
          }
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .toggleHeading({
                level:
                  2,
              })
              .run()
          }
        >
          H2
        </ToggleButton>

        <ToggleButton
          size="small"
          value="heading3"
          selected={
            editor?.isActive(
              'heading',
              {
                level:
                  3,
              },
            ) ??
            false
          }
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .toggleHeading({
                level:
                  3,
              })
              .run()
          }
        >
          H3
        </ToggleButton>

        <ToggleButton
          size="small"
          value="bold"
          selected={
            editor?.isActive(
              'bold',
            ) ??
            false
          }
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .toggleBold()
              .run()
          }
        >
          B
        </ToggleButton>

        <ToggleButton
          size="small"
          value="italic"
          selected={
            editor?.isActive(
              'italic',
            ) ??
            false
          }
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .toggleItalic()
              .run()
          }
        >
          I
        </ToggleButton>

        <ToggleButton
          size="small"
          value="underline"
          selected={
            editor?.isActive(
              'underline',
            ) ??
            false
          }
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .toggleUnderline()
              .run()
          }
        >
          U
        </ToggleButton>

        <Button
          size="small"
          variant={
            editor?.isActive(
              'bulletList',
            )
              ? 'contained'
              : 'outlined'
          }
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .toggleBulletList()
              .run()
          }
        >
          Bullets
        </Button>

        <Button
          size="small"
          variant={
            editor?.isActive(
              'orderedList',
            )
              ? 'contained'
              : 'outlined'
          }
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .toggleOrderedList()
              .run()
          }
        >
          Numbered
        </Button>

        <Button
          size="small"
          variant="outlined"
          disabled={
            disabled ||
            !editor
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .insertTable({
                rows:
                  3,
                cols:
                  3,
                withHeaderRow:
                  true,
              })
              .run()
          }
        >
          Table
        </Button>

        <Button
          size="small"
          variant="text"
          disabled={
            disabled ||
            !editor ||
            !editor.can()
              .undo()
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .undo()
              .run()
          }
        >
          Undo
        </Button>

        <Button
          size="small"
          variant="text"
          disabled={
            disabled ||
            !editor ||
            !editor.can()
              .redo()
          }
          onClick={() =>
            editor
              ?.chain()
              .focus()
              .redo()
              .run()
          }
        >
          Redo
        </Button>
      </Box>

      <Divider />

      <Stack
        direction={{
          xs:
            'column',
          sm:
            'row',
        }}
        spacing={1}
        sx={{
          px:
            1.5,
          py:
            1,
          alignItems: {
            sm:
              'flex-start',
          },
        }}
      >
        <TextField
          size="small"
          fullWidth
          label="Link"
          placeholder="https://..."
          value={
            linkHref
          }
          disabled={
            disabled
          }
          error={
            Boolean(
              linkError,
            )
          }
          helperText={
            linkError ??
            'Select text, then apply a governed link.'
          }
          onChange={
            event =>
              setLinkHref(
                event.target.value,
              )
          }
        />

        <Button
          variant="outlined"
          disabled={
            disabled ||
            !editor
          }
          onClick={
            applyLink
          }
          sx={{
            minWidth:
              110,
            minHeight:
              40,
          }}
        >
          Apply Link
        </Button>

        <Button
          variant="text"
          disabled={
            disabled ||
            !editor ||
            !editor.isActive(
              'link',
            )
          }
          onClick={() => {
            editor
              ?.chain()
              .focus()
              .unsetLink()
              .run()

            setLinkHref(
              '',
            )

            setLinkError(
              null,
            )
          }}
          sx={{
            minWidth:
              110,
            minHeight:
              40,
          }}
        >
          Remove Link
        </Button>
      </Stack>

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

          '& .tiptap table': {
            width:
              '100%',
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
    </Paper>
  )
}