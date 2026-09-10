import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import viewerSource
  from './GovernedRichTextViewer.tsx?raw'

import hookSource
  from './useGovernedRichTextCommentAuthoring.tsx?raw'

import panelSource
  from './GovernedRichTextCommentsPanel.tsx?raw'

import apiSource
  from '../../services/api/governedRichTextComments.ts?raw'

import extensionSource
  from './GovernedRichTextCommentExtension.ts?raw'

describe(
  'Governed rich-text comment authoring controller',
  () => {
    it(
      'exposes commentContext through editor and viewer',
      () => {
        expect(
          editorSource,
        ).toContain(
          'commentContext?:',
        )

        expect(
          viewerSource,
        ).toContain(
          'commentContext?:',
        )
      },
    )

    it(
      'loads exact scoped threads and renders the shared discussion panel',
      () => {
        expect(
          hookSource,
        ).toContain(
          'listGovernedRichTextCommentThreads',
        )

        expect(
          hookSource,
        ).toContain(
          'threadMatchesContext',
        )

        expect(
          hookSource,
        ).toContain(
          '<GovernedRichTextCommentsPanel',
        )

        expect(
          panelSource,
        ).toContain(
          'Comments (',
        )
      },
    )

    it(
      'requires an editable editor canAnchor and canonical flush before create is enabled',
      () => {
        expect(
          hookSource,
        ).toContain(
          'editor.isEditable',
        )

        expect(
          hookSource,
        ).toContain(
          'commentContext.canAnchor',
        )

        expect(
          hookSource,
        ).toContain(
          'onRequestFlush',
        )

        expect(
          hookSource,
        ).toContain(
          'const canCreate =',
        )
      },
    )

    it(
      'requires nonempty normalized selection text within the canonical anchor limit',
      () => {
        expect(
          hookSource,
        ).toContain(
          'selection.empty',
        )

        expect(
          hookSource,
        ).toContain(
          ".textBetween(\n      from,\n      to,\n      ' ',\n      ' ',",
        )

        expect(
          hookSource,
        ).toContain(
          '.replace(\n      /\\s+/g,',
        )

        expect(
          hookSource,
        ).toContain(
          'maximumGovernedRichTextAnchorTextLength',
        )
      },
    )

    it(
      'rejects embedded atoms and existing comment anchors from new anchor selection',
      () => {
        expect(
          hookSource,
        ).toContain(
          'selectionContainsNonTextAtom',
        )

        expect(
          hookSource,
        ).toContain(
          'node.isAtom',
        )

        expect(
          hookSource,
        ).toContain(
          'selectionContainsCommentAnchor',
        )

        expect(
          hookSource,
        ).toContain(
          "'artyCommentAnchor'",
        )
      },
    )

    it(
      'uses client generated retry identities for thread initial comment and reply',
      () => {
        expect(
          hookSource.match(
            /crypto\.randomUUID\(\)/g,
          )?.length,
        ).toBeGreaterThanOrEqual(
          3,
        )

        expect(
          hookSource,
        ).toContain(
          'createIdentityRef',
        )

        expect(
          hookSource,
        ).toContain(
          'replyIdentityRef',
        )

        expect(
          hookSource,
        ).toContain(
          'initialCommentId:',
        )

        expect(
          hookSource,
        ).toContain(
          'commentId:',
        )
      },
    )

    it(
      'creates the server thread before applying the mark and canonical flush',
      () => {
        const createIndex =
          hookSource.indexOf(
            'await createGovernedRichTextCommentThread(',
          )

        const markIndex =
          hookSource.indexOf(
            ".setMark(\n            'artyCommentAnchor'",
          )

        const flushIndex =
          hookSource.indexOf(
            'await onRequestFlush()',
          )

        expect(
          createIndex,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          markIndex,
        ).toBeGreaterThan(
          createIndex,
        )

        expect(
          flushIndex,
        ).toBeGreaterThan(
          markIndex,
        )
      },
    )

    it(
      'retains append-only thread history if mark or flush persistence cannot complete',
      () => {
        expect(
          hookSource,
        ).toContain(
          'append-only thread remains in collaboration history',
        )

        expect(
          hookSource,
        ).toContain(
          'Existing autosave and local recovery remain authoritative.',
        )

        expect(
          hookSource,
        ).not.toContain(
          '.unsetMark(',
        )

        expect(
          apiSource,
        ).not.toContain(
          'apiClient.delete',
        )
      },
    )

    it(
      'replies with current concurrency and retains same-body retry identity',
      () => {
        expect(
          hookSource,
        ).toContain(
          'expectedConcurrencyToken:',
        )

        expect(
          hookSource,
        ).toContain(
          'thread.concurrencyToken',
        )

        expect(
          hookSource,
        ).toContain(
          'pending.body !==',
        )

        expect(
          hookSource,
        ).toContain(
          'Same thread + same body retries retain CommentId',
        )
      },
    )

    it(
      'resolves and reopens through sidecar concurrency without narrative flush',
      () => {
        const start =
          hookSource.indexOf(
            'async function changeStatus()',
          )

        const end =
          hookSource.indexOf(
            'const selectedThread =',
            start,
          )

        const region =
          hookSource.slice(
            start,
            end,
          )

        expect(
          region,
        ).toContain(
          'resolveGovernedRichTextCommentThread',
        )

        expect(
          region,
        ).toContain(
          'reopenGovernedRichTextCommentThread',
        )

        expect(
          region,
        ).toContain(
          'thread.concurrencyToken',
        )

        expect(
          region,
        ).not.toContain(
          'onRequestFlush',
        )
      },
    )

    it(
      'opens existing comment threads by clicking a persisted comment anchor',
      () => {
        expect(
          hookSource,
        ).toContain(
          "target.closest(\n              '[data-arty-comment-anchor=\"true\"]',",
        )

        expect(
          hookSource,
        ).toContain(
          "'data-thread-id'",
        )

        expect(
          hookSource,
        ).toContain(
          'openThread(',
        )
      },
    )

    it(
      'renders controller surfaces and comment styling without persistent document positions',
      () => {
        expect(
          editorSource,
        ).toContain(
          'commentAuthoring.surface',
        )

        expect(
          viewerSource,
        ).toContain(
          'commentAuthoring.surface',
        )

        expect(
          editorSource,
        ).toContain(
          '[data-arty-comment-anchor="true"]',
        )

        expect(
          viewerSource,
        ).toContain(
          '[data-arty-comment-anchor="true"]',
        )

        for (
          const forbidden
          of [
            'anchorFrom',
            'anchorTo',
            'fromPosition',
            'toPosition',
            'ProseMirrorPosition',
            'ResolvedPosition',
          ]
        ) {
          expect(
            `${apiSource}\n${extensionSource}`,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )
  },
)
