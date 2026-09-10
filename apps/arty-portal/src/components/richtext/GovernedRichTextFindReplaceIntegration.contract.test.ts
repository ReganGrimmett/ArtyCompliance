import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  governedRichTextToolbarProfiles,
} from './GovernedRichTextToolbarProfiles'

import toolbarSource
  from './GovernedRichTextToolbar.tsx?raw'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import extensionSource
  from './GovernedRichTextFindReplaceExtension.ts?raw'

import registrySource
  from './GovernedRichTextToolbarCommandRegistry.ts?raw'

describe(
  'Governed rich-text Find/Replace integration',
  () => {
    it(
      'adds findReplace to the canonical command vocabulary',
      () => {
        expect(
          registrySource,
        ).toContain(
          "| 'findReplace'",
        )
      },
    )

    it(
      'enables Find/Replace for Full Document',
      () => {
        expect(
          governedRichTextToolbarProfiles
            .fullDocument
            .commands,
        ).toContain(
          'findReplace',
        )
      },
    )

    it(
      'enables Find/Replace for Enterprise Narrative',
      () => {
        expect(
          governedRichTextToolbarProfiles
            .enterpriseNarrative
            .commands,
        ).toContain(
          'findReplace',
        )
      },
    )

    it(
      'keeps Compact Narrative Find/Replace disabled',
      () => {
        expect(
          governedRichTextToolbarProfiles
            .compactNarrative
            .commands,
        ).not.toContain(
          'findReplace',
        )
      },
    )

    it(
      'registers the transient Find/Replace extension in the canonical editor',
      () => {
        expect(
          editorSource,
        ).toContain(
          'createGovernedRichTextFindReplaceExtension({',
        )

        expect(
          editorSource,
        ).toContain(
          'findReplaceEnabled',
        )

        expect(
          extensionSource,
        ).toContain(
          'DecorationSet',
        )
      },
    )

    it(
      'routes editor-scoped Mod-f into the same Find/Replace surface',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "'Mod-f'",
        )

        expect(
          editorSource,
        ).toContain(
          'setFindReplaceOpen',
        )

        expect(
          editorSource,
        ).toContain(
          'findReplaceAuthoring.onRequestOpen',
        )
      },
    )

    it(
      'exposes Find and Replace through the existing More menu',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'findReplaceCommand.execute()',
        )

        expect(
          toolbarSource,
        ).toContain(
          'findReplaceOpen',
        )

        expect(
          toolbarSource,
        ).toContain(
          'onRequestFindReplace',
        )
      },
    )

    it(
      'renders the search surface inside the canonical editor boundary',
      () => {
        expect(
          editorSource,
        ).toContain(
          '{findReplaceAuthoring.surface}',
        )

        const surfaceIndex =
          editorSource.indexOf(
            '{findReplaceAuthoring.surface}',
          )

        const contentIndex =
          editorSource.indexOf(
            '<EditorContent',
          )

        expect(
          surfaceIndex,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          contentIndex,
        ).toBeGreaterThan(
          surfaceIndex,
        )
      },
    )

    it(
      'styles transient matches and current match without adding persisted schema vocabulary',
      () => {
        expect(
          editorSource,
        ).toContain(
          '.arty-governed-find-match',
        )

        expect(
          editorSource,
        ).toContain(
          '.arty-governed-find-current',
        )

        expect(
          editorSource,
        ).not.toContain(
          "name:\n      'artyFindMatch'",
        )
      },
    )

    it(
      'preserves one Find/Replace session through same-instance expanded editing',
      () => {
        expect(
          editorSource.match(
            /<GovernedRichTextEditorCore/g,
          ),
        ).toHaveLength(
          1,
        )

        expect(
          editorSource,
        ).toContain(
          'const [\n    findReplaceOpen,',
        )

        expect(
          editorSource,
        ).toContain(
          'open:\n        findReplaceOpen',
        )
      },
    )
  },
)
