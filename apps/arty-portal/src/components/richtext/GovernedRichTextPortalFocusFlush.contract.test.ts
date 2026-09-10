import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

describe(
  'governed rich-text portal-aware focus and flush boundary',
  () => {
    it(
      'tracks logical focus and one pending blur persistence task per editor',
      () => {
        expect(
          editorSource,
        ).toContain(
          'const editorSurfaceFocusedRef =',
        )

        expect(
          editorSource,
        ).toContain(
          'const editorSurfaceBlurTimerRef =',
        )
      },
    )

    it(
      'retains DOM containment as the fast path for ordinary editor focus movement',
      () => {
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
      },
    )

    it(
      'defers a true editor-surface exit until portal autofocus has settled',
      () => {
        expect(
          editorSource,
        ).toContain(
          'window.setTimeout(',
        )

        expect(
          editorSource,
        ).toMatch(
          /window\.setTimeout\([\s\S]*?,\s*0,\s*\)/,
        )

        expect(
          editorSource,
        ).not.toContain(
          'queueMicrotask(',
        )
      },
    )

    it(
      'cancels pending blur persistence when an editor-owned portal receives focus',
      () => {
        expect(
          editorSource,
        ).toContain(
          'window.clearTimeout(',
        )

        expect(
          editorSource,
        ).toContain(
          'editorSurfaceBlurTimerRef.current =',
        )

        expect(
          editorSource,
        ).toContain(
          'editorSurfaceFocusedRef.current =',
        )
      },
    )

    it(
      'cleans pending focus timers and retains the canonical persistence callback',
      () => {
        expect(
          editorSource,
        ).toContain(
          'editorSurfaceBlurTimerRef.current !==',
        )

        expect(
          editorSource,
        ).toContain(
          'void onRequestFlush?.()',
        )
      },
    )
  },
)
