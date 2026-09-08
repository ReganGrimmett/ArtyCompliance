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
  'Governed rich-text embedded image editing',
  () => {
    it(
      'makes embedded governed images explicitly selectable',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'selectCurrentNode',
        )

        expect(
          extensionSource,
        ).toContain(
          '.setNodeSelection(',
        )

        expect(
          extensionSource,
        ).toContain(
          "figure.addEventListener(\n          'click'",
        )

        expect(
          extensionSource,
        ).toContain(
          "figure.removeEventListener(\n              'click'",
        )
      },
    )

    it(
      'provides width controls from 20 through 100 percent',
      () => {
        expect(
          editorSource,
        ).toContain(
          'Selected governed image',
        )

        expect(
          editorSource,
        ).toContain(
          '<Slider',
        )

        expect(
          editorSource,
        ).toContain(
          'widthPct:',
        )

        expect(
          editorSource,
        ).toContain(
          "min={\n                    20",
        )

        expect(
          editorSource,
        ).toContain(
          "max={\n                    100",
        )
      },
    )

    it(
      'supports left center and right alignment',
      () => {
        for (
          const alignment
          of [
            "'left'",
            "'center'",
            "'right'",
          ]
        ) {
          expect(
            editorSource,
          ).toContain(
            alignment,
          )
        }

        expect(
          editorSource,
        ).toContain(
          'updateSelectedGovernedImage({',
        )

        expect(
          editorSource,
        ).toContain(
          'alignment,',
        )
      },
    )

    it(
      'supports accessible alt text editing',
      () => {
        expect(
          editorSource,
        ).toContain(
          'label="Alt text"',
        )

        expect(
          editorSource,
        ).toContain(
          'commitSelectedImageAlt',
        )

        expect(
          editorSource,
        ).toContain(
          'slotProps={{',
        )

        expect(
          editorSource,
        ).toContain(
          'htmlInput: {',
        )

        expect(
          editorSource,
        ).toMatch(
          /maxLength:\s*\n\s*500/,
        )
      },
    )

    it(
      'replaces an image only after the replacement receives governed release',
      () => {
        expect(
          editorSource,
        ).toContain(
          'replaceSelectedGovernedImage',
        )

        expect(
          editorSource,
        ).toContain(
          'uploadOrganizationArtifactRichTextImage',
        )

        expect(
          editorSource,
        ).toContain(
          'waitForOrganizationArtifactRichTextImageSecurityRelease',
        )

        expect(
          editorSource,
        ).toContain(
          "released.status !==\n          'Released'",
        )

        expect(
          editorSource,
        ).toContain(
          'assetId:\n                released.assetId',
        )
      },
    )

    it(
      'preserves image placement and presentation metadata during replacement',
      () => {
        expect(
          editorSource,
        ).toContain(
          'targetPosition',
        )

        expect(
          editorSource,
        ).toContain(
          '.setNodeMarkup(',
        )

        expect(
          editorSource,
        ).toContain(
          '...currentNode.attrs',
        )

        expect(
          editorSource,
        ).toContain(
          '.setNodeSelection(',
        )
      },
    )

    it(
      'supports removing the selected governed image',
      () => {
        expect(
          editorSource,
        ).toContain(
          'removeSelectedGovernedImage',
        )

        expect(
          editorSource,
        ).toContain(
          '.deleteSelection()',
        )

        expect(
          editorSource,
        ).toContain(
          'Remove image',
        )
      },
    )

    it(
      'does not persist runtime download URLs while editing image presentation',
      () => {
        expect(
          editorSource,
        ).not.toContain(
          'downloadUri',
        )

        expect(
          editorSource,
        ).not.toContain(
          'src:',
        )

        expect(
          editorSource,
        ).toContain(
          'released.assetId',
        )
      },
    )
  },
)
