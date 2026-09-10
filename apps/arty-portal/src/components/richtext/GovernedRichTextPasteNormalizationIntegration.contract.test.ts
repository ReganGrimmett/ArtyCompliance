import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import normalizerSource
  from './GovernedRichTextPasteNormalization.ts?raw'

import imagePasteTestSource
  from './GovernedRichTextImagePaste.contract.test.ts?raw'

describe(
  'Governed rich-text Office/Web paste integration',
  () => {
    it(
      'uses the Tiptap transformPastedHTML lifecycle',
      () => {
        expect(
          normalizerSource,
        ).toContain(
          'transformPastedHTML(',
        )

        expect(
          normalizerSource,
        ).toContain(
          "'governedRichTextPasteNormalization'",
        )

        expect(
          normalizerSource,
        ).toContain(
          'priority:\n      10000',
        )
      },
    )

    it(
      'registers normalization exactly once in the canonical editor',
      () => {
        expect(
          editorSource.match(
            /createGovernedRichTextPasteNormalizationExtension\(\)/g,
          ),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'registers normalization before identity-bearing clipboard parsers',
      () => {
        const normalizationIndex =
          editorSource.indexOf(
            'createGovernedRichTextPasteNormalizationExtension()',
          )

        for (
          const marker
          of [
            'createGovernedRichTextReferenceExtensions({',
            'createGovernedRichTextAttachmentExtension({',
            'createGovernedRichTextImageExtension({',
          ]
        ) {
          expect(
            editorSource.indexOf(
              marker,
            ),
          ).toBeGreaterThan(
            normalizationIndex,
          )
        }
      },
    )

    it(
      'preserves the authenticated binary image paste path',
      () => {
        expect(
          editorSource,
        ).toContain(
          'handlePaste:',
        )

        expect(
          editorSource,
        ).toContain(
          'extractGovernedImagePasteFiles(',
        )

        expect(
          editorSource,
        ).toContain(
          'void uploadImages(\n            pastedImages,',
        )

        expect(
          editorSource,
        ).toContain(
          'event.preventDefault()',
        )
      },
    )

    it(
      'does not manually read HTML from clipboardData',
      () => {
        expect(
          editorSource,
        ).not.toContain(
          'clipboardData.getData(',
        )
      },
    )

    it(
      'maps only approved governed font families and sizes',
      () => {
        expect(
          normalizerSource,
        ).toContain(
          'approvedClipboardFontFamilies',
        )

        expect(
          normalizerSource,
        ).toContain(
          'approvedClipboardFontSizes',
        )

        expect(
          normalizerSource,
        ).toContain(
          "'data-font-family'",
        )

        expect(
          normalizerSource,
        ).toContain(
          "'data-font-size'",
        )
      },
    )

    it(
      'maps recognizable external text colors to governed palette identities',
      () => {
        expect(
          normalizerSource,
        ).toContain(
          'clipboardTextColorAliases',
        )

        expect(
          normalizerSource,
        ).toContain(
          "'data-text-color'",
        )

        for (
          const marker
          of [
            "'red'",
            "'green'",
            "'blue'",
            "'purple'",
          ]
        ) {
          expect(
            normalizerSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'maps recognizable highlighting to governed palette identities',
      () => {
        expect(
          normalizerSource,
        ).toContain(
          'clipboardHighlightColorAliases',
        )

        expect(
          normalizerSource,
        ).toContain(
          "'data-arty-highlight'",
        )

        expect(
          normalizerSource,
        ).toContain(
          "'data-highlight-color'",
        )
      },
    )

    it(
      'never emits arbitrary external style attributes',
      () => {
        expect(
          normalizerSource,
        ).not.toContain(
          "setAttribute(\n        'style'",
        )

        expect(
          normalizerSource,
        ).not.toContain(
          "setAttribute(\n      'style'",
        )
      },
    )

    it(
      'continues to strip governed and Arty identity-bearing clipboard markup',
      () => {
        for (
          const marker
          of [
            "'data-governed-image'",
            "'data-governed-attachment'",
            "'data-arty-reference'",
            "'data-arty-internal-link'",
            "'data-arty-comment-anchor'",
          ]
        ) {
          expect(
            normalizerSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'keeps governed JSON as the persistence boundary',
      () => {
        expect(
          editorSource,
        ).toContain(
          'currentEditor.getJSON()',
        )

        expect(
          normalizerSource,
        ).not.toContain(
          'contentJson',
        )

        expect(
          normalizerSource,
        ).not.toContain(
          'apiClient',
        )
      },
    )

    it(
      'updates the image paste regression contract for governed HTML normalization',
      () => {
        expect(
          imagePasteTestSource,
        ).toContain(
          'leaves plain text to the editor while governing HTML before schema parsing',
        )

        expect(
          imagePasteTestSource,
        ).not.toContain(
          'leaves ordinary text and HTML paste to the editor',
        )
      },
    )
  },
)
