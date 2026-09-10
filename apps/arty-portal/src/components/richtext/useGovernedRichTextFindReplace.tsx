import type {
  Editor,
} from '@tiptap/core'

import {
  useEffect,
  useState,
} from 'react'

import GovernedRichTextFindReplacePanel
  from './GovernedRichTextFindReplacePanel'

import {
  getGovernedRichTextFindReplaceState,
  maximumGovernedRichTextFindQueryLength,
  maximumGovernedRichTextReplacementLength,
  selectGovernedRichTextFindReplaceMatch,
  updateGovernedRichTextFindReplaceState,
} from './GovernedRichTextFindReplaceExtension'

type Options = {
  editor:
    Editor |
    null

  disabled: boolean

  open: boolean

  onOpenChange: (
    open: boolean,
  ) => void
}

function selectCurrentMatch(
  editor: Editor,
) {
  const state =
    getGovernedRichTextFindReplaceState(
      editor,
    )

  if (
    !state ||
    state.currentIndex <
      0
  ) {
    return
  }

  const match =
    state.matches[
      state.currentIndex
    ]

  if (!match) {
    return
  }

  selectGovernedRichTextFindReplaceMatch(
    editor,
    match,
  )
}

export default function useGovernedRichTextFindReplace({
  editor,
  disabled,
  open,
  onOpenChange,
}: Options) {
  const [
    query,
    setQuery,
  ] =
    useState(
      '',
    )

  const [
    replacement,
    setReplacement,
  ] =
    useState(
      '',
    )

  const [
    matchCase,
    setMatchCase,
  ] =
    useState(
      false,
    )

  const [
    ,
    setRevision,
  ] =
    useState(
      0,
    )

  useEffect(
    () => {
      if (!editor) {
        return
      }

      const refresh =
        () =>
          setRevision(
            current =>
              current +
              1,
          )

      editor.on(
        'transaction',
        refresh,
      )

      return () => {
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

  useEffect(
    () => {
      if (!editor) {
        return
      }

      updateGovernedRichTextFindReplaceState(
        editor,
        {
          query:
            open
              ? query
              : '',

          matchCase,

          currentIndex:
            0,
        },
      )
    },
    [
      editor,
      matchCase,
      open,
      query,
    ],
  )

  function requestOpen() {
    if (!editor) {
      return
    }

    onOpenChange(
      true,
    )
  }

  function close() {
    if (editor) {
      updateGovernedRichTextFindReplaceState(
        editor,
        {
          query:
            '',

          currentIndex:
            -1,
        },
      )
    }

    onOpenChange(
      false,
    )
  }

  function navigate(
    delta: number,
  ) {
    if (!editor) {
      return
    }

    const current =
      getGovernedRichTextFindReplaceState(
        editor,
      )

    if (
      !current ||
      current.matches.length ===
        0
    ) {
      return
    }

    const baseIndex =
      current.currentIndex >=
        0
        ? current.currentIndex
        : 0

    updateGovernedRichTextFindReplaceState(
      editor,
      {
        currentIndex:
          baseIndex +
          delta,
      },
    )

    selectCurrentMatch(
      editor,
    )
  }

  function replaceCurrent() {
    if (
      !editor ||
      disabled ||
      !editor.isEditable
    ) {
      return
    }

    const current =
      getGovernedRichTextFindReplaceState(
        editor,
      )

    if (
      !current ||
      current.currentIndex <
        0
    ) {
      return
    }

    const currentMatch =
      current.matches[
        current.currentIndex
      ]

    if (!currentMatch) {
      return
    }

    editor.view.dispatch(
      editor.state.tr.insertText(
        replacement,
        currentMatch.from,
        currentMatch.to,
      ),
    )

    const afterReplacement =
      getGovernedRichTextFindReplaceState(
        editor,
      )

    if (
      !afterReplacement ||
      afterReplacement.matches.length ===
        0
    ) {
      return
    }

    const replacementEnd =
      currentMatch.from +
      replacement.length

    const followingIndex =
      afterReplacement.matches.findIndex(
        match =>
          match.from >=
          replacementEnd,
      )

    updateGovernedRichTextFindReplaceState(
      editor,
      {
        currentIndex:
          followingIndex >=
            0
            ? followingIndex
            : 0,
      },
    )

    selectCurrentMatch(
      editor,
    )
  }

  function replaceAll() {
    if (
      !editor ||
      disabled ||
      !editor.isEditable
    ) {
      return
    }

    const current =
      getGovernedRichTextFindReplaceState(
        editor,
      )

    if (
      !current ||
      current.matches.length ===
        0
    ) {
      return
    }

    /*
     * Replace from the end toward the beginning so every match uses
     * the original document positions. One transaction means one
     * governed editor update and one undo-history boundary.
     */
    let transaction =
      editor.state.tr

    for (
      let index =
        current.matches.length -
        1;
      index >=
        0;
      index--
    ) {
      const match =
        current.matches[
          index
        ]

      transaction =
        transaction.insertText(
          replacement,
          match.from,
          match.to,
        )
    }

    editor.view.dispatch(
      transaction,
    )

    const afterReplacement =
      getGovernedRichTextFindReplaceState(
        editor,
      )

    if (
      afterReplacement &&
      afterReplacement.matches.length >
        0
    ) {
      updateGovernedRichTextFindReplaceState(
        editor,
        {
          currentIndex:
            0,
        },
      )

      selectCurrentMatch(
        editor,
      )
    }
  }

  const state =
    editor
      ? getGovernedRichTextFindReplaceState(
          editor,
        )
      : null

  const matchCount =
    state?.matches.length ??
    0

  const currentIndex =
    state?.currentIndex ??
    -1

  const canReplace =
    Boolean(
      editor &&
      editor.isEditable &&
      !disabled,
    )

  const surface =
    (
      <GovernedRichTextFindReplacePanel
        open={
          open
        }
        query={
          query
        }
        replacement={
          replacement
        }
        matchCase={
          matchCase
        }
        matchCount={
          matchCount
        }
        currentIndex={
          currentIndex
        }
        canReplace={
          canReplace
        }
        maximumQueryLength={
          maximumGovernedRichTextFindQueryLength
        }
        maximumReplacementLength={
          maximumGovernedRichTextReplacementLength
        }
        onQueryChange={
          setQuery
        }
        onReplacementChange={
          setReplacement
        }
        onMatchCaseChange={
          setMatchCase
        }
        onPrevious={() =>
          navigate(
            -1,
          )
        }
        onNext={() =>
          navigate(
            1,
          )
        }
        onReplace={
          replaceCurrent
        }
        onReplaceAll={
          replaceAll
        }
        onClose={
          close
        }
      />
    )

  return {
    enabled:
      Boolean(
        editor,
      ),

    open,

    onRequestOpen:
      requestOpen,

    surface,
  }
}
