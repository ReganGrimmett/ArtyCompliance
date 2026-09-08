import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource
  from '../../services/api/organizationArtifacts.ts?raw'

import previewTransportSource
  from '../../features/artifacts/services/organizationArtifactRichTextImagePreview.ts?raw'

import originalViewSource
  from '../../features/artifacts/services/organizationArtifactRichTextImageView.ts?raw'

import extensionSource
  from './GovernedRichTextImageExtension.ts?raw'

import lightboxSource
  from './GovernedRichTextImageLightbox.tsx?raw'

describe(
  'Governed rich-text high-resolution inline performance',
  () => {
    it(
      'exposes the optimized preview authorization route',
      () => {
        expect(
          apiSource,
        ).toContain(
          'OrganizationArtifactRichTextAssetPreviewAuthorization',
        )

        expect(
          apiSource,
        ).toContain(
          'authorizeOrganizationArtifactRichTextAssetPreview',
        )

        expect(
          apiSource,
        ).toContain(
          '/preview-authorization',
        )
      },
    )

    it(
      'retrieves only WebP optimized inline previews',
      () => {
        expect(
          previewTransportSource,
        ).toContain(
          "'image/webp'",
        )

        expect(
          previewTransportSource,
        ).toContain(
          'authorizeOrganizationArtifactRichTextAssetPreview',
        )

        expect(
          previewTransportSource,
        ).toContain(
          "method:\n          'GET'",
        )

        expect(
          previewTransportSource,
        ).toContain(
          "credentials:\n          'omit'",
        )

        expect(
          previewTransportSource,
        ).toContain(
          "redirect:\n          'error'",
        )
      },
    )

    it(
      'verifies optimized preview integrity in the browser',
      () => {
        expect(
          previewTransportSource,
        ).toContain(
          "crypto.subtle.digest",
        )

        expect(
          previewTransportSource,
        ).toContain(
          "'SHA-256'",
        )

        expect(
          previewTransportSource,
        ).toContain(
          'actualSha256',
        )

        expect(
          previewTransportSource,
        ).toContain(
          'expectedSha256',
        )
      },
    )

    it(
      'does not request inline previews until they approach the viewport',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'IntersectionObserver',
        )

        expect(
          extensionSource,
        ).toContain(
          "rootMargin:\n                  '600px 0px'",
        )

        expect(
          extensionSource,
        ).toContain(
          'entry.isIntersecting',
        )

        expect(
          extensionSource,
        ).toContain(
          'observer.observe(',
        )

        expect(
          extensionSource,
        ).toContain(
          'observer?.disconnect()',
        )
      },
    )

    it(
      'uses optimized preview transport for inline node rendering',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'loadOrganizationArtifactRichTextImagePreview',
        )

        expect(
          extensionSource,
        ).not.toContain(
          'loadOrganizationArtifactRichTextImageBlob',
        )

        expect(
          extensionSource,
        ).toContain(
          'preview.blob',
        )

        expect(
          extensionSource,
        ).toContain(
          'preview.width',
        )

        expect(
          extensionSource,
        ).toContain(
          'preview.height',
        )
      },
    )

    it(
      'retains the original governed asset for full resolution inspection',
      () => {
        expect(
          originalViewSource,
        ).toContain(
          'authorizeOrganizationArtifactRichTextAssetView',
        )

        expect(
          lightboxSource,
        ).toContain(
          'loadOrganizationArtifactRichTextImageBlob',
        )

        expect(
          lightboxSource,
        ).not.toContain(
          'loadOrganizationArtifactRichTextImagePreview',
        )
      },
    )

    it(
      'keeps signed preview URLs outside rich-text persistence',
      () => {
        expect(
          extensionSource,
        ).not.toContain(
          'downloadUri',
        )

        expect(
          extensionSource,
        ).not.toContain(
          'previewStorageObjectKey',
        )

        expect(
          extensionSource,
        ).toContain(
          'assetId',
        )
      },
    )

    it(
      'preserves browser-level lazy image decoding as a second performance boundary',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "image.loading =\n          'lazy'",
        )

        expect(
          extensionSource,
        ).toContain(
          "image.decoding =\n          'async'",
        )
      },
    )
  },
)
