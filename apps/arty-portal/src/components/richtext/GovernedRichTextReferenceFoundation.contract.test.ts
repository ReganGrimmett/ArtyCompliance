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

import registrySource
  from './GovernedRichTextToolbarCommandRegistry.ts?raw'

import extensionSource
  from './GovernedRichTextReferenceExtension.ts?raw'

import pickerSource
  from './GovernedRichTextReferencePicker.tsx?raw'

describe(
  'canonical governed Arty rich-text references',
  () => {
    it(
      'stores stable object version and section identities rather than browser URLs',
      () => {
        for (
          const marker
          of [
            'targetObjectType',
            'targetObjectId',
            'targetVersionId',
            'targetSectionId',
            'displayLabel',
          ]
        ) {
          expect(
            extensionSource,
          ).toContain(
            marker,
          )
        }

        expect(
          extensionSource,
        ).not.toContain(
          'browserUrl',
        )
      },
    )

    it(
      'uses separate inline mention and internal link semantics',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "name:\n        'artyReference'",
        )

        expect(
          extensionSource,
        ).toContain(
          "name:\n        'artyInternalLink'",
        )

        expect(
          extensionSource,
        ).toContain(
          "group:\n        'inline'",
        )

        expect(
          extensionSource,
        ).toContain(
          'Mark.create({',
        )
      },
    )

    it(
      'exposes both commands in canonical toolbar profiles',
      () => {
        expect(
          registrySource,
        ).toContain(
          "'internalArtyLink'",
        )

        expect(
          registrySource,
        ).toContain(
          "'artyReference'",
        )

        expect(
          toolbarSource,
        ).toContain(
          'internalArtyLinkCommand.execute',
        )

        expect(
          toolbarSource,
        ).toContain(
          'artyReferenceCommand.execute',
        )
      },
    )

    it(
      'does not expose internal-reference controls without an authorized context',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'referenceEnabled',
        )

        expect(
          editorSource,
        ).toContain(
          'Boolean(\n            referenceContext',
        )
      },
    )

    it(
      'provides permission-aware search callback boundaries',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'searchTargets:',
        )

        expect(
          extensionSource,
        ).toContain(
          'recentTargets?:',
        )

        expect(
          pickerSource,
        ).toContain(
          '.searchTargets(',
        )

        expect(
          pickerSource,
        ).toMatch(
          /\.recentTargets!?\s*\(/,
        )
      },
    )

    it(
      'supports typed categories and current Assessment prioritization',
      () => {
        for (
          const marker
          of [
            'Documents',
            'Artifacts',
            'Requirements',
            'Objectives',
            'Assessments',
            'Findings',
            'Tasks',
            'currentAssessmentId',
          ]
        ) {
          expect(
            pickerSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'inserts mentions and selected-text internal links through the same target model',
      () => {
        expect(
          editorSource,
        ).toContain(
          "type:\n            'artyReference'",
        )

        expect(
          editorSource,
        ).toContain(
          "type:\n                  'artyInternalLink'",
        )

        expect(
          editorSource,
        ).toContain(
          ".setMark(\n            'artyInternalLink'",
        )
      },
    )

    it(
      'uses the same reference extension in edit and read-only rendering',
      () => {
        expect(
          editorSource,
        ).toContain(
          'createGovernedRichTextReferenceExtensions',
        )

        expect(
          viewerSource,
        ).toContain(
          'createGovernedRichTextReferenceExtensions',
        )

        expect(
          viewerSource,
        ).toContain(
          '? createGovernedRichTextReferenceExtensions({',
        )

        expect(
          viewerSource,
        ).toContain(
          "interactionMode:\n                  'view'",
        )

        expect(
          extensionSource,
        ).toContain(
          "interactionMode ===\n                  'view'",
        )
      },
    )

    it(
      'renders visually distinctive Arty references',
      () => {
        expect(
          editorSource,
        ).toContain(
          '[data-arty-reference-runtime="true"]',
        )

        expect(
          viewerSource,
        ).toContain(
          '[data-arty-internal-link="true"]',
        )

        expect(
          extensionSource,
        ).toContain(
          '`@${cleanLabel(',
        )
      },
    )
  },
)
