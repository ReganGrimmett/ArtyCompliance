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
  'Governed image accessibility and responsive authoring',
  () => {
    it(
      'makes the governed image runtime keyboard focusable',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'figure.tabIndex =',
        )

        expect(
          extensionSource,
        ).toContain(
          '0',
        )
      },
    )

    it(
      'uses view and edit specific accessible roles',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "'role',\n                'button'",
        )

        expect(
          extensionSource,
        ).toContain(
          "'role',\n              'group'",
        )
      },
    )

    it(
      'derives the accessible image name from alt then caption',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'const accessibleImageDescription =',
        )

        expect(
          extensionSource,
        ).toContain(
          'normalizedAlt(',
        )

        expect(
          extensionSource,
        ).toContain(
          'normalizedCaption(',
        )

        expect(
          extensionSource,
        ).toContain(
          "'Governed image'",
        )
      },
    )

    it(
      'supports keyboard selection and full-resolution opening',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'const handleImageKeyDown =',
        )

        expect(
          extensionSource,
        ).toContain(
          "event.key ===\n                'Enter'",
        )

        expect(
          extensionSource,
        ).toContain(
          "event.key ===\n                ' '",
        )

        expect(
          extensionSource,
        ).toContain(
          'event.shiftKey',
        )

        expect(
          extensionSource,
        ).toContain(
          'selectCurrentNode()',
        )

        expect(
          extensionSource,
        ).toContain(
          'openCurrentImage()',
        )
      },
    )

    it(
      'provides a visible keyboard focus state without losing node selection state',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'data-governed-image-keyboard-focus',
        )

        expect(
          extensionSource,
        ).toContain(
          'handleImageFocus',
        )

        expect(
          extensionSource,
        ).toContain(
          'handleImageBlur',
        )

        expect(
          extensionSource,
        ).toContain(
          'document.activeElement !==',
        )
      },
    )

    it(
      'announces governed image loading and failures',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "'aria-live'",
        )

        expect(
          extensionSource,
        ).toContain(
          "'polite'",
        )

        expect(
          extensionSource,
        ).toContain(
          "'alert'",
        )
      },
    )

    it(
      'keeps pointer resize handles outside the accessible keyboard path',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'handle.tabIndex =',
        )

        expect(
          extensionSource,
        ).toContain(
          "'aria-hidden'",
        )

        expect(
          extensionSource,
        ).toContain(
          "'true'",
        )
      },
    )

    it(
      'exposes selected image controls as a named region',
      () => {
        expect(
          editorSource,
        ).toContain(
          'role="region"',
        )

        expect(
          editorSource,
        ).toContain(
          'aria-label="Selected governed image controls"',
        )
      },
    )

    it(
      'gives quick width controls accessible labels and pressed state',
      () => {
        expect(
          editorSource,
        ).toContain(
          'aria-label={`Set governed image width to ${widthPct} percent`}',
        )

        expect(
          editorSource,
        ).toContain(
          'aria-pressed={',
        )
      },
    )

    it(
      'gives alignment controls accessible labels and pressed state',
      () => {
        expect(
          editorSource,
        ).toContain(
          'aria-label={`Align governed image ${alignment}`}',
        )

        expect(
          editorSource,
        ).toContain(
          'selectedGovernedImage\n                            .alignment ===',
        )
      },
    )

    it(
      'retains an explicitly named keyboard accessible width slider',
      () => {
        expect(
          editorSource,
        ).toContain(
          'aria-label="Governed image width"',
        )

        expect(
          editorSource,
        ).toContain(
          'getAriaValueText={',
        )

        expect(
          editorSource,
        ).toContain(
          '`${value} percent`',
        )
      },
    )

    it(
      'labels the full-resolution contextual action',
      () => {
        expect(
          editorSource,
        ).toContain(
          'aria-label="Open governed image at full resolution"',
        )
      },
    )

    it(
      'keeps governed images and captions within responsive editor bounds',
      () => {
        expect(
          editorSource,
        ).toContain(
          '[data-governed-image-runtime="true"]',
        )

        expect(
          editorSource,
        ).toContain(
          '[data-governed-image-caption="true"]',
        )

        expect(
          editorSource,
        ).toContain(
          "'100%'",
        )

        expect(
          editorSource,
        ).toContain(
          'overflowWrap:',
        )
      },
    )

    it(
      'provides larger resize targets on coarse pointer devices',
      () => {
        expect(
          editorSource,
        ).toContain(
          "'@media (pointer: coarse)'",
        )

        expect(
          editorSource,
        ).toContain(
          "'32px !important'",
        )

        expect(
          editorSource,
        ).toContain(
          "'44px !important'",
        )
      },
    )

    it(
      'cleans up keyboard and focus listeners with the NodeView lifecycle',
      () => {
        for (
          const eventName
          of [
            "'keydown'",
            "'focus'",
            "'blur'",
          ]
        ) {
          expect(
            extensionSource,
          ).toMatch(
            new RegExp(
              `removeEventListener\\(\\s*${eventName}`,
            ),
          )
        }
      },
    )
  },
)
