import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import uploadSource
  from '../../features/artifacts/services/organizationArtifactRichTextImageUpload.ts?raw'

describe(
  'Governed rich-text clipboard image paste',
  () => {
    it(
      'intercepts paste through the Tiptap editor boundary',
      () => {
        expect(
          editorSource,
        ).toContain(
          'handlePaste:',
        )

        expect(
          editorSource,
        ).toContain(
          'extractGovernedImagePasteFiles',
        )
      },
    )

    it(
      'leaves plain text to the editor while governing HTML before schema parsing',
      () => {
        expect(
          editorSource,
        ).toContain(
          "pastedImages.length ===\n            0",
        )

        expect(
          editorSource,
        ).toContain(
          'return false',
        )

        expect(
          editorSource,
        ).toContain(
          'createGovernedRichTextPasteNormalizationExtension()',
        )

        expect(
          editorSource,
        ).not.toContain(
          'clipboardData.getData(',
        )
      },
    )

    it(
      'requires an explicit Artifact image context and editable editor',
      () => {
        const handlePasteIndex =
          editorSource.indexOf(
            'handlePaste:',
          )

        const onUpdateIndex =
          editorSource.indexOf(
            'onUpdate:',
            handlePasteIndex,
          )

        const region =
          editorSource.slice(
            handlePasteIndex,
            onUpdateIndex,
          )

        expect(
          region,
        ).toContain(
          'disabled ||',
        )

        expect(
          region,
        ).toContain(
          '!imageAssets',
        )
      },
    )

    it(
      'accepts clipboard binary file items rather than parsing HTML image URLs',
      () => {
        expect(
          editorSource,
        ).toContain(
          "item.kind ===\n            'file'",
        )

        expect(
          editorSource,
        ).toContain(
          'item.getAsFile()',
        )

        const helperStart =
          editorSource.indexOf(
            'function extractGovernedImagePasteFiles',
          )

        const helperEnd =
          editorSource.indexOf(
            'export type GovernedRichTextDocument',
            helperStart,
          )

        const region =
          editorSource.slice(
            helperStart,
            helperEnd,
          )

        expect(
          region,
        ).not.toContain(
          "'text/html'",
        )

        expect(
          region,
        ).not.toContain(
          'DOMParser',
        )

        expect(
          region,
        ).not.toContain(
          'data:image',
        )
      },
    )

    it(
      'supports only PNG JPEG and WebP through one canonical allow-list',
      () => {
        expect(
          editorSource,
        ).toContain(
          'const governedImageContentTypes =',
        )

        for (
          const contentType
          of [
            "'image/png'",
            "'image/jpeg'",
            "'image/webp'",
          ]
        ) {
          expect(
            editorSource,
          ).toContain(
            contentType,
          )
        }

        expect(
          editorSource,
        ).toContain(
          'governedImageContentTypes.has(',
        )
      },
    )

    it(
      'blocks native browser image insertion once image binary content is detected',
      () => {
        const handlePasteIndex =
          editorSource.indexOf(
            'handlePaste:',
          )

        const onUpdateIndex =
          editorSource.indexOf(
            'onUpdate:',
            handlePasteIndex,
          )

        const region =
          editorSource.slice(
            handlePasteIndex,
            onUpdateIndex,
          )

        expect(
          region,
        ).toContain(
          'event.preventDefault()',
        )

        expect(
          region,
        ).toContain(
          'return true',
        )
      },
    )

    it(
      'routes pasted files through the same uploadImages path as file input',
      () => {
        expect(
          editorSource,
        ).toContain(
          'void uploadImages(\n            pastedImages,',
        )

        expect(
          editorSource,
        ).toContain(
          'void uploadImages(\n                files,',
        )
      },
    )

    it(
      'uses the existing governed upload quarantine and release pipeline',
      () => {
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
          "released.status !==\n            'Released'",
        )

        expect(
          uploadSource,
        ).toContain(
          'startOrganizationArtifactRichTextAsset',
        )

        expect(
          uploadSource,
        ).toContain(
          'completeOrganizationArtifactRichTextAsset',
        )
      },
    )

    it(
      'preflights all pasted images before starting any upload',
      () => {
        const uploadStart =
          editorSource.indexOf(
            'async function uploadImages',
          )

        const actualUpload =
          editorSource.indexOf(
            'await uploadOrganizationArtifactRichTextImage',
            uploadStart,
          )

        const unsupported =
          editorSource.indexOf(
            'const unsupportedImage =',
            uploadStart,
          )

        expect(
          unsupported,
        ).toBeGreaterThan(
          uploadStart,
        )

        expect(
          unsupported,
        ).toBeLessThan(
          actualUpload,
        )
      },
    )

    it(
      'retains the 50-image document limit for clipboard paste',
      () => {
        expect(
          editorSource,
        ).toContain(
          'countGovernedImages() +',
        )

        expect(
          editorSource,
        ).toContain(
          'A governed rich-text field can contain no more than 50 images.',
        )
      },
    )

    it(
      'persists only released stable asset identity rather than clipboard or storage URLs',
      () => {
        expect(
          editorSource,
        ).toContain(
          'assetId:\n                  released.assetId',
        )

        expect(
          editorSource,
        ).not.toContain(
          'clipboardData.getData(',
        )

        expect(
          editorSource,
        ).not.toContain(
          'src:\n                  released',
        )
      },
    )

    it(
      'creates a deterministic safe filename when the clipboard omits one',
      () => {
        expect(
          editorSource,
        ).toContain(
          'ensurePastedImageFileName',
        )

        expect(
          editorSource,
        ).toContain(
          '`pasted-image-${index + 1}.${extension}`',
        )

        expect(
          editorSource,
        ).toContain(
          'new File(',
        )
      },
    )
  },
)
