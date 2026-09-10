import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import {
  page,
  userEvent,
} from 'vitest/browser'

import {
  flushSync,
} from 'react-dom'

import {
  createRoot,
} from 'react-dom/client'

import type {
  Root,
} from 'react-dom/client'

const mediaApiMocks =
  vi.hoisted(
    () => ({
      listImages:
        vi.fn(),

      previewImage:
        vi.fn(),

      listAttachments:
        vi.fn(),

      getAttachment:
        vi.fn(),

      downloadAttachment:
        vi.fn(),
    }),
  )

vi.mock(
  '../../src/services/api/organizationArtifacts',
  async importOriginal => {
    const actual =
      await importOriginal<
        typeof import(
          '../../src/services/api/organizationArtifacts'
        )
      >()

    return {
      ...actual,

      listOrganizationArtifactRichTextAssets:
        mediaApiMocks.listImages,

      listOrganizationArtifactRichTextAttachments:
        mediaApiMocks.listAttachments,

      getOrganizationArtifactRichTextAttachment:
        mediaApiMocks.getAttachment,
    }
  },
)

vi.mock(
  '../../src/features/artifacts/services/organizationArtifactRichTextImagePreview',
  async importOriginal => {
    const actual =
      await importOriginal<
        typeof import(
          '../../src/features/artifacts/services/organizationArtifactRichTextImagePreview'
        )
      >()

    return {
      ...actual,

      loadOrganizationArtifactRichTextImagePreview:
        mediaApiMocks.previewImage,
    }
  },
)

vi.mock(
  '../../src/features/artifacts/services/organizationArtifactRichTextAttachmentDownload',
  async importOriginal => {
    const actual =
      await importOriginal<
        typeof import(
          '../../src/features/artifacts/services/organizationArtifactRichTextAttachmentDownload'
        )
      >()

    return {
      ...actual,

      downloadOrganizationArtifactRichTextAttachment:
        mediaApiMocks.downloadAttachment,
    }
  },
)

import GovernedRichTextEditor
  from '../../src/components/richtext/GovernedRichTextEditor'

import GovernedRichTextViewer
  from '../../src/components/richtext/GovernedRichTextViewer'

import {
  governedReferenceAttrs,
} from '../../src/components/richtext/GovernedRichTextReferenceExtension'

import type {
  GovernedRichTextDocument,
  GovernedRichTextEditorProps,
} from '../../src/components/richtext/GovernedRichTextEditor'

let root:
  Root |
  null =
    null

let host:
  HTMLDivElement |
  null =
    null

const organizationId =
  '11111111-1111-1111-1111-111111111111'

const artifactId =
  '22222222-2222-2222-2222-222222222222'

const imageAssetId =
  '33333333-3333-3333-3333-333333333333'

const attachmentId =
  '44444444-4444-4444-4444-444444444444'

const otherAttachmentId =
  '55555555-5555-5555-5555-555555555555'

const referenceObjectId =
  '66666666-6666-6666-6666-666666666666'

const referenceVersionId =
  '77777777-7777-7777-7777-777777777777'

const imageAssets =
  {
    organizationId,
    artifactId,
  } as NonNullable<
    GovernedRichTextEditorProps[
      'imageAssets'
    ]
  >

const attachmentAssets =
  {
    organizationId,
    artifactId,
  } as NonNullable<
    GovernedRichTextEditorProps[
      'attachmentAssets'
    ]
  >

const imageCatalogItem =
  {
    assetId:
      imageAssetId,

    fileName:
      'network-boundary.png',

    contentType:
      'image/png',

    fileSizeBytes:
      8192,

    status:
      'Released',

    scanStatus:
      'Released',

    releasedAtUtc:
      '2026-09-09T18:00:00Z',

    createdAtUtc:
      '2026-09-09T17:55:00Z',

    sha256:
      'a'.repeat(
        64,
      ),
  }

