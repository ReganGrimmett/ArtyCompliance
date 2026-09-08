import type {
  Editor,
} from '@tiptap/core'

import {
  Box,
  Button,
  Divider,
  FormControl,
  IconButton,
  Menu,
  MenuItem,
  Select,
  Stack,
  ToggleButton,
  Tooltip,
  Typography,
} from '@mui/material'

import AlternateEmailRoundedIcon
  from '@mui/icons-material/AlternateEmailRounded'

import AccountTreeRoundedIcon
  from '@mui/icons-material/AccountTreeRounded'

import ArrowDropDownRoundedIcon
  from '@mui/icons-material/ArrowDropDownRounded'

import BorderColorRoundedIcon
  from '@mui/icons-material/BorderColorRounded'

import DeleteOutlineRoundedIcon
  from '@mui/icons-material/DeleteOutlineRounded'

import FormatAlignCenterRoundedIcon
  from '@mui/icons-material/FormatAlignCenterRounded'

import FormatAlignJustifyRoundedIcon
  from '@mui/icons-material/FormatAlignJustifyRounded'

import FormatAlignLeftRoundedIcon
  from '@mui/icons-material/FormatAlignLeftRounded'

import FormatAlignRightRoundedIcon
  from '@mui/icons-material/FormatAlignRightRounded'

import FormatBoldRoundedIcon
  from '@mui/icons-material/FormatBoldRounded'

import FormatClearRoundedIcon
  from '@mui/icons-material/FormatClearRounded'

import FormatColorTextRoundedIcon
  from '@mui/icons-material/FormatColorTextRounded'

import FormatIndentDecreaseRoundedIcon
  from '@mui/icons-material/FormatIndentDecreaseRounded'

import FormatIndentIncreaseRoundedIcon
  from '@mui/icons-material/FormatIndentIncreaseRounded'

import FormatItalicRoundedIcon
  from '@mui/icons-material/FormatItalicRounded'

import FormatListBulletedRoundedIcon
  from '@mui/icons-material/FormatListBulletedRounded'

import FormatListNumberedRoundedIcon
  from '@mui/icons-material/FormatListNumberedRounded'

import FormatQuoteRoundedIcon
  from '@mui/icons-material/FormatQuoteRounded'

import FormatUnderlinedRoundedIcon
  from '@mui/icons-material/FormatUnderlinedRounded'

import HorizontalRuleRoundedIcon
  from '@mui/icons-material/HorizontalRuleRounded'

import ImageRoundedIcon
  from '@mui/icons-material/ImageRounded'

import LinkRoundedIcon
  from '@mui/icons-material/LinkRounded'

import MoreHorizRoundedIcon
  from '@mui/icons-material/MoreHorizRounded'

import OpenInFullRoundedIcon
  from '@mui/icons-material/OpenInFullRounded'

import CloseFullscreenRoundedIcon
  from '@mui/icons-material/CloseFullscreenRounded'

import RedoRoundedIcon
  from '@mui/icons-material/RedoRounded'

import StrikethroughSRoundedIcon
  from '@mui/icons-material/StrikethroughSRounded'

import TableChartRoundedIcon
  from '@mui/icons-material/TableChartRounded'

import UndoRoundedIcon
  from '@mui/icons-material/UndoRounded'

import {
  useEffect,
  useState,
  type MouseEvent,
  type ReactNode,
} from 'react'

import {
  governedBulletStyles,
  governedFontFamilies,
  governedFontSizes,
  governedHighlightColors,
  governedNumberStyles,
  governedTextColors,
  maximumGovernedIndentLevel,
  normalizeGovernedIndentLevel,
} from './GovernedRichTextPresentationExtension'

import {
  resolveGovernedRichTextToolbarProfile,
} from './GovernedRichTextToolbarProfiles'

import type {
  GovernedRichTextCommandId,
  GovernedRichTextToolbarProfileId,
} from './GovernedRichTextToolbarProfiles'

type Props = {
  editor:
    Editor |
    null

  profile?:
    GovernedRichTextToolbarProfileId

  disabled?: boolean

  imageEnabled?: boolean

  referenceEnabled?: boolean

  imageBusy?: boolean

  expanded?: boolean

  stickyTop?: number

  onRequestExternalLink?: () => void

  onRequestInternalLink?: () => void

  onRequestReference?: () => void

  onRequestImage?: () => void

  onToggleExpanded?: () => void
}

type StyleValue =
  | 'normal'
  | 'emphasis'
  | 'heading1'
  | 'heading2'
  | 'heading3'
  | 'blockquote'

function ToolbarDivider() {
  return (
    <Divider
      orientation="vertical"
      flexItem
      sx={{
        mx:
          0.35,
        my:
          0.35,
      }}
    />
  )
}

