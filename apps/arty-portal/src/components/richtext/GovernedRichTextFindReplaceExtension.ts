import {
  Extension,
} from '@tiptap/core'

import type {
  Editor,
} from '@tiptap/core'

import type {
  Node as ProseMirrorNode,
} from '@tiptap/pm/model'

import {
  Plugin,
  PluginKey,
} from '@tiptap/pm/state'

import {
  Decoration,
  DecorationSet,
} from '@tiptap/pm/view'

export const maximumGovernedRichTextFindQueryLength =
  500

export const maximumGovernedRichTextReplacementLength =
  12000

export type GovernedRichTextFindReplaceMatch = {
  from: number
  to: number
}

export type GovernedRichTextFindReplaceState = {
  query: string
  matchCase: boolean
  currentIndex: number
  matches:
    readonly GovernedRichTextFindReplaceMatch[]
  decorations:
    DecorationSet
}

type GovernedRichTextFindReplaceMeta = {
  query?: string
  matchCase?: boolean
  currentIndex?: number
}

type GovernedRichTextFindReplaceExtensionOptions = {
  enabled: boolean
  onRequestOpen: () => void
}

export const governedRichTextFindReplacePluginKey =
  new PluginKey<
    GovernedRichTextFindReplaceState
  >(
    'governedRichTextFindReplace',
  )

function escapeRegExp(
  value: string,
) {
  return value.replace(
    /[.*+?^${}()|[\]\\]/g,
    '\\$&',
  )
}

function normalizeCurrentIndex(
  requestedIndex: number,
  matchCount: number,
) {
  if (
    matchCount ===
    0
  ) {
    return -1
  }

  const normalized =
    requestedIndex %
    matchCount

  return normalized >=
    0
    ? normalized
    : normalized +
        matchCount
}

export function findGovernedRichTextMatches(
  doc:
    ProseMirrorNode,
  query: string,
  matchCase: boolean,
) {
  if (!query) {
    return []
  }

  const matches:
    GovernedRichTextFindReplaceMatch[] =
      []

  const expression =
    new RegExp(
      escapeRegExp(
        query,
      ),
      matchCase
        ? 'g'
        : 'gi',
    )

  doc.descendants(
    (
      node,
      position,
    ) => {
      if (
        !node.isTextblock
      ) {
        return true
      }

      /*
       * Search one text block at a time so a match never crosses
       * paragraph/table/list boundaries. Inline leaf nodes receive
       * a one-character sentinel, preserving ProseMirror offsets
       * while preventing a literal search from crossing an image,
       * attachment, hard break or other non-text inline atom.
       */
      const text =
        node.textBetween(
          0,
          node.content.size,
          '\u0000',
          '\uFFFC',
        )

      expression.lastIndex =
        0

      let match:
        RegExpExecArray |
        null

      while (
        (
          match =
            expression.exec(
              text,
            )
        ) !==
        null
      ) {
        if (
          match[0].length ===
          0
        ) {
          expression.lastIndex++

          continue
        }

        matches.push({
          from:
            position +
            1 +
            match.index,

          to:
            position +
            1 +
            match.index +
            match[0].length,
        })
      }

      return false
    },
  )

  return matches
}

function createDecorations(
  doc:
    ProseMirrorNode,
  matches:
    readonly GovernedRichTextFindReplaceMatch[],
  currentIndex: number,
) {
  if (
    matches.length ===
    0
  ) {
    return DecorationSet.empty
  }

  return DecorationSet.create(
    doc,
    matches.map(
      (
        match,
        index,
      ) =>
        Decoration.inline(
          match.from,
          match.to,
          {
            class:
              index ===
              currentIndex
                ? 'arty-governed-find-match arty-governed-find-current'
                : 'arty-governed-find-match',

            'data-arty-find-match':
              'true',

            ...(
              index ===
              currentIndex
                ? {
                    'data-arty-find-current':
                      'true',
                  }
                : {}
            ),
          },
        ),
    ),
  )
}

function buildFindReplaceState(
  doc:
    ProseMirrorNode,
  query: string,
  matchCase: boolean,
  requestedCurrentIndex: number,
):
  GovernedRichTextFindReplaceState {
  const matches =
    findGovernedRichTextMatches(
      doc,
      query,
      matchCase,
    )

  const currentIndex =
    normalizeCurrentIndex(
      requestedCurrentIndex,
      matches.length,
    )

  return {
    query,
    matchCase,
    currentIndex,
    matches,
    decorations:
      createDecorations(
        doc,
        matches,
        currentIndex,
      ),
  }
}

const GovernedRichTextFindReplaceExtension =
  Extension.create<
    GovernedRichTextFindReplaceExtensionOptions
  >({
    name:
      'governedRichTextFindReplace',

    addOptions() {
      return {
        enabled:
          true,

        onRequestOpen:
          () => undefined,
      }
    },

    addKeyboardShortcuts() {
      return {
        'Mod-f':
          () => {
            if (
              !this.options
                .enabled
            ) {
              return false
            }

            this.options
              .onRequestOpen()

            return true
          },
      }
    },

    addProseMirrorPlugins() {
      return [
        new Plugin<
          GovernedRichTextFindReplaceState
        >({
          key:
            governedRichTextFindReplacePluginKey,

          state: {
            init:
              (
                _configuration,
                state,
              ) =>
                buildFindReplaceState(
                  state.doc,
                  '',
                  false,
                  -1,
                ),

            apply:
              (
                transaction,
                previous,
                _oldState,
                newState,
              ) => {
                const meta =
                  transaction.getMeta(
                    governedRichTextFindReplacePluginKey,
                  ) as
                    | GovernedRichTextFindReplaceMeta
                    | undefined

                if (
                  !transaction.docChanged &&
                  !meta
                ) {
                  return previous
                }

                const query =
                  meta?.query !==
                  undefined
                    ? meta.query
                    : previous.query

                const matchCase =
                  meta?.matchCase !==
                  undefined
                    ? meta.matchCase
                    : previous.matchCase

                const requestedCurrentIndex =
                  meta?.currentIndex !==
                  undefined
                    ? meta.currentIndex
                    : previous.currentIndex

                return buildFindReplaceState(
                  newState.doc,
                  query,
                  matchCase,
                  requestedCurrentIndex,
                )
              },
          },

          props: {
            decorations:
              state =>
                governedRichTextFindReplacePluginKey
                  .getState(
                    state,
                  )
                  ?.decorations ??
                null,
          },
        }),
      ]
    },
  })

export function createGovernedRichTextFindReplaceExtension(
  options:
    GovernedRichTextFindReplaceExtensionOptions,
) {
  return GovernedRichTextFindReplaceExtension.configure(
    options,
  )
}

export function getGovernedRichTextFindReplaceState(
  editor: Editor,
) {
  return governedRichTextFindReplacePluginKey
    .getState(
      editor.state,
    ) ??
    null
}

export function updateGovernedRichTextFindReplaceState(
  editor: Editor,
  update:
    GovernedRichTextFindReplaceMeta,
) {
  editor.view.dispatch(
    editor.state.tr.setMeta(
      governedRichTextFindReplacePluginKey,
      update,
    ),
  )

  return getGovernedRichTextFindReplaceState(
    editor,
  )
}

export function selectGovernedRichTextFindReplaceMatch(
  editor: Editor,
  match:
    GovernedRichTextFindReplaceMatch,
) {
  return editor
    .chain()
    .setTextSelection({
      from:
        match.from,

      to:
        match.to,
    })
    .scrollIntoView()
    .run()
}
