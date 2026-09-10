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

import pickerSource
  from './GovernedRichTextImageAssetPicker.tsx?raw'

describe(
  'Governed image catalog and caption authoring',
  () => {
    it(
      'exposes the Artifact scoped released image catalog API',
      () => {
        expect(
          apiSource,
        ).toContain(
          'OrganizationArtifactRichTextAssetCatalogItem',
        )

        expect(
          apiSource,
        ).toContain(
          'OrganizationArtifactRichTextAssetCatalogResult',
        )

        expect(
          apiSource,
        ).toContain(
          'listOrganizationArtifactRichTextAssets',
        )

        expect(
          apiSource,
        ).toContain(
          'organizationArtifactRichTextAssetBase(',
        )
      },
    )

    it(
      'loads existing images only from the exact Artifact catalog',
      () => {
        expect(
          pickerSource,
        ).toContain(
          'listOrganizationArtifactRichTextAssets',
        )

        expect(
          pickerSource,
        ).toContain(
          'props.imageAssets',
        )

        expect(
          pickerSource,
        ).toContain(
          '.organizationId',
        )

        expect(
          pickerSource,
        ).toContain(
          '.artifactId',
        )
      },
    )

    it(
      'uses the governed optimized preview path in the picker',
      () => {
        expect(
          pickerSource,
        ).toContain(
          'loadOrganizationArtifactRichTextImagePreview',
        )

        expect(
          pickerSource,
        ).toContain(
          'URL.createObjectURL',
        )

        expect(
          pickerSource,
        ).toContain(
          'URL.revokeObjectURL',
        )

        expect(
          pickerSource,
        ).not.toContain(
          'loadOrganizationArtifactRichTextImageBlob',
        )
      },
    )

    it(
      'offers upload new and select existing from the canonical image command',
      () => {
        expect(
          editorSource,
        ).toContain(
          'Insert Governed Image',
        )

        expect(
          editorSource,
        ).toContain(
          'Upload New Image',
        )

        expect(
          editorSource,
        ).toContain(
          'Select Existing',
        )

        expect(
          editorSource,
        ).toContain(
          'GovernedRichTextImageAssetPicker',
        )
      },
    )

    it(
      'inserts an existing asset by stable identity without storage URLs',
      () => {
        expect(
          editorSource,
        ).toContain(
          'insertExistingGovernedImage',
        )

        expect(
          editorSource,
        ).toContain(
          'assetId:',
        )

        expect(
          editorSource,
        ).toContain(
          'item.assetId',
        )

        expect(
          editorSource,
        ).not.toContain(
          'downloadUri',
        )
      },
    )

    it(
      'persists caption as governed image presentation metadata',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'caption: {',
        )

        expect(
          extensionSource,
        ).toContain(
          "'data-caption'",
        )

        expect(
          editorSource,
        ).toContain(
          'caption:',
        )

        expect(
          editorSource,
        ).toContain(
          'label="Caption"',
        )
      },
    )

    it(
      'renders captions using semantic figcaption',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "'figcaption'",
        )

        expect(
          extensionSource,
        ).toContain(
          "'data-governed-image-caption'",
        )

        expect(
          extensionSource,
        ).toContain(
          'caption.textContent',
        )
      },
    )

    it(
      'bounds captions to 1000 characters',
      () => {
        expect(
          extensionSource,
        ).toMatch(
          /\.slice\(\s*0,\s*1000,\s*\)/,
        )

        expect(
          editorSource,
        ).toContain(
          'commitSelectedImageCaption',
        )

        expect(
          editorSource,
        ).toMatch(
          /maxLength:\s*\n\s*1000/,
        )
      },
    )

    it(
      'preserves caption metadata when an image is replaced',
      () => {
        expect(
          editorSource,
        ).toContain(
          '...currentNode.attrs',
        )

        expect(
          editorSource,
        ).toContain(
          '.setNodeMarkup(',
        )
      },
    )

    it(
      'keeps width alignment and alt metadata intact',
      () => {
        expect(
          extensionSource,
        ).toContain(
          'widthPct: {',
        )

        expect(
          extensionSource,
        ).toContain(
          'alignment: {',
        )

        expect(
          extensionSource,
        ).toContain(
          'alt: {',
        )

        expect(
          editorSource,
        ).toContain(
          'Selected governed image',
        )
      },
    )
  },
)