const attachmentCatalogItem =
  {
    attachmentId,

    fileName:
      'assessment-evidence.pdf',

    contentType:
      'application/pdf',

    fileSizeBytes:
      16384,

    status:
      'Released',

    scanStatus:
      'Released',

    releasedAtUtc:
      '2026-09-09T18:00:00Z',

    createdAtUtc:
      '2026-09-09T17:55:00Z',

    sha256:
      'b'.repeat(
        64,
      ),
  }

const attachmentMetadata =
  {
    ...attachmentCatalogItem,

    organizationId,
    artifactId,

    status:
      'Released',

    securityState:
      'Released',

    scanStatus:
      'Clean',

    signatureVerified:
      true,

    originalFileName:
      'assessment-evidence.pdf',

    errorMessage:
      null,
  }

function documentFromContent(
  content:
    unknown[],
): GovernedRichTextDocument {
  return {
    schemaVersion:
      1,

    contentJson:
      JSON.stringify({
        type:
          'doc',

        content,
      }),
  }
}

function emptyDocument():
  GovernedRichTextDocument {
  return documentFromContent([
    {
      type:
        'paragraph',
    },
  ])
}

function imageDocument():
  GovernedRichTextDocument {
  return documentFromContent([
    {
      type:
        'governedImage',

      attrs: {
        assetId:
          imageAssetId,

        alt:
          'Network boundary diagram',

        caption:
          'Approved network boundary',

        widthPct:
          75,

        alignment:
          'center',
      },
    },

    {
      type:
        'paragraph',
    },
  ])
}

function attachmentDocument():
  GovernedRichTextDocument {
  return documentFromContent([
    {
      type:
        'governedAttachment',

      attrs: {
        attachmentId,
      },
    },

    {
      type:
        'paragraph',
    },
  ])
}

type JsonNode = {
  type?:
    string

  text?:
    string

  attrs?:
    Record<
      string,
      unknown
    >

  marks?:
    Array<{
      type?:
        string

      attrs?:
        Record<
          string,
          unknown
        >
    }>

  content?:
    JsonNode[]
}

function parsedDocument(
  value:
    GovernedRichTextDocument |
    null,
) {
  if (!value) {
    return null
  }

  return JSON.parse(
    value.contentJson,
  ) as JsonNode
}

function findNode(
  rootNode:
    JsonNode |
    null,
  type:
    string,
):
  JsonNode |
  null {
  if (!rootNode) {
    return null
  }

  if (
    rootNode.type ===
    type
  ) {
    return rootNode
  }

  for (
    const child of
    rootNode.content ??
    []
  ) {
    const match =
      findNode(
        child,
        type,
      )

    if (match) {
      return match
    }
  }

  return null
}

function findMark(
  rootNode:
    JsonNode |
    null,
  type:
    string,
):
  {
    node:
      JsonNode

    mark:
      NonNullable<
        JsonNode[
          'marks'
        ]
      >[number]
  } |
  null {
  if (!rootNode) {
    return null
  }

  const mark =
    rootNode.marks?.find(
      item =>
        item.type ===
        type,
    )

  if (mark) {
    return {
      node:
        rootNode,

      mark,
    }
  }

  for (
    const child of
    rootNode.content ??
    []
  ) {
    const result =
      findMark(
        child,
        type,
      )

    if (result) {
      return result
    }
  }

  return null
}

type ReferenceTarget =
  Parameters<
    typeof governedReferenceAttrs
  >[0]

function createReferenceTarget():
  ReferenceTarget {
  return {
    targetObjectType:
      'Artifact',

    targetObjectId:
      referenceObjectId,

    targetVersionId:
      referenceVersionId,

    targetSectionId:
      'Description',

    displayLabel:
      'Runtime Artifact Reference',

    secondaryLabel:
      'Artifact · Description',

    assessmentId:
      null,

    status:
      'Active',

    updatedAtUtc:
      '2026-09-09T18:00:00Z',
  }
}
function createReferenceContext(
  target:
    ReferenceTarget,
) {
  return {
    currentAssessmentId:
      null,

    searchTargets:
      vi.fn(
        async () => [
          target,
        ],
      ),

    recentTargets:
      vi.fn(
        async () => [
          target,
        ],
      ),

    onOpenTarget:
      vi.fn(),
  } as NonNullable<
    GovernedRichTextEditorProps[
      'referenceContext'
    ]
  >
}