function IconToggle({
  label,
  selected,
  disabled,
  onClick,
  children,
}: {
  label: string
  selected: boolean
  disabled: boolean
  onClick: () => void
  children: ReactNode
}) {
  return (
    <Tooltip
      title={
        label
      }
      arrow
    >
      <span>
        <ToggleButton
          value={
            label
          }
          selected={
            selected
          }
          disabled={
            disabled
          }
          aria-label={
            label
          }
          size="small"
          onClick={
            onClick
          }
          sx={{
            width:
              38,
            height:
              36,
            p:
              0,
            border:
              0,
            borderRadius:
              1,
            '&.Mui-selected': {
              bgcolor:
                'primary.main',
              color:
                'primary.contrastText',
              '&:hover': {
                bgcolor:
                  'primary.dark',
              },
            },
          }}
        >
          {children}
        </ToggleButton>
      </span>
    </Tooltip>
  )
}

function ToolbarIcon({
  label,
  disabled,
  active = false,
  onClick,
  children,
}: {
  label: string
  disabled: boolean
  active?: boolean
  onClick: (
    event:
      MouseEvent<HTMLElement>,
  ) => void
  children: ReactNode
}) {
  return (
    <Tooltip
      title={
        label
      }
      arrow
    >
      <span>
        <IconButton
          size="small"
          disabled={
            disabled
          }
          aria-label={
            label
          }
          aria-pressed={
            active
          }
          onClick={
            onClick
          }
          sx={{
            width:
              38,
            height:
              36,
            borderRadius:
              1,
            bgcolor:
              active
                ? 'primary.main'
                : 'transparent',
            color:
              active
                ? 'primary.contrastText'
                : 'text.primary',
            '&:hover': {
              bgcolor:
                active
                  ? 'primary.dark'
                  : 'action.hover',
            },
          }}
        >
          {children}
        </IconButton>
      </span>
    </Tooltip>
  )
}

