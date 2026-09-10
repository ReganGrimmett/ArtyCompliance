import {
  describe,
  expect,
  it,
} from 'vitest'

import toolbarSource
  from './GovernedRichTextToolbar.tsx?raw'

import registrySource
  from './GovernedRichTextToolbarCommandRegistry.ts?raw'

describe(
  'Governed rich-text live toolbar registry integration',
  () => {
    it(
      'uses canonical registry metadata helpers',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'resolveGovernedRichTextCommandDefinition',
        )

        expect(
          toolbarSource,
        ).toContain(
          'function commandTooltip(',
        )
      },
    )

    it(
      'uses canonical registry capability requirements',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'function hasCommandCapability(',
        )

        expect(
          registrySource,
        ).toContain(
          'permissionRequirement:',
        )
      },
    )

    it(
      'binds all seventeen direct runtime commands',
      () => {
        for (
          const command
          of [
            'undoCommand',
            'redoCommand',
            'boldCommand',
            'italicCommand',
            'underlineCommand',
            'strikeCommand',
            'blockquoteCommand',
            'horizontalRuleCommand',
            'externalLinkCommand',
            'internalArtyLinkCommand',
            'artyReferenceCommand',
            'imageCommand',
            'attachmentCommand',
            'commentCommand',
            'findReplaceCommand',
            'clearFormattingCommand',
            'expandCommand',
          ]
        ) {
          expect(
            (
              toolbarSource.match(
                new RegExp(
                  command,
                  'g',
                ),
              ) ??
              []
            ).length,
          ).toBeGreaterThanOrEqual(
            2,
          )
        }
      },
    )

    it(
      'routes direct execution through typed runtime bindings',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'undoCommand.execute',
        )

        expect(
          toolbarSource,
        ).toContain(
          'boldCommand.execute',
        )

        expect(
          toolbarSource,
        ).toContain(
          'commentCommand.execute',
        )

        expect(
          toolbarSource,
        ).toContain(
          'clearFormattingCommand.execute',
        )
      },
    )

    it(
      'routes active state through runtime bindings',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'boldCommand.isActive()',
        )

        expect(
          toolbarSource,
        ).toContain(
          'externalLinkCommand.isActive()',
        )

        expect(
          toolbarSource,
        ).toContain(
          'commentCommand.isActive()',
        )

        expect(
          toolbarSource,
        ).toContain(
          'expandCommand.isActive()',
        )
      },
    )

    it(
      'routes direct enablement through runtime bindings',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          '!undoCommand.canExecute()',
        )

        expect(
          toolbarSource,
        ).toContain(
          '!imageCommand.canExecute()',
        )

        expect(
          toolbarSource,
        ).toContain(
          '!commentCommand.canExecute()',
        )

        expect(
          toolbarSource,
        ).toContain(
          '!expandCommand.canExecute()',
        )
      },
    )

    it(
      'uses registry capability guards for governed contexts',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'hasCommandCapability(',
        )

        for (
          const command
          of [
            'internalArtyLink',
            'artyReference',
            'image',
            'attachment',
            'comment',
            'expand',
          ]
        ) {
          expect(
            toolbarSource,
          ).toContain(
            command,
          )
        }
      },
    )

    it(
      'removes duplicated shortcut labels from direct JSX',
      () => {
        for (
          const stale
          of [
            'label="Undo (Ctrl+Z)"',
            'label="Redo (Ctrl+Y / Ctrl+Shift+Z)"',
            'label="Bold (Ctrl+B)"',
            'label="Italic (Ctrl+I)"',
            'label="Underline (Ctrl+U)"',
          ]
        ) {
          expect(
            toolbarSource,
          ).not.toContain(
            stale,
          )
        }
      },
    )

    it(
      'uses registry metadata for specialized toolbar commands',
      () => {
        for (
          const command
          of [
            "'textColor'",
            "'highlight'",
            "'bulletList'",
            "'orderedList'",
            "'table'",
            "'wordCount'",
          ]
        ) {
          expect(
            toolbarSource,
          ).toContain(
            command,
          )
        }
      },
    )

    it(
      'keeps parameterized command implementations specialized',
      () => {
        for (
          const marker
          of [
            'applyStyle(',
            'setTextStyleAttributes(',
            'applyAlignment(',
            'setBulletStyle(',
            'setNumberStyle(',
            'insertTable(',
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
      'preserves the two-row responsive toolbar',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'role="toolbar"',
        )

        expect(
          (
            toolbarSource.match(
              /overflowX:/g,
            ) ??
            []
          ).length,
        ).toBeGreaterThanOrEqual(
          2,
        )
      },
    )

    it(
      'keeps the registry outside persistence and APIs',
      () => {
        expect(
          registrySource,
        ).not.toContain(
          'apiClient',
        )

        expect(
          registrySource,
        ).not.toContain(
          'contentJson',
        )

        expect(
          toolbarSource,
        ).not.toContain(
          'apiClient',
        )
      },
    )
  },
)
