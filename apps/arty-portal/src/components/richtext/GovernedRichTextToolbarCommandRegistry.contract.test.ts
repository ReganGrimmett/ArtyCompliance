import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  bindGovernedRichTextToolbarCommand,
  governedRichTextToolbarCommandOrder,
  governedRichTextToolbarCommandRegistry,
  resolveGovernedRichTextCommandsForProfile,
} from './GovernedRichTextToolbarCommandRegistry'

import profilesSource
  from './GovernedRichTextToolbarProfiles.ts?raw'

import registrySource
  from './GovernedRichTextToolbarCommandRegistry.ts?raw'

describe(
  'Governed rich-text toolbar command registry',
  () => {
    it(
      'defines one registry entry for every canonical command id',
      () => {
        expect(
          governedRichTextToolbarCommandOrder,
        ).toHaveLength(
          28,
        )

        expect(
          Object.keys(
            governedRichTextToolbarCommandRegistry,
          ),
        ).toHaveLength(
          28,
        )
      },
    )

    it(
      'keeps command order unique and deterministic',
      () => {
        expect(
          new Set(
            governedRichTextToolbarCommandOrder,
          ).size,
        ).toBe(
          governedRichTextToolbarCommandOrder.length,
        )
      },
    )

    it(
      'defines the required enterprise command metadata',
      () => {
        for (
          const command
          of Object.values(
            governedRichTextToolbarCommandRegistry,
          )
        ) {
          expect(
            command.id,
          ).toBeTruthy()

          expect(
            command.label,
          ).toBeTruthy()

          expect(
            command.icon,
          ).toBeTruthy()

          expect(
            command.group,
          ).toBeTruthy()

          expect(
            command.tooltip,
          ).toBeTruthy()

          expect(
            command.supportedProfiles.length,
          ).toBeGreaterThan(
            0,
          )

          expect(
            command.permissionRequirement,
          ).toBeTruthy()
        }
      },
    )

    it(
      'uses the required logical toolbar group vocabulary',
      () => {
        const groups =
          new Set(
            Object.values(
              governedRichTextToolbarCommandRegistry,
            ).map(
              command =>
                command.group,
            ),
          )

        for (
          const group
          of [
            'history',
            'typography',
            'emphasis',
            'color',
            'alignment',
            'lists',
            'indent',
            'structure',
            'links',
            'media',
            'editing',
            'workspace',
          ]
        ) {
          expect(
            groups.has(
              group as never,
            ),
          ).toBe(
            true,
          )
        }
      },
    )

    it(
      'preserves the 28-command Full Document profile',
      () => {
        expect(
          resolveGovernedRichTextCommandsForProfile(
            'fullDocument',
          ),
        ).toHaveLength(
          28,
        )
      },
    )

    it(
      'preserves the 28-command Enterprise Narrative profile',
      () => {
        expect(
          resolveGovernedRichTextCommandsForProfile(
            'enterpriseNarrative',
          ),
        ).toHaveLength(
          28,
        )
      },
    )

    it(
      'preserves the compact 13-command profile',
      () => {
        expect(
          resolveGovernedRichTextCommandsForProfile(
            'compactNarrative',
          ),
        ).toEqual([
          'undo',
          'redo',
          'bold',
          'italic',
          'underline',
          'bulletList',
          'orderedList',
          'indent',
          'externalLink',
          'internalArtyLink',
          'artyReference',
          'clearFormatting',
          'expand',
        ])
      },
    )

    it(
      'keeps collaboration and media out of Compact Narrative',
      () => {
        const compact =
          resolveGovernedRichTextCommandsForProfile(
            'compactNarrative',
          )

        for (
          const command
          of [
            'image',
            'attachment',
            'comment',
            'findReplace',
            'table',
          ]
        ) {
          expect(
            compact,
          ).not.toContain(
            command,
          )
        }
      },
    )

    it(
      'assigns contextual capability requirements to governed commands',
      () => {
        expect(
          governedRichTextToolbarCommandRegistry
            .internalArtyLink
            .permissionRequirement,
        ).toBe(
          'referenceContext',
        )

        expect(
          governedRichTextToolbarCommandRegistry
            .artyReference
            .permissionRequirement,
        ).toBe(
          'referenceContext',
        )

        expect(
          governedRichTextToolbarCommandRegistry
            .image
            .permissionRequirement,
        ).toBe(
          'imageAssets',
        )

        expect(
          governedRichTextToolbarCommandRegistry
            .attachment
            .permissionRequirement,
        ).toBe(
          'attachmentAssets',
        )

        expect(
          governedRichTextToolbarCommandRegistry
            .comment
            .permissionRequirement,
        ).toBe(
          'commentContext',
        )
      },
    )

    it(
      'records canonical keyboard shortcuts as command metadata',
      () => {
        expect(
          governedRichTextToolbarCommandRegistry
            .undo
            .shortcut,
        ).toBe(
          'Ctrl+Z',
        )

        expect(
          governedRichTextToolbarCommandRegistry
            .bold
            .shortcut,
        ).toBe(
          'Ctrl+B',
        )

        expect(
          governedRichTextToolbarCommandRegistry
            .findReplace
            .shortcut,
        ).toBe(
          'Ctrl+F',
        )
      },
    )

    it(
      'provides typed runtime active availability and execution bindings',
      () => {
        const command =
          bindGovernedRichTextToolbarCommand(
            'bold',
            {
              isActive:
                () =>
                  true,

              canExecute:
                () =>
                  true,

              execute:
                () =>
                  undefined,
            },
          )

        expect(
          command.isActive(),
        ).toBe(
          true,
        )

        expect(
          command.canExecute(),
        ).toBe(
          true,
        )

        expect(
          typeof command.execute,
        ).toBe(
          'function',
        )
      },
    )

    it(
      'derives toolbar profiles from the canonical registry',
      () => {
        expect(
          profilesSource,
        ).toContain(
          'resolveGovernedRichTextCommandsForProfile(',
        )

        expect(
          profilesSource,
        ).not.toContain(
          'const fullDocumentCommands:',
        )

        expect(
          profilesSource,
        ).not.toContain(
          'const enterpriseNarrativeCommands:',
        )
      },
    )

    it(
      're-exports canonical command and profile types for existing consumers',
      () => {
        expect(
          profilesSource,
        ).toContain(
          'export type {',
        )

        expect(
          profilesSource,
        ).toContain(
          'GovernedRichTextCommandId',
        )

        expect(
          profilesSource,
        ).toContain(
          'GovernedRichTextToolbarProfileId',
        )
      },
    )

    it(
      'keeps registry metadata independent from editor persistence and APIs',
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
          registrySource,
        ).not.toContain(
          'GovernedRichTextEditor',
        )
      },
    )
  },
)
