import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  organizationArtifactRichTextAssetBase,
  organizationArtifactRichTextAssetRoute,
} from '../../../services/api/organizationArtifacts'

import apiSource
  from '../../../services/api/organizationArtifacts.ts?raw'

import transportSource
  from './organizationArtifactRichTextImageUpload.ts?raw'

describe(
  'Organization Artifact governed rich-text image transport',
  () => {
    it(
      'uses the canonical Organization Artifact media route',
      () => {
        expect(
          organizationArtifactRichTextAssetBase(
            'org-1',
            'artifact-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/library/artifact-1/rich-text-assets',
        )

        expect(
          organizationArtifactRichTextAssetRoute(
            'org-1',
            'artifact-1',
            'asset-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/library/artifact-1/rich-text-assets/asset-1',
        )
      },
    )

    it(
      'exposes the complete governed media lifecycle API',
      () => {
        for (
          const marker
          of [
            'startOrganizationArtifactRichTextAsset',
            'authorizeOrganizationArtifactRichTextAssetPart',
            'completeOrganizationArtifactRichTextAssetPart',
            'completeOrganizationArtifactRichTextAsset',
            'retryOrganizationArtifactRichTextAssetScan',
            'refreshOrganizationArtifactRichTextAssetScan',
            'authorizeOrganizationArtifactRichTextAssetView',
            'abortOrganizationArtifactRichTextAsset',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'hashes the original and each multipart upload segment',
      () => {
        expect(
          transportSource,
        ).toContain(
          "crypto.subtle.digest",
        )

        expect(
          transportSource,
        ).toContain(
          "'SHA-256'",
        )

        expect(
          transportSource,
        ).toContain(
          'file.slice(',
        )

        expect(
          transportSource,
        ).toContain(
          'sha256Hex(',
        )
      },
    )

    it(
      'uploads signed storage parts without Arty credentials',
      () => {
        expect(
          transportSource,
        ).toContain(
          "method:\n          'PUT'",
        )

        expect(
          transportSource,
        ).toContain(
          "credentials:\n          'omit'",
        )

        expect(
          transportSource,
        ).toContain(
          "redirect:\n          'error'",
        )

        expect(
          transportSource,
        ).toContain(
          "'authorization'",
        )

        expect(
          transportSource,
        ).toContain(
          "'proxy-authorization'",
        )

        expect(
          transportSource,
        ).toContain(
          ".get(\n        'ETag'",
        )

        expect(
          transportSource,
        ).not.toContain(
          "import {\n  apiClient",
        )
      },
    )

    it(
      'uses the server multipart plan instead of hard coding image part sizes',
      () => {
        expect(
          transportSource,
        ).toContain(
          'asset.partSizeBytes',
        )

        expect(
          transportSource,
        ).toContain(
          'asset.partCount',
        )

        expect(
          transportSource,
        ).not.toContain(
          '50 * 1024 * 1024',
        )

        expect(
          transportSource,
        ).not.toContain(
          '8 * 1024 * 1024',
        )
      },
    )

    it(
      'does not insert or persist a storage URL as rich-text content',
      () => {
        expect(
          transportSource,
        ).not.toContain(
          'src:',
        )

        expect(
          transportSource,
        ).not.toContain(
          'contentJson:',
        )

        expect(
          transportSource,
        ).toContain(
          'asset.assetId',
        )
      },
    )

    it(
      'supports fail-closed quarantine and scan refresh behavior',
      () => {
        expect(
          transportSource,
        ).toContain(
          "'quarantined'",
        )

        expect(
          transportSource,
        ).toContain(
          "'scanning'",
        )

        expect(
          transportSource,
        ).toContain(
          'refreshOrganizationArtifactRichTextAssetScan',
        )

        expect(
          transportSource,
        ).toContain(
          "current.scanStatus ===\n        'Error'",
        )
      },
    )
  },
)
