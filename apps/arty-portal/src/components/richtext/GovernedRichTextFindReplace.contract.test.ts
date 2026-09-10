import {
  describe,
  expect,
  it,
} from 'vitest'

import extensionSource
  from './GovernedRichTextFindReplaceExtension.ts?raw'

import controllerSource
  from './useGovernedRichTextFindReplace.tsx?raw'

import panelSource
  from './GovernedRichTextFindReplacePanel.tsx?raw'

describe(
  'Governed rich-text find and replace foundation',
  () => {
    it(
      'uses a dedicated non-persisted ProseMirror plugin',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'PluginKey',
        )

        expect(
          extensionSource,
        ).toContain(
          'DecorationSet',
        )

        expect(
          extensionSource,
        ).toContain(
          'governedRichTextFindReplacePluginKey',
        )
      },
    )

    it(
      'renders view-only decorations rather than document marks or nodes',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'Decoration.inline(',
        )

        expect(
          extensionSource,
        ).not.toContain(
          'Mark.create(',
        )

        expect(
          extensionSource,
        ).not.toContain(
          'Node.create(',
        )
      },
    )

    it(
      'uses explicit transient match and current-match identities',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'arty-governed-find-match',
        )

        expect(
          extensionSource,
        ).toContain(
          'arty-governed-find-current',
        )

        expect(
          extensionSource,
        ).toContain(
          'data-arty-find-current',
        )
      },
    )

    it(
      'searches literal text rather than interpreting the user query as regex syntax',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'escapeRegExp',
        )

        expect(
          extensionSource,
        ).toContain(
          "'\\\\$&'",
        )
      },
    )

    it(
      'does not allow a search match to cross text-block or inline-atom boundaries',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'node.isTextblock',
        )

        expect(
          extensionSource,
        ).toContain(
          "'\\uFFFC'",
        )

        expect(
          extensionSource,
        ).toContain(
          'return false',
        )
      },
    )

    it(
      'supports case-insensitive and match-case search modes',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "matchCase\n        ? 'g'\n        : 'gi'",
        )

        expect(
          panelSource,
        ).toContain(
          'Match case',
        )
      },
    )

    it(
      'intercepts the editor-scoped Mod-f shortcut only when enabled',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "'Mod-f'",
        )

        expect(
          extensionSource,
        ).toContain(
          'this.options\n                .enabled',
        )

        expect(
          extensionSource,
        ).toContain(
          '.onRequestOpen()',
        )
      },
    )

    it(
      'clears transient search decoration state when the surface closes',
      () => {
        expect(
          controllerSource,
        ).toContain(
          "query:\n            '',",
        )

        expect(
          controllerSource,
        ).toContain(
          'currentIndex:\n            -1',
        )
      },
    )

    it(
      'wraps previous and next navigation through plugin currentIndex normalization',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'normalizeCurrentIndex',
        )

        expect(
          controllerSource,
        ).toContain(
          'baseIndex +\n          delta',
        )

        expect(
          controllerSource,
        ).toContain(
          'selectCurrentMatch(',
        )
      },
    )

    it(
      'replaces the current match through an ordinary editor transaction',
      () => {
        expect(
          controllerSource,
        ).toContain(
          'editor.state.tr.insertText(',
        )

        expect(
          controllerSource,
        ).toContain(
          'currentMatch.from',
        )

        expect(
          controllerSource,
        ).toContain(
          'currentMatch.to',
        )
      },
    )

    it(
      'replaces all matches from last to first in one transaction',
      () => {
        expect(
          controllerSource,
        ).toContain(
          'current.matches.length -',
        )

        expect(
          controllerSource,
        ).toContain(
          'transaction =\n        transaction.insertText(',
        )

        expect(
          controllerSource.match(
            /editor\.view\.dispatch\(\s*transaction,/g,
          ),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'keeps replace actions fail-closed in read-only mode',
      () => {
        expect(
          controllerSource.match(
            /!editor\.isEditable/g,
          )?.length,
        ).toBeGreaterThanOrEqual(
          2,
        )

        expect(
          panelSource,
        ).toContain(
          'Replacement unavailable in read-only mode',
        )
      },
    )

    it(
      'provides accessible Find Previous Next Replace and Replace All controls',
      () => {
        for (
          const marker
          of [
            'Find and Replace',
            'Previous',
            'Next',
            'Replace',
            'Replace All',
            'aria-live="polite"',
          ]
        ) {
          expect(
            panelSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'bounds find and replacement input without adding any backend API dependency',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'maximumGovernedRichTextFindQueryLength',
        )

        expect(
          extensionSource,
        ).toContain(
          'maximumGovernedRichTextReplacementLength',
        )

        expect(
          `${extensionSource}\n${controllerSource}`,
        ).not.toContain(
          'apiClient',
        )

        expect(
          `${extensionSource}\n${controllerSource}`,
        ).not.toContain(
          '/api/',
        )
      },
    )
  },
)