type EditorRenderOptions = {
  value?:
    GovernedRichTextDocument

  imageAssets?:
    GovernedRichTextEditorProps[
      'imageAssets'
    ]

  attachmentAssets?:
    GovernedRichTextEditorProps[
      'attachmentAssets'
    ]

  referenceContext?:
    GovernedRichTextEditorProps[
      'referenceContext'
    ]

  onChange?:
    (
      value:
        GovernedRichTextDocument |
        null,
    ) => void
}

function renderEditor(
  options:
    EditorRenderOptions =
      {},
) {
  if (!root) {
    throw new Error(
      'Runtime React root has not been initialized.',
    )
  }

  flushSync(
    () => {
      root?.render(
        <GovernedRichTextEditor
          label="Media Reference Runtime"
          value={
            options.value ??
            emptyDocument()
          }
          profile="enterpriseNarrative"
          imageAssets={
            options.imageAssets
          }
          attachmentAssets={
            options.attachmentAssets
          }
          referenceContext={
            options.referenceContext
          }
          expandable
          onChange={
            options.onChange ??
            (() =>
              undefined)
          }
        />,
      )
    },
  )
}

function renderViewer(
  options:
    {
      value:
        GovernedRichTextDocument

      attachmentAssets?:
        GovernedRichTextEditorProps[
          'attachmentAssets'
        ]
    },
) {
  if (!root) {
    throw new Error(
      'Runtime React root has not been initialized.',
    )
  }

  flushSync(
    () => {
      root?.render(
        <GovernedRichTextViewer
          value={
            options.value
          }
          attachmentAssets={
            options.attachmentAssets
          }
        />,
      )
    },
  )
}

async function waitForSelector(
  selector:
    string,
) {
  await expect.poll(
    () =>
      host?.querySelector(
        selector,
      ) ??
      null,
  ).not.toBeNull()

  return host?.querySelector<HTMLElement>(
    selector,
  ) ??
    null
}

async function selectGovernedImage() {
  const figure =
    await waitForSelector(
      '[data-governed-image-runtime="true"]',
    )

  if (!figure) {
    throw new Error(
      'Governed image runtime node was not found.',
    )
  }

  figure.focus()

  figure.dispatchEvent(
    new KeyboardEvent(
      'keydown',
      {
        key:
          'Enter',

        bubbles:
          true,
      },
    ),
  )

  await expect.poll(
    () =>
      host?.querySelector(
        '[role="toolbar"][aria-label="Governed image contextual toolbar"]',
      ) ??
      null,
  ).not.toBeNull()

  return figure
}

async function chooseReferenceTarget() {
  const targetButton =
    page.getByRole(
      'button',
      {
        name:
          /Runtime Artifact Reference/,
      },
    )

  await expect
    .element(
      targetButton,
    )
    .toBeVisible()

  await targetButton.click()
}
beforeEach(
  () => {
    vi.clearAllMocks()

    mediaApiMocks.listImages
      .mockResolvedValue({
        items: [
          imageCatalogItem,
        ],

        totalCount:
          1,
      })

    mediaApiMocks.previewImage
      .mockResolvedValue({
        blob:
          new Blob(
            [
              'runtime-image',
            ],
            {
              type:
                'image/png',
            },
          ),

        contentType:
          'image/png',

        fileSizeBytes:
          13,

        sha256:
          'a'.repeat(
            64,
          ),
      })

    mediaApiMocks.listAttachments
      .mockResolvedValue({
        items: [
          attachmentCatalogItem,
        ],

        totalCount:
          1,
      })

    mediaApiMocks.getAttachment
      .mockResolvedValue(
        attachmentMetadata,
      )

    mediaApiMocks.downloadAttachment
      .mockResolvedValue(
        undefined,
      )

    host =
      document.createElement(
        'div',
      )

    host.setAttribute(
      'data-arty-media-reference-runtime-host',
      'true',
    )

    document.body.appendChild(
      host,
    )

    root =
      createRoot(
        host,
      )
  },
)

