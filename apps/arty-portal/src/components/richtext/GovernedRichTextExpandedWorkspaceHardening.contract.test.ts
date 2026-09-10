import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

describe(
  'Governed rich-text expanded workspace hardening',
  () => {
    it(
      'retains the canonical same-instance expanded editor architecture',
      () => {
        expect(
          (
            editorSource.match(
              /<GovernedRichTextEditorCore/g,
            ) ??
            []
          ).length,
        ).toBe(
          1,
        )

        expect(
          editorSource,
        ).toContain(
          'previousExpandedRef',
        )
      },
    )

    it(
      'exposes explicit modal dialog semantics only while expanded',
      () => {
        expect(
          editorSource,
        ).toContain(
          "? 'dialog'",
        )

        expect(
          editorSource,
        ).toContain(
          'aria-modal={',
        )
      },
    )

    it(
      'gives the expanded workspace an accessible resource-specific name',
      () => {
        expect(
          editorSource,
        ).toContain(
          '`Expanded ${props.label} editor`',
        )

        expect(
          editorSource,
        ).toContain(
          'Close expanded ${props.label} editor',
        )
      },
    )

    it(
      'makes the modal surface focusable without entering normal tab order',
      () => {
        expect(
          editorSource,
        ).toContain(
          'tabIndex={',
        )

        expect(
          editorSource,
        ).toContain(
          '? -1',
        )
      },
    )

    it(
      'captures and restores focus across expanded editing',
      () => {
        expect(
          editorSource,
        ).toContain(
          'expandedReturnFocusRef',
        )

        expect(
          editorSource,
        ).toContain(
          'returnFocus?.isConnected',
        )

        expect(
          editorSource,
        ).toContain(
          'returnFocus.focus({',
        )
      },
    )

    it(
      'locks document scrolling and restores prior body presentation',
      () => {
        expect(
          editorSource,
        ).toContain(
          'const previousOverflow =',
        )

        expect(
          editorSource,
        ).toContain(
          "body.style.overflow =\n          'hidden'",
        )

        expect(
          editorSource,
        ).toContain(
          'const previousPaddingRight =',
        )

        expect(
          editorSource,
        ).toContain(
          'body.style.paddingRight =\n          previousPaddingRight',
        )
      },
    )

    it(
      'closes expanded editing with Escape through one close path',
      () => {
        expect(
          editorSource,
        ).toContain(
          "event.key ===\n      'Escape'",
        )

        expect(
          editorSource,
        ).toContain(
          'event.stopPropagation()',
        )

        expect(
          editorSource,
        ).toContain(
          'closeExpandedWorkspace()',
        )
      },
    )

    it(
      'contains forward and reverse Tab navigation within the workspace',
      () => {
        expect(
          editorSource,
        ).toContain(
          'expandedWorkspaceFocusableSelector',
        )

        expect(
          editorSource,
        ).toContain(
          'querySelectorAll<HTMLElement>',
        )

        expect(
          editorSource,
        ).toContain(
          'event.shiftKey',
        )

        expect(
          editorSource,
        ).toContain(
          'last?.focus({',
        )

        expect(
          editorSource,
        ).toContain(
          'first?.focus({',
        )
      },
    )

    it(
      'limits expanded keyboard interception to expanded state',
      () => {
        expect(
          editorSource,
        ).toContain(
          'onKeyDownCapture={',
        )

        expect(
          editorSource,
        ).toContain(
          '? handleExpandedWorkspaceKeyDown',
        )
      },
    )

    it(
      'uses dynamic viewport and overscroll containment',
      () => {
        expect(
          editorSource,
        ).toContain(
          "'100dvh'",
        )

        expect(
          (
            editorSource.match(
              /overscrollBehavior:/g,
            ) ??
            []
          ).length,
        ).toBeGreaterThanOrEqual(
          2,
        )

        expect(
          editorSource,
        ).toContain(
          'minHeight:\n                  0',
        )
      },
    )

    it(
      'keeps a safe focus fallback when no descendant is focusable',
      () => {
        expect(
          editorSource,
        ).toContain(
          'focusable.length ===',
        )

        expect(
          editorSource,
        ).toContain(
          'root.focus({',
        )
      },
    )

    it(
      'preserves the existing close-flush lifecycle',
      () => {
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

        expect(
          editorSource,
        ).toContain(
          'void onRequestFlush?.()',
        )
      },
    )
  },
)
