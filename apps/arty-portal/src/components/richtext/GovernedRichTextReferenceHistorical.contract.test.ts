import {
  describe,
  expect,
  it,
} from 'vitest'

import extensionSource
  from './GovernedRichTextReferenceExtension.ts?raw'

import resolutionSource
  from './GovernedRichTextReferenceResolution.ts?raw'

import contextualViewerSource
  from './GovernedRichTextReferenceContextualViewer.tsx?raw'

import navigationSource
  from './GovernedRichTextReferenceNavigation.ts?raw'

describe(
  'governed historical and broken rich-text references',
  () => {
    it(
      'tracks runtime resolution by stable object version and section identity',
      () => {
        for (
          const marker
          of [
            'targetObjectType',
            'targetObjectId',
            'targetVersionId',
            'targetSectionId',
          ]
        ) {
          expect(
            resolutionSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'never persists runtime resolved or broken state',
      () => {
        const attrsRegion =
          extensionSource.match(
            /function attrsFromTarget[\s\S]*?function targetFromElement/,
          )?.[0] ??
          ''

        expect(
          attrsRegion,
        ).not.toContain(
          'referenceState',
        )

        expect(
          attrsRegion,
        ).not.toContain(
          'resolvedDisplayLabel',
        )

        expect(
          attrsRegion,
        ).not.toContain(
          'broken',
        )

        expect(
          attrsRegion,
        ).not.toContain(
          'style.',
        )
      },
    )

    it(
      'marks failed reauthorization as broken without deleting the reference',
      () => {
        expect(
          contextualViewerSource,
        ).toContain(
          "'broken'",
        )

        expect(
          extensionSource,
        ).toContain(
          "'data-arty-reference-state'",
        )

        expect(
          extensionSource,
        ).toContain(
          "'aria-invalid'",
        )

        expect(
          extensionSource,
        ).not.toContain(
          'deleteRange(',
        )
      },
    )

    it(
      'clears runtime broken state after successful reauthorization',
      () => {
        expect(
          contextualViewerSource,
        ).toContain(
          "'resolved'",
        )

        expect(
          extensionSource,
        ).toContain(
          "removeAttribute(\n                        'data-arty-reference-state'",
        )

        expect(
          extensionSource,
        ).toContain(
          "removeProperty(\n                        'text-decoration-line'",
        )
      },
    )

    it(
      'visually distinguishes broken references using runtime-only DOM styles',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'element.style.cursor',
        )

        expect(
          extensionSource,
        ).toContain(
          "'help'",
        )

        expect(
          extensionSource,
        ).toContain(
          'element.style.opacity',
        )

        expect(
          extensionSource,
        ).toContain(
          "'0.68'",
        )

        expect(
          extensionSource,
        ).toContain(
          'element.style.textDecorationLine',
        )

        expect(
          extensionSource,
        ).toContain(
          "'line-through'",
        )

        expect(
          extensionSource,
        ).toContain(
          'element.style.textDecorationStyle',
        )

        expect(
          extensionSource,
        ).toContain(
          "'dashed'",
        )

        expect(
          extensionSource,
        ).toContain(
          'element.style.borderStyle',
        )
      },
    )

    it(
      'preserves pinned version navigation',
      () => {
        expect(
          navigationSource,
        ).toContain(
          'target.targetVersionId',
        )

        expect(
          navigationSource,
        ).toContain(
          'versionId=',
        )
      },
    )

    it(
      'preserves exact section identity',
      () => {
        expect(
          resolutionSource,
        ).toContain(
          'targetSectionId',
        )

        expect(
          extensionSource,
        ).toContain(
          'data-target-section-id',
        )
      },
    )

    it(
      'does not use browser URLs as historical identity',
      () => {
        expect(
          resolutionSource,
        ).not.toContain(
          'browserUrl',
        )

        expect(
          extensionSource,
        ).not.toContain(
          'browserUrl',
        )
      },
    )
  },
)
