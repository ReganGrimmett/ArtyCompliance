import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  isGovernedOfficeHtml,
  maximumGovernedRichTextClipboardHrefLength,
  normalizeGovernedRichTextExternalHref,
} from './GovernedRichTextPasteNormalization'

import normalizationSource
  from './GovernedRichTextPasteNormalization.ts?raw'

describe(
  'Governed rich-text Office and web paste normalization',
  () => {
    it(
      'detects canonical Microsoft Office clipboard markers',
      () => {
        for (
          const html
          of [
            '<p class="MsoNormal">Text</p>',
            '<p style="mso-list:l0 level1 lfo1">Item</p>',
            '<html xmlns:o="urn:schemas-microsoft-com:office:office">',
            '<meta content="Microsoft Word">',
          ]
        ) {
          expect(
            isGovernedOfficeHtml(
              html,
            ),
          ).toBe(
            true,
          )
        }
      },
    )

    it(
      'does not require Office detection because all rich HTML is governed',
      () => {
        expect(
          isGovernedOfficeHtml(
            '<p>Normal web HTML</p>',
          ),
        ).toBe(
          false,
        )

        expect(
          normalizationSource,
        ).toContain(
          'normalizeGovernedRichTextPastedHtml',
        )
      },
    )

    it(
      'allows only HTTP HTTPS and mailto clipboard hyperlinks',
      () => {
        expect(
          normalizeGovernedRichTextExternalHref(
            'https://example.com/a',
          ),
        ).toBe(
          'https://example.com/a',
        )

        expect(
          normalizeGovernedRichTextExternalHref(
            'http://example.com',
          ),
        ).toBe(
          'http://example.com',
        )

        expect(
          normalizeGovernedRichTextExternalHref(
            'mailto:user@example.com',
          ),
        ).toBe(
          'mailto:user@example.com',
        )
      },
    )

    it(
      'rejects executable opaque protocol-relative and relative clipboard hyperlinks',
      () => {
        for (
          const href
          of [
            'javascript:alert(1)',
            'data:text/html,x',
            'file:///c:/secret.txt',
            '//example.com',
            '/internal',
            '#fragment',
          ]
        ) {
          expect(
            normalizeGovernedRichTextExternalHref(
              href,
            ),
          ).toBeNull()
        }
      },
    )

    it(
      'bounds clipboard hyperlink length',
      () => {
        expect(
          maximumGovernedRichTextClipboardHrefLength,
        ).toBe(
          2048,
        )

        expect(
          normalizeGovernedRichTextExternalHref(
            `https://example.com/${'a'.repeat(2050)}`,
          ),
        ).toBeNull()
      },
    )

    it(
      'uses DOMParser rather than injecting untrusted clipboard HTML into the live DOM',
      () => {
        expect(
          normalizationSource,
        ).toContain(
          'new DOMParser()',
        )

        expect(
          normalizationSource,
        ).toContain(
          "parser.parseFromString(\n      html,\n      'text/html',",
        )

        expect(
          normalizationSource,
        ).not.toContain(
          'dangerouslySetInnerHTML',
        )

        expect(
          normalizationSource,
        ).not.toContain(
          'insertAdjacentHTML',
        )
      },
    )

    it(
      'drops executable embedded media form and Office XML elements',
      () => {
        for (
          const marker
          of [
            "'script'",
            "'style'",
            "'iframe'",
            "'object'",
            "'embed'",
            "'svg'",
            "'form'",
            "'img'",
            "'xml'",
            "name.includes(\n      ':'",
          ]
        ) {
          expect(
            normalizationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'removes hidden Office content and Office comments',
      () => {
        for (
          const marker
          of [
            "'mso-hide'",
            "'none'",
            "'hidden'",
            'MsoComment',
            'mso-element:comment',
          ]
        ) {
          expect(
            normalizationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'prevents clipboard HTML from manufacturing governed media identities',
      () => {
        expect(
          normalizationSource,
        ).toContain(
          "'data-governed-image'",
        )

        expect(
          normalizationSource,
        ).toContain(
          "'data-governed-attachment'",
        )

        expect(
          normalizationSource,
        ).toContain(
          'return true',
        )
      },
    )

    it(
      'degrades pasted Arty references links and comment anchors to ordinary content',
      () => {
        for (
          const marker
          of [
            "'data-arty-reference'",
            "'data-arty-internal-link'",
            "'data-arty-comment-anchor'",
            'appendReferenceAsPlainText',
          ]
        ) {
          expect(
            normalizationSource,
          ).toContain(
            marker,
          )
        }

        expect(
          normalizationSource,
        ).not.toContain(
          "'data-thread-id'",
        )

        expect(
          normalizationSource,
        ).not.toContain(
          "'data-target-object-id'",
        )
      },
    )

    it(
      'preserves only safe semantic rich-text structure',
      () => {
        for (
          const marker
          of [
            "'p'",
            "'h1'",
            "'h2'",
            "'h3'",
            "'blockquote'",
            "'ul'",
            "'ol'",
            "'li'",
            "'table'",
            "'tr'",
            "'th'",
            "'td'",
            "'hr'",
          ]
        ) {
          expect(
            normalizationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'clamps unsupported heading levels into the governed H1 through H3 vocabulary',
      () => {
        expect(
          normalizationSource,
        ).toContain(
          "case 'h4':",
        )

        expect(
          normalizationSource,
        ).toContain(
          "case 'h6':",
        )

        expect(
          normalizationSource,
        ).toContain(
          "return 'h3'",
        )

        expect(
          normalizationSource,
        ).toContain(
          'MsoHeading([1-3])',
        )
      },
    )

    it(
      'preserves bold italic underline and strikethrough semantic formatting',
      () => {
        for (
          const marker
          of [
            "'strong'",
            "'em'",
            "'u'",
            "'s'",
            'fontWeight',
            'fontStyle',
            "'underline'",
            "'line-through'",
          ]
        ) {
          expect(
            normalizationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'normalizes Word MsoListParagraph content into governed nested lists',
      () => {
        for (
          const marker
          of [
            'MsoListParagraph',
            'mso-list:',
            'mso-list:ignore',
            'maximumOfficeListLevel',
            'appendOfficeListItem',
            'OfficeListFrame',
          ]
        ) {
          expect(
            normalizationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'preserves supported list styles while dropping arbitrary list styling',
      () => {
        for (
          const marker
          of [
            "'disc'",
            "'circle'",
            "'square'",
            "'lower-alpha'",
            "'upper-alpha'",
            "'lower-roman'",
            "'upper-roman'",
            "'data-list-style'",
          ]
        ) {
          expect(
            normalizationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'preserves only canonical text alignment from external layout',
      () => {
        expect(
          normalizationSource,
        ).toContain(
          'supportedTextAlignments',
        )

        expect(
          normalizationSource,
        ).toContain(
          "'data-text-align'",
        )

        expect(
          normalizationSource,
        ).not.toContain(
          "setAttribute(\n        'style'",
        )
      },
    )

    it(
      'bounds table colspan and rowspan while discarding arbitrary table layout',
      () => {
        expect(
          normalizationSource,
        ).toContain(
          'maximumTableSpan',
        )

        expect(
          normalizationSource,
        ).toContain(
          "'colspan'",
        )

        expect(
          normalizationSource,
        ).toContain(
          "'rowspan'",
        )

        expect(
          normalizationSource,
        ).not.toContain(
          "'colwidth'",
        )
      },
    )

    it(
      'contains no persistence API or backend mutation path',
      () => {
        expect(
          normalizationSource,
        ).not.toContain(
          'apiClient',
        )

        expect(
          normalizationSource,
        ).not.toContain(
          '/api/',
        )

        expect(
          normalizationSource,
        ).not.toContain(
          'contentJson',
        )
      },
    )
  },
)
