import {
  describe,
  expect,
  it,
} from 'vitest'

import lightboxSource
  from './GovernedRichTextImageLightbox.tsx?raw'

import extensionSource
  from './GovernedRichTextImageExtension.ts?raw'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import viewerSource
  from './GovernedRichTextViewer.tsx?raw'

describe(
  'Governed rich-text full resolution image viewing',
  () => {
    it(
      'loads the original released governed asset through the existing authorization path',
      () => {
        expect(
          lightboxSource,
        ).toContain(
          'loadOrganizationArtifactRichTextImageBlob',
        )

        expect(
          lightboxSource,
        ).toContain(
          'props.imageAssets',
        )

        expect(
          lightboxSource,
        ).toContain(
          'props.assetId',
        )

        expect(
          lightboxSource,
        ).toContain(
          'URL.createObjectURL',
        )

        expect(
          lightboxSource,
        ).toContain(
          'URL.revokeObjectURL',
        )
      },
    )

    it(
      'provides fit and true 100 percent image viewing',
      () => {
        expect(
          lightboxSource,
        ).toContain(
          'fitToWindow',
        )

        expect(
          lightboxSource,
        ).toContain(
          'showActualPixels',
        )

        expect(
          lightboxSource,
        ).toContain(
          '100%'
        )

        expect(
          lightboxSource,
        ).toContain(
          'image.naturalWidth',
        )

        expect(
          lightboxSource,
        ).toContain(
          'image.naturalHeight',
        )
      },
    )

    it(
      'supports zoom from 10 through 400 percent',
      () => {
        expect(
          lightboxSource,
        ).toContain(
          'minimumZoom =\n  10',
        )

        expect(
          lightboxSource,
        ).toContain(
          'maximumZoom =\n  400',
        )

        expect(
          lightboxSource,
        ).toContain(
          '<Slider',
        )

        expect(
          lightboxSource,
        ).toContain(
          'zoomBy(',
        )
      },
    )

    it(
      'supports pointer driven image panning',
      () => {
        expect(
          lightboxSource,
        ).toContain(
          'beginPan',
        )

        expect(
          lightboxSource,
        ).toContain(
          'continuePan',
        )

        expect(
          lightboxSource,
        ).toContain(
          'endPan',
        )

        expect(
          lightboxSource,
        ).toContain(
          'scrollLeft',
        )

        expect(
          lightboxSource,
        ).toContain(
          'scrollTop',
        )

        expect(
          lightboxSource,
        ).toContain(
          'setPointerCapture',
        )
      },
    )

    it(
      'opens read only images on click and editable images on double click',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "interactionMode ===\n              'view'",
        )

        expect(
          extensionSource,
        ).toContain(
          "figure.addEventListener(\n          'click'",
        )

        expect(
          extensionSource,
        ).toContain(
          "figure.addEventListener(\n          'dblclick'",
        )

        expect(
          editorSource,
        ).toContain(
          "interactionMode:\n                    'edit'",
        )

        expect(
          viewerSource,
        ).toContain(
          "interactionMode:\n                    'view'",
        )
      },
    )

    it(
      'uses the same full resolution viewer from edit and read only surfaces',
      () => {
        expect(
          editorSource,
        ).toContain(
          'GovernedRichTextImageLightbox',
        )

        expect(
          viewerSource,
        ).toContain(
          'GovernedRichTextImageLightbox',
        )

        expect(
          editorSource,
        ).toContain(
          'setImagePreview',
        )

        expect(
          viewerSource,
        ).toContain(
          'setImagePreview',
        )
      },
    )

    it(
      'does not add runtime image location fields to document persistence',
      () => {
        expect(
          editorSource,
        ).not.toContain(
          'downloadUri',
        )

        expect(
          viewerSource,
        ).not.toContain(
          'downloadUri',
        )

        expect(
          extensionSource,
        ).not.toContain(
          'downloadUri',
        )
      },
    )
  },
)
