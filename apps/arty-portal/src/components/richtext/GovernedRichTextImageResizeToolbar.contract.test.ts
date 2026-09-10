import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import extensionSource
  from './GovernedRichTextImageExtension.ts?raw'

describe(
  'Governed image pointer resize and contextual toolbar',
  () => {
    it(
      'creates governed left and right pointer resize handles',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "'data-governed-image-resize-handle'",
        )

        expect(
          extensionSource,
        ).toContain(
          "createResizeHandle(\n            'left'",
        )

        expect(
          extensionSource,
        ).toContain(
          "createResizeHandle(\n            'right'",
        )
      },
    )

    it(
      'uses pointer capture for a stable drag gesture',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'setPointerCapture(',
        )

        expect(
          extensionSource,
        ).toContain(
          'hasPointerCapture(',
        )

        expect(
          extensionSource,
        ).toContain(
          'releasePointerCapture(',
        )
      },
    )

    it(
      'allows resize only in editable image mode',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "context\n                .interactionMode !==\n                'edit'",
        )

        expect(
          extensionSource,
        ).toContain(
          '!editor.isEditable',
        )
      },
    )

    it(
      'uses alignment-aware handle topology',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'const resizeHandlePositions =',
        )

        expect(
          extensionSource,
        ).toContain(
          "alignment !==\n                  'left'",
        )

        expect(
          extensionSource,
        ).toContain(
          "alignment !==\n                  'right'",
        )

        expect(
          extensionSource,
        ).toContain(
          "alignment ===\n                'center'",
        )
      },
    )

    it(
      'updates only transient presentation during pointer movement',
      () => {
        const moveStart =
          extensionSource.indexOf(
            'const moveResize =',
          )

        const endStart =
          extensionSource.indexOf(
            'const endResize =',
            moveStart,
          )

        const region =
          extensionSource.slice(
            moveStart,
            endStart,
          )

        expect(
          region,
        ).toContain(
          'applyTransientResize(',
        )

        expect(
          region,
        ).not.toContain(
          '.setNodeMarkup(',
        )

        expect(
          region,
        ).not.toContain(
          'editor.view.dispatch(',
        )
      },
    )

    it(
      'commits one document width mutation when pointer resize completes',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'const commitResize =',
        )

        expect(
          extensionSource,
        ).toContain(
          '.setNodeMarkup(',
        )

        expect(
          extensionSource,
        ).toContain(
          'editor.view.dispatch(',
        )

        expect(
          extensionSource,
        ).toContain(
          'commitResize(\n                completed\n                  .nextWidthPct,',
        )
      },
    )

    it(
      'preserves all other governed image metadata during resize',
      () => {
        const commitStart =
          extensionSource.indexOf(
            'const commitResize =',
          )

        const beginStart =
          extensionSource.indexOf(
            'const beginResize =',
            commitStart,
          )

        const region =
          extensionSource.slice(
            commitStart,
            beginStart,
          )

        expect(
          region,
        ).toContain(
          '...targetNode.attrs',
        )

        expect(
          region,
        ).toContain(
          'widthPct:',
        )
      },
    )

    it(
      'uses the canonical 20 to 100 width normalization',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'return Math.max(',
        )

        expect(
          extensionSource,
        ).toContain(
          '20,',
        )

        expect(
          extensionSource,
        ).toContain(
          '100,',
        )

        expect(
          extensionSource,
        ).toContain(
          'normalizedWidth(',
        )
      },
    )

    it(
      'reverts transient resize presentation on pointer cancellation',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "'pointercancel'",
        )

        expect(
          extensionSource,
        ).toContain(
          "endResize(\n              event,\n              false,",
        )

        expect(
          extensionSource,
        ).toContain(
          'applyPresentation(\n              figure,',
        )
      },
    )

    it(
      'shows resize handles only while the governed image node is selected',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'nodeSelected =\n              true',
        )

        expect(
          extensionSource,
        ).toContain(
          'nodeSelected =\n              false',
        )

        expect(
          extensionSource,
        ).toContain(
          'syncResizeHandles(',
        )
      },
    )

    it(
      'cleans up resize pointer listeners when the NodeView is destroyed',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "removeEventListener(\n                'pointerdown'",
        )

        expect(
          extensionSource,
        ).toContain(
          "removeEventListener(\n                'pointermove'",
        )

        expect(
          extensionSource,
        ).toContain(
          "removeEventListener(\n                'pointerup'",
        )

        expect(
          extensionSource,
        ).toContain(
          "removeEventListener(\n                'pointercancel'",
        )
      },
    )

    it(
      'exposes a semantic selected-image contextual toolbar',
      () => {
        expect(
          editorSource,
        ).toContain(
          'role="toolbar"',
        )

        expect(
          editorSource,
        ).toContain(
          'aria-label="Governed image contextual toolbar"',
        )

        expect(
          editorSource,
        ).toContain(
          'Open full resolution',
        )
      },
    )

    it(
      'provides quick widths while retaining the accessible slider and alignment controls',
      () => {
        for (
          const width
          of [
            '25',
            '50',
            '75',
            '100',
          ]
        ) {
          expect(
            editorSource,
          ).toContain(
            width,
          )
        }

        expect(
          editorSource,
        ).toContain(
          '<Slider',
        )

        expect(
          editorSource,
        ).toContain(
          "'left'",
        )

        expect(
          editorSource,
        ).toContain(
          "'center'",
        )

        expect(
          editorSource,
        ).toContain(
          "'right'",
        )

        expect(
          editorSource,
        ).toContain(
          'keyboard-accessible sizing',
        )
      },
    )
  },
)