afterEach(
  async () => {
    if (root) {
      flushSync(
        () => {
          root?.unmount()
        },
      )
    }

    root =
      null

    host?.remove()

    host =
      null

    await userEvent.cleanup()
  },
)

describe(
  'Governed rich-text real Chromium media and reference runtime',
  () => {
    it(
      'inserts an existing released governed image by stable asset identity',
      async () => {
        let latest:
          GovernedRichTextDocument |
          null =
            null

        renderEditor({
          imageAssets,

          onChange:
            value => {
              latest =
                value
            },
        })

        await page
          .getByRole(
            'button',
            {
              name:
                'Insert governed image',
            },
          )
          .click()

        await expect
          .element(
            page.getByText(
              'Insert Governed Image',
            ),
          )
          .toBeVisible()

        await page
          .getByRole(
            'button',
            {
              name:
                'Select Existing',
            },
          )
          .click()

        await expect
          .element(
            page.getByText(
              'Select Existing Governed Image',
            ),
          )
          .toBeVisible()

        await expect.poll(
          () =>
            mediaApiMocks.listImages
              .mock.calls.length,
        ).toBeGreaterThan(
          0,
        )

        await expect
          .element(
            page.getByText(
              'network-boundary.png',
            ),
          )
          .toBeVisible()

        const insertButton =
          Array.from(
            document.querySelectorAll<HTMLButtonElement>(
              'button',
            ),
          ).find(
            button =>
              button.textContent
                ?.trim() ===
              'Insert',
          )

        expect(
          insertButton,
        ).not.toBeUndefined()

        insertButton?.click()

        await expect.poll(
          () =>
            findNode(
              parsedDocument(
                latest,
              ),
              'governedImage',
            )?.attrs
              ?.assetId ??
            null,
        ).toBe(
          imageAssetId,
        )

        const node =
          findNode(
            parsedDocument(
              latest,
            ),
            'governedImage',
          )

        expect(
          node?.attrs,
        ).toMatchObject({
          assetId:
            imageAssetId,

          alt:
            'network-boundary.png',

          caption:
            '',

          widthPct:
            100,

          alignment:
            'center',
        })

        expect(
          JSON.stringify(
            node,
          ),
        ).not.toMatch(
          /downloadUri|uploadUri|blob:|https?:\/\//i,
        )
      },
    )

    it(
      'selects the governed image NodeView from the keyboard and persists width and alignment without losing identity metadata',
      async () => {
        let latest:
          GovernedRichTextDocument |
          null =
            null

        renderEditor({
          value:
            imageDocument(),

          imageAssets,

          onChange:
            value => {
              latest =
                value
            },
        })

        const figure =
          await selectGovernedImage()

        expect(
          figure.getAttribute(
            'role',
          ),
        ).toBe(
          'group',
        )

        expect(
          figure.getAttribute(
            'aria-label',
          ),
        ).toContain(
          'Network boundary diagram',
        )

        const handles =
          figure.querySelectorAll(
            '[data-governed-image-resize-handle]',
          )

        expect(
          handles.length,
        ).toBe(
          2,
        )

        await page
          .getByRole(
            'button',
            {
              name:
                'Set governed image width to 50 percent',
            },
          )
          .click()

        await page
          .getByRole(
            'button',
            {
              name:
                'Align governed image right',
            },
          )
          .click()

        await expect.poll(
          () => {
            const attrs =
              findNode(
                parsedDocument(
                  latest,
                ),
                'governedImage',
              )?.attrs

            return [
              attrs?.widthPct,
              attrs?.alignment,
            ]
          },
        ).toEqual([
          50,
          'right',
        ])

        const attrs =
          findNode(
            parsedDocument(
              latest,
            ),
            'governedImage',
          )?.attrs

        expect(
          attrs,
        ).toMatchObject({
          assetId:
            imageAssetId,

          alt:
            'Network boundary diagram',

          caption:
            'Approved network boundary',
        })
      },
    )

    it(
      'persists governed image alt text and caption through the contextual authoring surface',
      async () => {
        let latest:
          GovernedRichTextDocument |
          null =
            null

        renderEditor({
          value:
            imageDocument(),

          imageAssets,

          onChange:
            value => {
              latest =
                value
            },
        })

        await selectGovernedImage()

        const altInput =
          page.getByRole(
            'textbox',
            {
              name:
                'Alt text',
            },
          )

        await altInput.fill(
          'Updated accessible network diagram',
        )

        await page
          .getByRole(
            'button',
            {
              name:
                'Set governed image width to 75 percent',
            },
          )
          .click()

        const captionInput =
          page.getByRole(
            'textbox',
            {
              name:
                'Caption',
            },
          )

        await captionInput.fill(
          'Approved CMMC enclave boundary',
        )

        await page
          .getByRole(
            'button',
            {
              name:
                'Align governed image left',
            },
          )
          .click()

        await expect.poll(
          () => {
            const attrs =
              findNode(
                parsedDocument(
                  latest,
                ),
                'governedImage',
              )?.attrs

            return [
              attrs?.alt,
              attrs?.caption,
            ]
          },
        ).toEqual([
          'Updated accessible network diagram',
          'Approved CMMC enclave boundary',
        ])
      },
    )

    it(
      'inserts a released governed attachment as identity-only document state',
      async () => {
        let latest:
          GovernedRichTextDocument |
          null =
            null

        renderEditor({
          attachmentAssets,

          onChange:
            value => {
              latest =
                value
            },
        })

        await page
          .getByRole(
            'button',
            {
              name:
                'Insert governed attachment',
            },
          )
          .click()

        await expect
          .element(
            page.getByText(
              'Insert Governed Attachment',
            ),
          )
          .toBeVisible()

        await expect.poll(
          () =>
            mediaApiMocks.listAttachments
              .mock.calls.length,
        ).toBeGreaterThan(
          0,
        )

        const attachmentButton =
          Array.from(
            document.querySelectorAll<HTMLButtonElement>(
              'button',
            ),
          ).find(
            button =>
              button.textContent
                ?.includes(
                  'assessment-evidence.pdf',
                ),
          )

        expect(
          attachmentButton,
        ).not.toBeUndefined()

        attachmentButton?.click()

        await expect.poll(
          () =>
            findNode(
              parsedDocument(
                latest,
              ),
              'governedAttachment',
            )?.attrs
              ?.attachmentId ??
            null,
        ).toBe(
          attachmentId,
        )

        const node =
          findNode(
            parsedDocument(
              latest,
            ),
            'governedAttachment',
          )

        expect(
          Object.keys(
            node?.attrs ??
            {},
          ),
        ).toEqual([
          'attachmentId',
        ])

        expect(
          JSON.stringify(
            node,
          ),
        ).not.toMatch(
          /downloadUri|uploadUri|authorization|cookie|https?:\/\//i,
        )
      },
    )

    it(
      'loads released attachment metadata and invokes the exact governed download service when opened from the viewer',
      async () => {
        renderViewer({
          value:
            attachmentDocument(),

          attachmentAssets,
        })

        await expect.poll(
          () =>
            mediaApiMocks.getAttachment
              .mock.calls.length,
        ).toBeGreaterThan(
          0,
        )

        const runtime =
          await waitForSelector(
            '[data-governed-attachment-runtime="true"]',
          )

        await expect.poll(
          () =>
            runtime?.getAttribute(
              'aria-label',
            ) ??
            '',
        ).toBe(
          'Open governed attachment assessment-evidence.pdf',
        )

        runtime?.focus()

        runtime?.dispatchEvent(
          new KeyboardEvent(
            'keydown',
            {
              key:
                'Enter',

              bubbles:
                true,
            },
          ),
        )

        await expect.poll(
          () =>
            mediaApiMocks.downloadAttachment
              .mock.calls.length,
        ).toBe(
          1,
        )

        expect(
          mediaApiMocks.downloadAttachment
            .mock.calls[0]
            .slice(
              0,
              3,
            ),
        ).toEqual([
          organizationId,
          artifactId,
          attachmentId,
        ])
      },
    )

    it(
      'fails closed when released attachment metadata does not match the persisted attachment identity',
      async () => {
        mediaApiMocks.getAttachment
          .mockResolvedValue({
            ...attachmentMetadata,

            attachmentId:
              otherAttachmentId,
          })

        renderViewer({
          value:
            attachmentDocument(),

          attachmentAssets,
        })

        const runtime =
          await waitForSelector(
            '[data-governed-attachment-runtime="true"]',
          )

        await expect.poll(
          () =>
            mediaApiMocks.getAttachment
              .mock.calls.length,
        ).toBeGreaterThan(
          0,
        )

        expect(
          mediaApiMocks.getAttachment
            .mock.calls[0]
            .slice(
              0,
              3,
            ),
        ).toEqual([
          organizationId,
          artifactId,
          attachmentId,
        ])

        await expect.poll(
          () =>
            runtime?.getAttribute(
              'aria-label',
            ) ??
            '',
        ).toBe(
          'Governed attachment unavailable',
        )

        expect(
          runtime?.getAttribute(
            'aria-label',
          ),
        ).not.toMatch(
          /^Open governed attachment /,
        )

        expect(
          mediaApiMocks.downloadAttachment,
        ).not.toHaveBeenCalled()
      },
    )
    it(
      'inserts an authorized @ reference using the canonical exact reference attribute contract',
      async () => {
        const target =
          createReferenceTarget()

        const expectedAttrs =
          governedReferenceAttrs(
            target,
          )

        const referenceContext =
          createReferenceContext(
            target,
          )

        let latest:
          GovernedRichTextDocument |
          null =
            null

        renderEditor({
          referenceContext,

          onChange:
            value => {
              latest =
                value
            },
        })

        await page
          .getByRole(
            'button',
            {
              name:
                '@ Reference (@)',
            },
          )
          .click()

        await chooseReferenceTarget()

        await expect.poll(
          () =>
            findNode(
              parsedDocument(
                latest,
              ),
              'artyReference',
            ),
        ).not.toBeNull()

        const node =
          findNode(
            parsedDocument(
              latest,
            ),
            'artyReference',
          )

        expect(
          node?.attrs,
        ).toEqual(
          expectedAttrs,
        )

        expect(
          JSON.stringify(
            node,
          ),
        ).not.toMatch(
          /downloadUri|uploadUri|authorization|cookie/i,
        )
      },
    )

    it(
      'inserts an authorized internal Arty link with canonical target identity and visible target label',
      async () => {
        const target =
          createReferenceTarget()

        const expectedAttrs =
          governedReferenceAttrs(
            target,
          )

        const referenceContext =
          createReferenceContext(
            target,
          )

        let latest:
          GovernedRichTextDocument |
          null =
            null

        renderEditor({
          referenceContext,

          onChange:
            value => {
              latest =
                value
            },
        })

        await page
          .getByRole(
            'button',
            {
              name:
                'Link to Arty Object',
            },
          )
          .click()

        await chooseReferenceTarget()

        await expect.poll(
          () =>
            findMark(
              parsedDocument(
                latest,
              ),
              'artyInternalLink',
            ),
        ).not.toBeNull()

        const result =
          findMark(
            parsedDocument(
              latest,
            ),
            'artyInternalLink',
          )

        expect(
          result?.node.text,
        ).toBe(
          'Runtime Artifact Reference',
        )

        expect(
          result?.mark.attrs,
        ).toEqual(
          expectedAttrs,
        )

        expect(
          JSON.stringify(
            result,
          ),
        ).not.toMatch(
          /downloadUri|uploadUri|authorization|cookie/i,
        )
      },
    )
  },
)
