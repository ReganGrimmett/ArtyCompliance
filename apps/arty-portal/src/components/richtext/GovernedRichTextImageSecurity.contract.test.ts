import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource
  from '../../services/api/organizationArtifacts.ts?raw'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import extensionSource
  from './GovernedRichTextImageExtension.ts?raw'

import originalViewSource
  from '../../features/artifacts/services/organizationArtifactRichTextImageView.ts?raw'

import previewViewSource
  from '../../features/artifacts/services/organizationArtifactRichTextImagePreview.ts?raw'

import uploadSource
  from '../../features/artifacts/services/organizationArtifactRichTextImageUpload.ts?raw'

describe(
  'Governed rich-text image security contracts',
  () => {
    it(
      'keeps API and signed object-storage transports separate',
      () => {
        expect(
          originalViewSource,
        ).toContain(
          "credentials:\n          'omit'",
        )

        expect(
          previewViewSource,
        ).toContain(
          "credentials:\n          'omit'",
        )

        expect(
          uploadSource,
        ).toContain(
          "credentials:\n          'omit'",
        )

        expect(
          originalViewSource,
        ).not.toContain(
          'apiClient',
        )

        expect(
          previewViewSource,
        ).not.toContain(
          'apiClient',
        )
      },
    )

    it(
      'rejects privileged storage headers in all browser storage transports',
      () => {
        for (
          const source
          of [
            originalViewSource,
            previewViewSource,
            uploadSource,
          ]
        ) {
          expect(
            source,
          ).toContain(
            "'authorization'",
          )

          expect(
            source,
          ).toContain(
            "'cookie'",
          )

          expect(
            source,
          ).toContain(
            "'proxy-authorization'",
          )
        }
      },
    )

    it(
      'persists stable media identity instead of signed URLs or storage keys',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "'data-asset-id'",
        )

        expect(
          extensionSource,
        ).not.toContain(
          'downloadUri',
        )

        expect(
          extensionSource,
        ).not.toContain(
          'PreviewStorageObjectKey',
        )

        expect(
          editorSource,
        ).not.toContain(
          'downloadUri',
        )

        expect(
          editorSource,
        ).toContain(
          'released.assetId',
        )
      },
    )

    it(
      'uses optimized previews inline and originals only for explicit full-resolution viewing',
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
          originalViewSource,
        ).toContain(
          'authorizeOrganizationArtifactRichTextAssetView',
        )

        expect(
          previewViewSource,
        ).toContain(
          'authorizeOrganizationArtifactRichTextAssetPreview',
        )
      },
    )

    it(
      'does not hard code deployment-specific image byte limits in the browser',
      () => {
        for (
          const source
          of [
            editorSource,
            uploadSource,
          ]
        ) {
          expect(
            source,
          ).not.toContain(
            '50 * 1024 * 1024',
          )

          expect(
            source,
          ).not.toContain(
            '8 * 1024 * 1024',
          )
        }
      },
    )

    it(
      'exposes only scoped Artifact media API routes',
      () => {
        expect(
          apiSource,
        ).toContain(
          'organizationArtifactRichTextAssetRoute',
        )

        expect(
          apiSource,
        ).toContain(
          '/rich-text-assets',
        )

        expect(
          apiSource,
        ).toContain(
          '/view-authorization',
        )

        expect(
          apiSource,
        ).toContain(
          '/preview-authorization',
        )
      },
    )
  },
)
