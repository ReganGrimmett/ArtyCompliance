import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import viewerSource
  from './GovernedRichTextViewer.tsx?raw'

import toolbarSource
  from './GovernedRichTextToolbar.tsx?raw'

import presentationSource
  from './GovernedRichTextPresentationExtension.ts?raw'

import profilesSource
  from './GovernedRichTextToolbarProfiles.ts?raw'

describe(
  'canonical Arty enterprise rich-text toolbar',
  () => {
    it(
      'defines reusable toolbar profiles without changing persistence format',
      () => {
        for (
          const profile
          of [
            'fullDocument',
            'enterpriseNarrative',
            'compactNarrative',
          ]
        ) {
          expect(
            profilesSource,
          ).toContain(
            profile,
          )
        }

        expect(
          editorSource,
        ).toContain(
          'GovernedRichTextDocument',
        )

        expect(
          editorSource,
        ).toContain(
          'editor.getJSON()',
        )
      },
    )

    it(
      'exposes semantic text styles including heading one through three and block quote',
      () => {
        for (
          const marker
          of [
            'Heading 1',
            'Heading 2',
            'Heading 3',
            'Emphasis',
            'Block Quote',
          ]
        ) {
          expect(
            toolbarSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'provides controlled font family and font size choices',
      () => {
        for (
          const marker
          of [
            'Aptos',
            'Arial',
            'Calibri',
            'Georgia',
            'Times New Roman',
            'Verdana',
          ]
        ) {
          expect(
            presentationSource,
          ).toContain(
            marker,
          )
        }

        expect(
          presentationSource,
        ).toContain(
          'governedFontSizes',
        )
      },
    )

    it(
      'provides visual emphasis color and highlight commands',
      () => {
        for (
          const marker
          of [
            'FormatBoldRoundedIcon',
            'FormatItalicRoundedIcon',
            'FormatUnderlinedRoundedIcon',
            'StrikethroughSRoundedIcon',
            'FormatColorTextRoundedIcon',
            'BorderColorRoundedIcon',
          ]
        ) {
          expect(
            toolbarSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'supports all four governed alignment modes',
      () => {
        for (
          const alignment
          of [
            "'left'",
            "'center'",
            "'right'",
            "'justify'",
          ]
        ) {
          expect(
            toolbarSource,
          ).toContain(
            alignment,
          )
        }
      },
    )

    it(
      'supports alternate bullet and numbering styles',
      () => {
        for (
          const marker
          of [
            'disc',
            'circle',
            'square',
            'lower-alpha',
            'upper-alpha',
            'lower-roman',
            'upper-roman',
          ]
        ) {
          expect(
            presentationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'supports paragraph and nested-list indent and outdent',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          '.sinkListItem(',
        )

        expect(
          toolbarSource,
        ).toContain(
          '.liftListItem(',
        )

        expect(
          toolbarSource,
        ).toContain(
          'maximumGovernedIndentLevel',
        )
      },
    )

    it(
      'provides table grid insertion and contextual table operations',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'repeat(10, 20px)',
        )

        for (
          const marker
          of [
            '.addRowBefore()',
            '.addRowAfter()',
            '.addColumnBefore()',
            '.addColumnAfter()',
            '.mergeCells()',
            '.splitCell()',
            '.deleteTable()',
          ]
        ) {
          expect(
            toolbarSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'provides governed external linking and image insertion from the toolbar',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'Insert or edit external link',
        )

        expect(
          toolbarSource,
        ).toContain(
          'Insert governed image',
        )

        expect(
          editorSource,
        ).toContain(
          'External Hyperlink',
        )

        expect(
          editorSource,
        ).toContain(
          'HTTP, HTTPS, and mailto',
        )
      },
    )

    it(
      'uses a sticky accessible two-row icon toolbar',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'position:\n            \'sticky\'',
        )

        expect(
          toolbarSource,
        ).toContain(
          'aria-label="Arty rich text formatting"',
        )

        expect(
          toolbarSource,
        ).toContain(
          '<Tooltip',
        )

        expect(
          toolbarSource.match(
            /overflowX:/g,
          )?.length ?? 0,
        ).toBeGreaterThanOrEqual(
          2,
        )
      },
    )

    it(
      'preserves one editor session when entering expanded mode',
      () => {
        expect(
          editorSource,
        ).toContain(
          "position:\n                'fixed'",
        )

        expect(
          editorSource,
        ).toContain(
          '<GovernedRichTextEditorCore',
        )

        expect(
          editorSource.match(
            /<GovernedRichTextEditorCore/g,
          ),
        ).toHaveLength(
          1,
        )

        expect(
          editorSource,
        ).not.toContain(
          '<Dialog\n        open={\n          expanded',
        )
      },
    )

    it(
      'uses the same governed presentation vocabulary in editor and viewer',
      () => {
        expect(
          editorSource,
        ).toContain(
          'createGovernedRichTextPresentationExtensions',
        )

        expect(
          viewerSource,
        ).toContain(
          'createGovernedRichTextPresentationExtensions',
        )

        expect(
          viewerSource,
        ).toContain(
          '[data-font-family="aptos"]',
        )
      },
    )
  },
)
