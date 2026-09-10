import {
  describe,
  expect,
  it,
} from 'vitest'

import extensionSource
  from './GovernedRichTextImageExtension.ts?raw'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import viewerSource
  from './GovernedRichTextViewer.tsx?raw'

import previewTransportSource
  from '../../features/artifacts/services/organizationArtifactRichTextImagePreview.ts?raw'

import workspaceSource
  from '../../features/artifacts/components/workspace/ArtifactDetailsRichTextWorkspace.tsx?raw'

import overviewSource
  from '../../features/artifacts/components/workspace/ArtifactWorkspaceOverview.tsx?raw'

import assessmentObjectiveSource
  from '../../features/assessments/components/workspace/AssessmentObjectiveRichTextEditor.tsx?raw'

describe(
  'Governed rich-text image integration',
  () => {
    it(
      'defines stable governed image identity and presentation metadata',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "name:\n      'governedImage'",
        )

        for (
          const marker
          of [
            'assetId:',
            'alt:',
            'widthPct:',
            'alignment:',
            "'data-asset-id'",
            "'data-width-pct'",
            "'data-alignment'",
          ]
        ) {
          expect(
            extensionSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'does not serialize a signed image source',
      () => {
        const renderStart =
          extensionSource.indexOf(
            'renderHTML({',
          )

        const nodeViewStart =
          extensionSource.indexOf(
            'addNodeView()',
          )

        expect(
          renderStart,
        ).toBeGreaterThan(
          -1,
        )

        expect(
          nodeViewStart,
        ).toBeGreaterThan(
          renderStart,
        )

        expect(
          extensionSource.slice(
            renderStart,
            nodeViewStart,
          ),
        ).not.toContain(
          'src',
        )
      },
    )

    it(
      'uses ephemeral optimized previews after governed preview authorization',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'loadOrganizationArtifactRichTextImagePreview',
        )

        expect(
          extensionSource,
        ).toContain(
          'URL.createObjectURL',
        )

        expect(
          extensionSource,
        ).toContain(
          'URL.revokeObjectURL',
        )

        expect(
          previewTransportSource,
        ).toContain(
          'authorizeOrganizationArtifactRichTextAssetPreview',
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

        expect(
          previewTransportSource,
        ).toContain(
          "'authorization'",
        )

        expect(
          previewTransportSource,
        ).toContain(
          "'proxy-authorization'",
        )
      },
    )

    it(
      'inserts only security released image assets',
      () => {
        expect(
          editorSource,
        ).toContain(
          'waitForOrganizationArtifactRichTextImageSecurityRelease',
        )

        expect(
          editorSource,
        ).toContain(
          "released.status !==\n            'Released'",
        )

        expect(
          editorSource,
        ).toContain(
          "type:\n                'governedImage'",
        )

        expect(
          editorSource,
        ).toContain(
          'released.assetId',
        )
      },
    )

    it(
      'supports multiple PNG JPEG and WebP screenshots',
      () => {
        expect(
          editorSource,
        ).toContain(
          'multiple',
        )

        expect(
          editorSource,
        ).toContain(
          'image/png,image/jpeg,image/webp',
        )

        expect(
          editorSource,
        ).toContain(
          'Upload New Image',
        )

        expect(
          editorSource,
        ).not.toContain(
          '50 * 1024 * 1024',
        )
      },
    )

    it(
      'keeps transient upload and security state outside document JSON',
      () => {
        expect(
          editorSource,
        ).toContain(
          'imageUploadState',
        )

        expect(
          editorSource,
        ).toContain(
          'Governed image security processing',
        )

        expect(
          editorSource,
        ).toContain(
          'currentEditor.getJSON()',
        )

        expect(
          editorSource,
        ).not.toContain(
          'downloadUri',
        )
      },
    )

    it(
      'enables governed images only for explicit Artifact media contexts',
      () => {
        expect(
          editorSource,
        ).toContain(
          'imageAssets?',
        )

        expect(
          viewerSource,
        ).toContain(
          'imageAssets?',
        )

        expect(
          assessmentObjectiveSource,
        ).not.toContain(
          'imageAssets',
        )
      },
    )

    it(
      'scopes Artifact Details media to the exact organization and Artifact',
      () => {
        expect(
          workspaceSource.match(
            /imageAssets=\{\{/g,
          ),
        ).toHaveLength(
          6,
        )

        expect(
          workspaceSource.match(
            /imageAssets=\{\{\s*organizationId:\s*organizationId,\s*artifactId:\s*artifact\.artifactId,\s*\}\}/g,
          ),
        ).toHaveLength(
          6,
        )

        expect(
          workspaceSource,
        ).toContain(
          'artifact.artifactId',
        )
      },
    )

    it(
      'renders all three Artifact narrative fields through governed viewers',
      () => {
        expect(
          overviewSource,
        ).toContain(
          '?.description',
        )

        expect(
          overviewSource,
        ).toContain(
          '?.collectionInstructions',
        )

        expect(
          overviewSource,
        ).toContain(
          '?.reviewerGuidance',
        )

        expect(
          overviewSource,
        ).toContain(
          'artifact.ownerOrganizationId',
        )
      },
    )
  },
)