export default function GovernedRichTextToolbar({
  editor,
  profile:
    profileId,
  disabled =
    false,
  imageEnabled =
    false,
  referenceEnabled =
    false,
  imageBusy =
    false,
  expanded =
    false,
  stickyTop =
    0,
  onRequestExternalLink,
  onRequestInternalLink,
  onRequestReference,
  onRequestImage,
  onToggleExpanded,
}: Props) {
  const profile =
    resolveGovernedRichTextToolbarProfile(
      profileId,
    )

  const [
    ,
    setRevision,
  ] =
    useState(
      0,
    )

  const [
    textColorAnchor,
    setTextColorAnchor,
  ] =
    useState<
      HTMLElement |
      null
    >(
      null,
    )

  const [
    highlightAnchor,
    setHighlightAnchor,
  ] =
    useState<
      HTMLElement |
      null
    >(
      null,
    )

  const [
    bulletAnchor,
    setBulletAnchor,
  ] =
    useState<
      HTMLElement |
      null
    >(
      null,
    )

  const [
    numberAnchor,
    setNumberAnchor,
  ] =
    useState<
      HTMLElement |
      null
    >(
      null,
    )

  const [
    tableAnchor,
    setTableAnchor,
  ] =
    useState<
      HTMLElement |
      null
    >(
      null,
    )

  const [
    tableHover,
    setTableHover,
  ] =
    useState({
      rows:
        3,
      cols:
        3,
    })

  const [
    moreAnchor,
    setMoreAnchor,
  ] =
    useState<
      HTMLElement |
      null
    >(
      null,
    )

  useEffect(
    () => {
      if (!editor) {
        return
      }

      const refresh =
        () =>
          setRevision(
            value =>
              value +
              1,
          )

      editor.on(
        'selectionUpdate',
        refresh,
      )

      editor.on(
        'transaction',
        refresh,
      )

      return () => {
        editor.off(
          'selectionUpdate',
          refresh,
        )

        editor.off(
          'transaction',
          refresh,
        )
      }
    },
    [
      editor,
    ],
  )

  const unavailable =
    disabled ||
    !editor

  function includes(
    command:
      GovernedRichTextCommandId,
  ) {
    return profile.commands.includes(
      command,
    )
  }

  const currentStyle:
    StyleValue =
      editor?.isActive(
        'blockquote',
      )
        ? 'blockquote'
        : editor?.isActive(
              'heading',
              {
                level:
                  1,
              },
            )
          ? 'heading1'
          : editor?.isActive(
                'heading',
                {
                  level:
                    2,
                },
              )
            ? 'heading2'
            : editor?.isActive(
                  'heading',
                  {
                    level:
                      3,
                  },
                )
              ? 'heading3'
              : editor
                    ?.getAttributes(
                      'paragraph',
                    )
                    .paragraphStyle ===
                  'emphasis'
                ? 'emphasis'
                : 'normal'

  const textStyle =
    editor?.getAttributes(
      'textStyle',
    ) ??
    {}

  const currentFontFamily =
    typeof textStyle
        .fontFamily ===
      'string'
      ? textStyle
          .fontFamily
      : 'default'

  const currentFontSize =
    typeof textStyle
        .fontSize ===
      'number'
      ? String(
          textStyle
            .fontSize,
        )
      : 'default'

  const currentTextColor =
    typeof textStyle
        .textColor ===
      'string'
      ? textStyle
          .textColor
      : 'default'

  const currentHighlight =
    editor?.isActive(
      'highlight',
    )
      ? (
          editor
            .getAttributes(
              'highlight',
            )
            .highlightColor ??
          'yellow'
        )
      : null

  const blockType =
    editor?.isActive(
      'heading',
    )
      ? 'heading'
      : 'paragraph'

  const currentIndent =
    normalizeGovernedIndentLevel(
      editor
        ?.getAttributes(
          blockType,
        )
        .indentLevel,
    )

  const tableActive =
    editor?.isActive(
      'table',
    ) ??
    false

  const text =
    editor?.getText() ??
    ''

  const wordCount =
    text.trim()
      ? text
          .trim()
          .split(
            /\s+/,
          )
          .length
      : 0

  const characterCount =
    text.length

  function applyStyle(
    value:
      StyleValue,
  ) {
    if (!editor) {
      return
    }

    const chain =
      editor
        .chain()
        .focus()

    switch (value) {
      case 'heading1':
        chain
          .setHeading({
            level:
              1,
          })
          .run()
        return

      case 'heading2':
        chain
          .setHeading({
            level:
              2,
          })
          .run()
        return

      case 'heading3':
        chain
          .setHeading({
            level:
              3,
          })
          .run()
        return

      case 'blockquote':
        if (
          !editor.isActive(
            'blockquote',
          )
        ) {
          chain
            .toggleBlockquote()
            .run()
        }
        return

      case 'emphasis':
        chain
          .setParagraph()
          .updateAttributes(
            'paragraph',
            {
              paragraphStyle:
                'emphasis',
            },
          )
          .run()
        return

      default:
        chain
          .setParagraph()
          .updateAttributes(
            'paragraph',
            {
              paragraphStyle:
                'normal',
            },
          )
          .run()
    }
  }

  function setTextStyleAttributes(
    patch:
      Partial<{
        fontFamily:
          string |
          null

        fontSize:
          number |
          null

        textColor:
          string |
          null
      }>,
  ) {
    if (!editor) {
      return
    }

    const current =
      editor.getAttributes(
        'textStyle',
      )

    const next = {
      fontFamily:
        current.fontFamily ??
        null,
      fontSize:
        current.fontSize ??
        null,
      textColor:
        current.textColor ??
        null,
      ...patch,
    }

    if (
      !next.fontFamily &&
      !next.fontSize &&
      !next.textColor
    ) {
      editor
        .chain()
        .focus()
        .unsetMark(
          'textStyle',
        )
        .run()

      return
    }

    editor
      .chain()
      .focus()
      .setMark(
        'textStyle',
        next,
      )
      .run()
  }

  function applyAlignment(
    alignment:
      | 'left'
      | 'center'
      | 'right'
      | 'justify',
  ) {
    if (!editor) {
      return
    }

    const type =
      editor.isActive(
        'heading',
      )
        ? 'heading'
        : 'paragraph'

    editor
      .chain()
      .focus()
      .updateAttributes(
        type,
        {
          textAlign:
            alignment,
        },
      )
      .run()
  }

  function increaseIndent() {
    if (!editor) {
      return
    }

    if (
      editor.isActive(
        'listItem',
      )
    ) {
      editor
        .chain()
        .focus()
        .sinkListItem(
          'listItem',
        )
        .run()

      return
    }

    editor
      .chain()
      .focus()
      .updateAttributes(
        blockType,
        {
          indentLevel:
            Math.min(
              maximumGovernedIndentLevel,
              currentIndent +
              1,
            ),
        },
      )
      .run()
  }

  function decreaseIndent() {
    if (!editor) {
      return
    }

    if (
      editor.isActive(
        'listItem',
      )
    ) {
      editor
        .chain()
        .focus()
        .liftListItem(
          'listItem',
        )
        .run()

      return
    }

    editor
      .chain()
      .focus()
      .updateAttributes(
        blockType,
        {
          indentLevel:
            Math.max(
              0,
              currentIndent -
              1,
            ),
        },
      )
      .run()
  }

  function toggleBulletList() {
    editor
      ?.chain()
      .focus()
      .toggleBulletList()
      .updateAttributes(
        'bulletList',
        {
          listStyleType:
            'disc',
        },
      )
      .run()
  }

  function setBulletStyle(
    style: string,
  ) {
    if (!editor) {
      return
    }

    if (
      !editor.isActive(
        'bulletList',
      )
    ) {
      editor
        .chain()
        .focus()
        .toggleBulletList()
        .updateAttributes(
          'bulletList',
          {
            listStyleType:
              style,
          },
        )
        .run()
    } else {
      editor
        .chain()
        .focus()
        .updateAttributes(
          'bulletList',
          {
            listStyleType:
              style,
          },
        )
        .run()
    }

    setBulletAnchor(
      null,
    )
  }

  function toggleOrderedList() {
    editor
      ?.chain()
      .focus()
      .toggleOrderedList()
      .updateAttributes(
        'orderedList',
        {
          listStyleType:
            'decimal',
        },
      )
      .run()
  }

  function setNumberStyle(
    style: string,
  ) {
    if (!editor) {
      return
    }

    if (
      !editor.isActive(
        'orderedList',
      )
    ) {
      editor
        .chain()
        .focus()
        .toggleOrderedList()
        .updateAttributes(
          'orderedList',
          {
            listStyleType:
              style,
          },
        )
        .run()
    } else {
      editor
        .chain()
        .focus()
        .updateAttributes(
          'orderedList',
          {
            listStyleType:
              style,
          },
        )
        .run()
    }

    setNumberAnchor(
      null,
    )
  }

  function clearInlineFormatting() {
    if (!editor) {
      return
    }

    editor
      .chain()
      .focus()
      .unsetMark(
        'bold',
      )
      .unsetMark(
        'italic',
      )
      .unsetMark(
        'underline',
      )
      .unsetMark(
        'strike',
      )
      .unsetMark(
        'textStyle',
      )
      .unsetMark(
        'highlight',
      )
      .run()
  }

  function insertTable(
    rows: number,
    cols: number,
  ) {
    editor
      ?.chain()
      .focus()
      .insertTable({
        rows,
        cols,
        withHeaderRow:
          true,
      })
      .run()

    setTableAnchor(
      null,
    )
  }

  const rowSx = {
    display:
      'flex',
    alignItems:
      'center',
    gap:
      0.25,
    minWidth:
      'max-content',
  } as const

  return (
    <>
      <Box
        role="toolbar"
        aria-label="Arty rich text formatting"
        sx={{
          position:
            'sticky',
          top:
            stickyTop,
          zIndex:
            20,
          bgcolor:
            'background.paper',
          borderTop:
            1,
          borderBottom:
            1,
          borderColor:
            'divider',
          boxShadow:
            '0 1px 4px rgba(15,23,42,.06)',
        }}
      >
        <Box
          sx={{
            px:
              1,
            py:
              0.65,
            overflowX:
              'auto',
          }}
        >
          <Box sx={rowSx}>
            {includes(
              'undo',
            ) && (
              <ToolbarIcon
                label="Undo (Ctrl+Z)"
                disabled={
                  unavailable ||
                  !editor
                    ?.can()
                    .undo()
                }
                onClick={() =>
                  void editor
                    ?.chain()
                    .focus()
                    .undo()
                    .run()
                }
              >
                <UndoRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {includes(
              'redo',
            ) && (
              <ToolbarIcon
                label="Redo (Ctrl+Y / Ctrl+Shift+Z)"
                disabled={
                  unavailable ||
                  !editor
                    ?.can()
                    .redo()
                }
                onClick={() =>
                  void editor
                    ?.chain()
                    .focus()
                    .redo()
                    .run()
                }
              >
                <RedoRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {(includes(
              'style',
            ) ||
              includes(
                'fontFamily',
              ) ||
              includes(
                'fontSize',
              )) && (
              <ToolbarDivider />
            )}

            {includes(
              'style',
            ) && (
              <FormControl
                size="small"
                disabled={
                  unavailable
                }
              >
                <Select
                  value={
                    currentStyle
                  }
                  aria-label="Text style"
                  onChange={
                    event =>
                      applyStyle(
                        event.target
                          .value as
                          StyleValue,
                      )
                  }
                  sx={{
                    minWidth:
                      142,
                    height:
                      36,
                    fontSize:
                      '0.83rem',
                  }}
                >
                  <MenuItem value="normal">
                    Normal
                  </MenuItem>

                  <MenuItem value="emphasis">
                    Emphasis
                  </MenuItem>

                  <MenuItem value="heading1">
                    Heading 1
                  </MenuItem>

                  <MenuItem value="heading2">
                    Heading 2
                  </MenuItem>

                  <MenuItem value="heading3">
                    Heading 3
                  </MenuItem>

                  <MenuItem value="blockquote">
                    Block Quote
                  </MenuItem>
                </Select>
              </FormControl>
            )}

            {includes(
              'fontFamily',
            ) && (
              <FormControl
                size="small"
                disabled={
                  unavailable
                }
              >
                <Select
                  value={
                    currentFontFamily
                  }
                  aria-label="Font family"
                  onChange={
                    event =>
                      setTextStyleAttributes({
                        fontFamily:
                          event.target
                              .value ===
                            'default'
                            ? null
                            : event.target
                                .value,
                      })
                  }
                  sx={{
                    minWidth:
                      132,
                    height:
                      36,
                    fontSize:
                      '0.83rem',
                  }}
                >
                  {governedFontFamilies.map(
                    option => (
                      <MenuItem
                        key={
                          option.id
                        }
                        value={
                          option.id
                        }
                      >
                        {option.label}
                      </MenuItem>
                    ),
                  )}
                </Select>
              </FormControl>
            )}

            {includes(
              'fontSize',
            ) && (
              <FormControl
                size="small"
                disabled={
                  unavailable
                }
              >
                <Select
                  value={
                    currentFontSize
                  }
                  aria-label="Font size"
                  onChange={
                    event =>
                      setTextStyleAttributes({
                        fontSize:
                          event.target
                              .value ===
                            'default'
                            ? null
                            : Number(
                                event.target
                                  .value,
                              ),
                      })
                  }
                  sx={{
                    minWidth:
                      82,
                    height:
                      36,
                    fontSize:
                      '0.83rem',
                  }}
                >
                  <MenuItem value="default">
                    Default
                  </MenuItem>

                  {governedFontSizes.map(
                    size => (
                      <MenuItem
                        key={
                          size
                        }
                        value={
                          String(
                            size,
                          )
                        }
                      >
                        {size}
                      </MenuItem>
                    ),
                  )}
                </Select>
              </FormControl>
            )}

            <ToolbarDivider />

            {includes(
              'bold',
            ) && (
              <IconToggle
                label="Bold (Ctrl+B)"
                selected={
                  editor?.isActive(
                    'bold',
                  ) ??
                  false
                }
                disabled={
                  unavailable
                }
                onClick={() =>
                  void editor
                    ?.chain()
                    .focus()
                    .toggleBold()
                    .run()
                }
              >
                <FormatBoldRoundedIcon
                  fontSize="small"
                />
              </IconToggle>
            )}

            {includes(
              'italic',
            ) && (
              <IconToggle
                label="Italic (Ctrl+I)"
                selected={
                  editor?.isActive(
                    'italic',
                  ) ??
                  false
                }
                disabled={
                  unavailable
                }
                onClick={() =>
                  void editor
                    ?.chain()
                    .focus()
                    .toggleItalic()
                    .run()
                }
              >
                <FormatItalicRoundedIcon
                  fontSize="small"
                />
              </IconToggle>
            )}

            {includes(
              'underline',
            ) && (
              <IconToggle
                label="Underline (Ctrl+U)"
                selected={
                  editor?.isActive(
                    'underline',
                  ) ??
                  false
                }
                disabled={
                  unavailable
                }
                onClick={() =>
                  void editor
                    ?.chain()
                    .focus()
                    .toggleUnderline()
                    .run()
                }
              >
                <FormatUnderlinedRoundedIcon
                  fontSize="small"
                />
              </IconToggle>
            )}

            {includes(
              'strike',
            ) && (
              <IconToggle
                label="Strikethrough"
                selected={
                  editor?.isActive(
                    'strike',
                  ) ??
                  false
                }
                disabled={
                  unavailable
                }
                onClick={() =>
                  void editor
                    ?.chain()
                    .focus()
                    .toggleStrike()
                    .run()
                }
              >
                <StrikethroughSRoundedIcon
                  fontSize="small"
                />
              </IconToggle>
            )}

            {(includes(
              'textColor',
            ) ||
              includes(
                'highlight',
              )) && (
              <ToolbarDivider />
            )}

            {includes(
              'textColor',
            ) && (
              <ToolbarIcon
                label="Text color"
                disabled={
                  unavailable
                }
                active={
                  currentTextColor !==
                  'default'
                }
                onClick={
                  event =>
                    setTextColorAnchor(
                      event.currentTarget,
                    )
                }
              >
                <FormatColorTextRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {includes(
              'highlight',
            ) && (
              <ToolbarIcon
                label="Highlight color"
                disabled={
                  unavailable
                }
                active={
                  Boolean(
                    currentHighlight,
                  )
                }
                onClick={
                  event =>
                    setHighlightAnchor(
                      event.currentTarget,
                    )
                }
              >
                <BorderColorRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {includes(
              'alignment',
            ) && (
              <>
                <ToolbarDivider />

                <IconToggle
                  label="Align left"
                  selected={
                    (
                      editor
                        ?.getAttributes(
                          blockType,
                        )
                        .textAlign ??
                      'left'
                    ) ===
                    'left'
                  }
                  disabled={
                    unavailable
                  }
                  onClick={() =>
                    applyAlignment(
                      'left',
                    )
                  }
                >
                  <FormatAlignLeftRoundedIcon
                    fontSize="small"
                  />
                </IconToggle>

                <IconToggle
                  label="Align center"
                  selected={
                    editor
                      ?.getAttributes(
                        blockType,
                      )
                      .textAlign ===
                    'center'
                  }
                  disabled={
                    unavailable
                  }
                  onClick={() =>
                    applyAlignment(
                      'center',
                    )
                  }
                >
                  <FormatAlignCenterRoundedIcon
                    fontSize="small"
                  />
                </IconToggle>

                <IconToggle
                  label="Align right"
                  selected={
                    editor
                      ?.getAttributes(
                        blockType,
                      )
                      .textAlign ===
                    'right'
                  }
                  disabled={
                    unavailable
                  }
                  onClick={() =>
                    applyAlignment(
                      'right',
                    )
                  }
                >
                  <FormatAlignRightRoundedIcon
                    fontSize="small"
                  />
                </IconToggle>

                <IconToggle
                  label="Justify"
                  selected={
                    editor
                      ?.getAttributes(
                        blockType,
                      )
                      .textAlign ===
                    'justify'
                  }
                  disabled={
                    unavailable
                  }
                  onClick={() =>
                    applyAlignment(
                      'justify',
                    )
                  }
                >
                  <FormatAlignJustifyRoundedIcon
                    fontSize="small"
                  />
                </IconToggle>
              </>
            )}

            {(includes(
              'bulletList',
            ) ||
              includes(
                'orderedList',
              )) && (
              <ToolbarDivider />
            )}

            {includes(
              'bulletList',
            ) && (
              <Stack
                direction="row"
                spacing={0}
              >
                <IconToggle
                  label="Bulleted list"
                  selected={
                    editor?.isActive(
                      'bulletList',
                    ) ??
                    false
                  }
                  disabled={
                    unavailable
                  }
                  onClick={
                    toggleBulletList
                  }
                >
                  <FormatListBulletedRoundedIcon
                    fontSize="small"
                  />
                </IconToggle>

                <ToolbarIcon
                  label="Bullet styles"
                  disabled={
                    unavailable
                  }
                  onClick={
                    event =>
                      setBulletAnchor(
                        event.currentTarget,
                      )
                  }
                >
                  <ArrowDropDownRoundedIcon
                    fontSize="small"
                  />
                </ToolbarIcon>
              </Stack>
            )}

            {includes(
              'orderedList',
            ) && (
              <Stack
                direction="row"
                spacing={0}
              >
                <IconToggle
                  label="Numbered list"
                  selected={
                    editor?.isActive(
                      'orderedList',
                    ) ??
                    false
                  }
                  disabled={
                    unavailable
                  }
                  onClick={
                    toggleOrderedList
                  }
                >
                  <FormatListNumberedRoundedIcon
                    fontSize="small"
                  />
                </IconToggle>

                <ToolbarIcon
                  label="Numbering styles"
                  disabled={
                    unavailable
                  }
                  onClick={
                    event =>
                      setNumberAnchor(
                        event.currentTarget,
                      )
                  }
                >
                  <ArrowDropDownRoundedIcon
                    fontSize="small"
                  />
                </ToolbarIcon>
              </Stack>
            )}

            {includes(
              'indent',
            ) && (
              <>
                <ToolbarDivider />

                <ToolbarIcon
                  label="Decrease indent"
                  disabled={
                    unavailable ||
                    (
                      !editor?.isActive(
                        'listItem',
                      ) &&
                      currentIndent <=
                        0
                    )
                  }
                  onClick={
                    decreaseIndent
                  }
                >
                  <FormatIndentDecreaseRoundedIcon
                    fontSize="small"
                  />
                </ToolbarIcon>

                <ToolbarIcon
                  label="Increase indent"
                  disabled={
                    unavailable ||
                    (
                      !editor?.isActive(
                        'listItem',
                      ) &&
                      currentIndent >=
                        maximumGovernedIndentLevel
                    )
                  }
                  onClick={
                    increaseIndent
                  }
                >
                  <FormatIndentIncreaseRoundedIcon
                    fontSize="small"
                  />
                </ToolbarIcon>
              </>
            )}
          </Box>
        </Box>

        <Divider />

        <Box
          sx={{
            px:
              1,
            py:
              0.65,
            overflowX:
              'auto',
          }}
        >
          <Box sx={rowSx}>
            {includes(
              'blockquote',
            ) && (
              <IconToggle
                label="Block quote"
                selected={
                  editor?.isActive(
                    'blockquote',
                  ) ??
                  false
                }
                disabled={
                  unavailable
                }
                onClick={() =>
                  void editor
                    ?.chain()
                    .focus()
                    .toggleBlockquote()
                    .run()
                }
              >
                <FormatQuoteRoundedIcon
                  fontSize="small"
                />
              </IconToggle>
            )}

            {includes(
              'table',
            ) && (
              <ToolbarIcon
                label="Insert table"
                disabled={
                  unavailable
                }
                active={
                  tableActive
                }
                onClick={
                  event =>
                    setTableAnchor(
                      event.currentTarget,
                    )
                }
              >
                <TableChartRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {includes(
              'horizontalRule',
            ) && (
              <ToolbarIcon
                label="Horizontal rule"
                disabled={
                  unavailable
                }
                onClick={() =>
                  void editor
                    ?.chain()
                    .focus()
                    .setHorizontalRule()
                    .run()
                }
              >
                <HorizontalRuleRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {includes(
              'externalLink',
            ) && (
              <>
                <ToolbarDivider />

                <ToolbarIcon
                  label="Insert or edit external link"
                  disabled={
                    unavailable ||
                    !onRequestExternalLink
                  }
                  active={
                    editor?.isActive(
                      'link',
                    ) ??
                    false
                  }
                  onClick={() =>
                    onRequestExternalLink?.()
                  }
                >
                  <LinkRoundedIcon
                    fontSize="small"
                  />
                </ToolbarIcon>
              </>
            )}

            {includes(
              'internalArtyLink',
            ) &&
              referenceEnabled && (
              <ToolbarIcon
                label="Link to Arty Object"
                disabled={
                  unavailable ||
                  !onRequestInternalLink
                }
                onClick={() =>
                  onRequestInternalLink?.()
                }
              >
                <AccountTreeRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {includes(
              'artyReference',
            ) &&
              referenceEnabled && (
              <ToolbarIcon
                label="@ Reference"
                disabled={
                  unavailable ||
                  !onRequestReference
                }
                onClick={() =>
                  onRequestReference?.()
                }
              >
                <AlternateEmailRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}
            {includes(
              'image',
            ) &&
              imageEnabled && (
              <ToolbarIcon
                label="Insert governed image"
                disabled={
                  unavailable ||
                  imageBusy ||
                  !onRequestImage
                }
                onClick={() =>
                  onRequestImage?.()
                }
              >
                <ImageRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {includes(
              'clearFormatting',
            ) && (
              <>
                <ToolbarDivider />

                <ToolbarIcon
                  label="Clear text formatting"
                  disabled={
                    unavailable
                  }
                  onClick={
                    clearInlineFormatting
                  }
                >
                  <FormatClearRoundedIcon
                    fontSize="small"
                  />
                </ToolbarIcon>
              </>
            )}

            {includes(
              'expand',
            ) &&
              onToggleExpanded && (
              <>
                <ToolbarDivider />

                <ToolbarIcon
                  label={
                    expanded
                      ? 'Exit expanded editor'
                      : 'Expand editor'
                  }
                  disabled={
                    false
                  }
                  active={
                    expanded
                  }
                  onClick={
                    onToggleExpanded
                  }
                >
                  {expanded
                    ? (
                        <CloseFullscreenRoundedIcon
                          fontSize="small"
                        />
                      )
                    : (
                        <OpenInFullRoundedIcon
                          fontSize="small"
                        />
                      )}
                </ToolbarIcon>
              </>
            )}

            {includes(
              'wordCount',
            ) && (
              <ToolbarIcon
                label="More"
                disabled={
                  false
                }
                onClick={
                  event =>
                    setMoreAnchor(
                      event.currentTarget,
                    )
                }
              >
                <MoreHorizRoundedIcon
                  fontSize="small"
                />
              </ToolbarIcon>
            )}

            {tableActive && (
              <>
                <ToolbarDivider />

                <Typography
                  variant="caption"
                  sx={{
                    px:
                      0.5,
                    fontWeight:
                      800,
                  }}
                >
                  Table
                </Typography>

                <Button
                  size="small"
                  onClick={() =>
                    void editor
                      ?.chain()
                      .focus()
                      .addRowBefore()
                      .run()
                  }
                >
                  Row Above
                </Button>

                <Button
                  size="small"
                  onClick={() =>
                    void editor
                      ?.chain()
                      .focus()
                      .addRowAfter()
                      .run()
                  }
                >
                  Row Below
                </Button>

                <Button
                  size="small"
                  onClick={() =>
                    void editor
                      ?.chain()
                      .focus()
                      .addColumnBefore()
                      .run()
                  }
                >
                  Column Left
                </Button>

                <Button
                  size="small"
                  onClick={() =>
                    void editor
                      ?.chain()
                      .focus()
                      .addColumnAfter()
                      .run()
                  }
                >
                  Column Right
                </Button>

                <Button
                  size="small"
                  disabled={
                    !editor
                      ?.can()
                      .mergeCells()
                  }
                  onClick={() =>
                    void editor
                      ?.chain()
                      .focus()
                      .mergeCells()
                      .run()
                  }
                >
                  Merge
                </Button>

                <Button
                  size="small"
                  disabled={
                    !editor
                      ?.can()
                      .splitCell()
                  }
                  onClick={() =>
                    void editor
                      ?.chain()
                      .focus()
                      .splitCell()
                      .run()
                  }
                >
                  Split
                </Button>

                <Tooltip title="Delete table">
                  <IconButton
                    size="small"
                    color="error"
                    aria-label="Delete table"
                    onClick={() =>
                      void editor
                        ?.chain()
                        .focus()
                        .deleteTable()
                        .run()
                    }
                  >
                    <DeleteOutlineRoundedIcon
                      fontSize="small"
                    />
                  </IconButton>
                </Tooltip>
              </>
            )}
          </Box>
        </Box>
      </Box>

      <Menu
        anchorEl={
          textColorAnchor
        }
        open={
          Boolean(
            textColorAnchor,
          )
        }
        onClose={() =>
          setTextColorAnchor(
            null,
          )
        }
      >
        {governedTextColors.map(
          option => (
            <MenuItem
              key={
                option.id
              }
              selected={
                currentTextColor ===
                option.id
              }
              onClick={() => {
                setTextStyleAttributes({
                  textColor:
                    option.id ===
                      'default'
                      ? null
                      : option.id,
                })

                setTextColorAnchor(
                  null,
                )
              }}
            >
              <Box
                sx={{
                  width:
                    14,
                  height:
                    14,
                  borderRadius:
                    '50%',
                  border:
                    1,
                  borderColor:
                    'divider',
                  mr:
                    1.25,
                  bgcolor:
                    option.id ===
                      'default'
                      ? 'transparent'
                      : option.id ===
                          'red'
                        ? 'error.main'
                        : option.id ===
                            'orange'
                          ? 'warning.main'
                          : option.id ===
                              'green'
                            ? 'success.main'
                            : option.id ===
                                'blue'
                              ? 'primary.main'
                              : option.id ===
                                  'purple'
                                ? '#7c3aed'
                                : option.id ===
                                    'yellow'
                                  ? '#facc15'
                                  : option.id ===
                                      'gray'
                                    ? 'text.secondary'
                                    : 'text.primary',
                }}
              />

              {option.label}
            </MenuItem>
          ),
        )}
      </Menu>

      <Menu
        anchorEl={
          highlightAnchor
        }
        open={
          Boolean(
            highlightAnchor,
          )
        }
        onClose={() =>
          setHighlightAnchor(
            null,
          )
        }
      >
        <MenuItem
          selected={
            !currentHighlight
          }
          onClick={() => {
            editor
              ?.chain()
              .focus()
              .unsetMark(
                'highlight',
              )
              .run()

            setHighlightAnchor(
              null,
            )
          }}
        >
          No Highlight
        </MenuItem>

        {governedHighlightColors.map(
          option => (
            <MenuItem
              key={
                option.id
              }
              selected={
                currentHighlight ===
                option.id
              }
              onClick={() => {
                editor
                  ?.chain()
                  .focus()
                  .setMark(
                    'highlight',
                    {
                      highlightColor:
                        option.id,
                    },
                  )
                  .run()

                setHighlightAnchor(
                  null,
                )
              }}
            >
              <Box
                sx={{
                  width:
                    22,
                  height:
                    12,
                  borderRadius:
                    0.5,
                  border:
                    1,
                  borderColor:
                    'divider',
                  mr:
                    1.25,
                  bgcolor:
                    option.id ===
                      'yellow'
                      ? '#fef08a'
                      : option.id ===
                          'green'
                        ? '#bbf7d0'
                        : option.id ===
                            'blue'
                          ? '#bfdbfe'
                          : option.id ===
                              'pink'
                            ? '#fbcfe8'
                            : option.id ===
                                'orange'
                              ? '#fed7aa'
                              : '#d1d5db',
                }}
              />

              {option.label}
            </MenuItem>
          ),
        )}
      </Menu>

      <Menu
        anchorEl={
          bulletAnchor
        }
        open={
          Boolean(
            bulletAnchor,
          )
        }
        onClose={() =>
          setBulletAnchor(
            null,
          )
        }
      >
        {governedBulletStyles.map(
          option => (
            <MenuItem
              key={
                option.id
              }
              onClick={() =>
                setBulletStyle(
                  option.id,
                )
              }
            >
              <Typography
                sx={{
                  width:
                    32,
                  fontSize:
                    '1.15rem',
                }}
              >
                {option.symbol}
              </Typography>

              {option.label}
            </MenuItem>
          ),
        )}
      </Menu>

      <Menu
        anchorEl={
          numberAnchor
        }
        open={
          Boolean(
            numberAnchor,
          )
        }
        onClose={() =>
          setNumberAnchor(
            null,
          )
        }
      >
        {governedNumberStyles.map(
          option => (
            <MenuItem
              key={
                option.id
              }
              onClick={() =>
                setNumberStyle(
                  option.id,
                )
              }
            >
              {option.label}
            </MenuItem>
          ),
        )}
      </Menu>

      <Menu
        anchorEl={
          tableAnchor
        }
        open={
          Boolean(
            tableAnchor,
          )
        }
        onClose={() =>
          setTableAnchor(
            null,
          )
        }
      >
        <Box
          sx={{
            px:
              1.5,
            pt:
              1,
            pb:
              0.75,
          }}
        >
          <Typography
            variant="caption"
            sx={{
              display:
                'block',
              mb:
                0.75,
              fontWeight:
                800,
            }}
          >
            {
              `${tableHover.rows} × ${tableHover.cols}`
            }
          </Typography>

          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns:
                'repeat(10, 20px)',
              gap:
                0.35,
            }}
          >
            {Array.from({
              length:
                100,
            }).map(
              (
                _,
                index,
              ) => {
                const row =
                  Math.floor(
                    index /
                    10,
                  ) +
                  1

                const col =
                  (
                    index %
                    10
                  ) +
                  1

                const selected =
                  row <=
                    tableHover.rows &&
                  col <=
                    tableHover.cols

                return (
                  <Box
                    key={
                      `${row}-${col}`
                    }
                    component="button"
                    type="button"
                    aria-label={
                      `Insert ${row} by ${col} table`
                    }
                    onMouseEnter={() =>
                      setTableHover({
                        rows:
                          row,
                        cols:
                          col,
                      })
                    }
                    onFocus={() =>
                      setTableHover({
                        rows:
                          row,
                        cols:
                          col,
                      })
                    }
                    onClick={() =>
                      insertTable(
                        row,
                        col,
                      )
                    }
                    sx={{
                      width:
                        20,
                      height:
                        20,
                      p:
                        0,
                      border:
                        '1px solid',
                      borderColor:
                        selected
                          ? 'primary.main'
                          : 'divider',
                      bgcolor:
                        selected
                          ? 'primary.50'
                          : 'background.paper',
                      cursor:
                        'pointer',
                    }}
                  />
                )
              },
            )}
          </Box>
        </Box>
      </Menu>

      <Menu
        anchorEl={
          moreAnchor
        }
        open={
          Boolean(
            moreAnchor,
          )
        }
        onClose={() =>
          setMoreAnchor(
            null,
          )
        }
      >
        <MenuItem
          disabled
        >
          {
            `Words: ${wordCount}`
          }
        </MenuItem>

        <MenuItem
          disabled
        >
          {
            `Characters: ${characterCount}`
          }
        </MenuItem>
      </Menu>
    </>
  )
}
