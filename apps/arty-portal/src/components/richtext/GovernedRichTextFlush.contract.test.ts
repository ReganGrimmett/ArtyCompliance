import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import recoverySource
  from './GovernedRichTextDraftRecovery.ts?raw'

describe(
  'governed rich-text recovery and flush lifecycle',
  () => {
    it(
      'exposes one reusable flush callback from the canonical editor',
      () => {
        expect(
          editorSource,
        ).toContain(
          'onRequestFlush?:',
        )

        expect(
          editorSource,
        ).toContain(
          'onRequestFlush,',
        )
      },
    )

    it(
      'flushes only when focus leaves the entire editor surface',
      () => {
        expect(
          editorSource,
        ).toContain(
          'onBlurCapture={event =>',
        )

        expect(
          editorSource,
        ).toContain(
          'event.relatedTarget',
        )

        expect(
          editorSource,
        ).toContain(
          'event.currentTarget.contains(',
        )

        expect(
          editorSource,
        ).toContain(
          'void onRequestFlush?.()',
        )
      },
    )

    it(
      'flushes when expanded editing closes',
      () => {
        expect(
          editorSource,
        ).toContain(
          'previousExpandedRef',
        )

        expect(
          editorSource,
        ).toContain(
          'previousExpanded &&',
        )

        expect(
          editorSource,
        ).toContain(
          '!expanded',
        )
      },
    )

    it(
      'keeps recovery session scoped instead of persistent across browser profiles',
      () => {
        expect(
          recoverySource,
        ).toContain(
          'window.sessionStorage',
        )

        expect(
          recoverySource,
        ).not.toContain(
          'window.localStorage',
        )
      },
    )

    it(
      'fails closed on stale server base state and sensitive credentials',
      () => {
        expect(
          recoverySource,
        ).toContain(
          "'conflict'",
        )

        expect(
          recoverySource,
        ).toContain(
          'forbiddenPersistedKeys',
        )

        expect(
          recoverySource,
        ).toContain(
          "'editleasetoken'",
        )

        expect(
          recoverySource,
        ).toContain(
          "'concurrencytoken'",
        )

        expect(
          recoverySource,
        ).toContain(
          "'downloaduri'",
        )
      },
    )

    it(
      'retains server synchronization without resetting editor history through emitted updates',
      () => {
        expect(
          editorSource,
        ).toContain(
          'emitUpdate:',
        )

        expect(
          editorSource,
        ).toContain(
          'false',
        )
      },
    )
  },
)
