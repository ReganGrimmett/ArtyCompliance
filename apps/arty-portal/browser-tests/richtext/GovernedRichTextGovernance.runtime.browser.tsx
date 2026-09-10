import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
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

import GovernedRichTextEditor
  from '../../src/components/richtext/GovernedRichTextEditor'

import type {
  GovernedRichTextEditorProps,
} from '../../src/components/richtext/GovernedRichTextEditor'

import {
  createGovernedRichTextReferenceContext,
} from '../../src/components/richtext/GovernedRichTextReferenceContext'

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

const assessmentId =
  '33333333-3333-3333-3333-333333333333'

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

const referenceContext =
  createGovernedRichTextReferenceContext({
    organizationId,

    currentAssessmentId:
      assessmentId,

    onOpenTarget:
      () =>
        undefined,
  })

type MountOptions = {
  disabled?:
    boolean

  profile?:
    'enterpriseNarrative' |
    'compactNarrative'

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
}

function renderEditor(
  options:
    MountOptions =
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
          label="Governance Runtime"
          value={null}
          disabled={
            options.disabled ??
            false
          }
          profile={
            options.profile ??
            'enterpriseNarrative'
          }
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
          onChange={() =>
            undefined
          }
        />,
      )
    },
  )
}

async function waitForToolbar() {
  await expect.poll(
    () =>
      host?.querySelector(
        '[role="toolbar"][aria-label="Arty rich text formatting"]',
      ) ??
      null,
  ).not.toBeNull()
}

function toolbarButton(
  label:
    string,
) {
  return host?.querySelector<HTMLButtonElement>(
    `button[aria-label="${label}"]`,
  ) ??
    null
}

async function waitForToolbarButton(
  label:
    string,
) {
  await expect.poll(
    () =>
      toolbarButton(
        label,
      ),
  ).not.toBeNull()

  const button =
    toolbarButton(
      label,
    )

  if (!button) {
    throw new Error(
      `Toolbar button did not render: ${label}`,
    )
  }

  return button
}

beforeEach(
  () => {
    document.body
      .querySelectorAll(
        '[data-arty-governance-runtime-host]',
      )
      .forEach(
        element =>
          element.remove(),
      )

    host =
      document.createElement(
        'div',
      )

    host.setAttribute(
      'data-arty-governance-runtime-host',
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
  'Governed rich-text real Chromium authorization runtime',
  () => {
    it(
      'fails closed by omitting governed media collaboration and reference commands without their contexts',
      async () => {
        renderEditor()

        await waitForToolbar()

        expect(
          toolbarButton(
            'Insert governed image',
          ),
        ).toBeNull()

        expect(
          toolbarButton(
            'Insert governed attachment',
          ),
        ).toBeNull()

        expect(
          toolbarButton(
            'Link to Arty Object',
          ),
        ).toBeNull()

        expect(
          toolbarButton(
            '@ Reference (@)',
          ),
        ).toBeNull()

        expect(
          toolbarButton(
            'Add comment to selection',
          ),
        ).toBeNull()
      },
    )

    it(
      'enables governed image authoring only when image asset context is supplied',
      async () => {
        renderEditor({
          imageAssets,
        })

        await waitForToolbar()

        const imageButton =
          await waitForToolbarButton(
            'Insert governed image',
          )

        expect(
          imageButton.disabled,
        ).toBe(
          false,
        )

        expect(
          toolbarButton(
            'Insert governed attachment',
          ),
        ).toBeNull()

        expect(
          toolbarButton(
            'Link to Arty Object',
          ),
        ).toBeNull()
      },
    )

    it(
      'opens and closes the real governed image insertion surface without invoking an asset API',
      async () => {
        renderEditor({
          imageAssets,
        })

        await waitForToolbar()

        const imageButton =
          page.getByRole(
            'button',
            {
              name:
                'Insert governed image',
            },
          )

        await expect
          .element(
            imageButton,
          )
          .toBeEnabled()

        await imageButton.click()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Upload New Image',
              },
            ),
          )
          .toBeVisible()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Select Existing',
              },
            ),
          )
          .toBeVisible()

        const cancel =
          page.getByRole(
            'button',
            {
              name:
                'Cancel',
            },
          )

        await expect
          .element(
            cancel,
          )
          .toBeVisible()

        await cancel.click()

        await expect.poll(
          () =>
            document.body.textContent
              ?.includes(
                'Insert Governed Image',
              ) ??
            false,
        ).toBe(
          false,
        )
      },
    )

    it(
      'enables governed attachment authoring only when attachment asset context is supplied',
      async () => {
        renderEditor({
          attachmentAssets,
        })

        await waitForToolbar()

        const attachmentButton =
          await waitForToolbarButton(
            'Insert governed attachment',
          )

        expect(
          attachmentButton.disabled,
        ).toBe(
          false,
        )

        expect(
          toolbarButton(
            'Insert governed image',
          ),
        ).toBeNull()
      },
    )

    it(
      'enables internal Arty links and references only when authorized reference context exists',
      async () => {
        renderEditor({
          referenceContext,
        })

        await waitForToolbar()

        const internalLink =
          await waitForToolbarButton(
            'Link to Arty Object',
          )

        const mention =
          await waitForToolbarButton(
            '@ Reference (@)',
          )

        expect(
          internalLink.disabled,
        ).toBe(
          false,
        )

        expect(
          mention.disabled,
        ).toBe(
          false,
        )

        expect(
          toolbarButton(
            'Insert governed image',
          ),
        ).toBeNull()

        expect(
          toolbarButton(
            'Insert governed attachment',
          ),
        ).toBeNull()
      },
    )

    it(
      'fails closed for governed mutating commands when the editor is read only',
      async () => {
        renderEditor({
          disabled:
            true,

          imageAssets,
          attachmentAssets,
          referenceContext,
        })

        await waitForToolbar()

        const image =
          await waitForToolbarButton(
            'Insert governed image',
          )

        const internalLink =
          await waitForToolbarButton(
            'Link to Arty Object',
          )

        const mention =
          await waitForToolbarButton(
            '@ Reference (@)',
          )

        expect(
          image.disabled,
        ).toBe(
          true,
        )

        expect(
          internalLink.disabled,
        ).toBe(
          true,
        )

        expect(
          mention.disabled,
        ).toBe(
          true,
        )

        const attachment =
          toolbarButton(
            'Insert governed attachment',
          )

        expect(
          attachment ===
            null ||
          attachment.disabled
        ).toBe(
          true,
        )
      },
    )

    it(
      'enforces compact narrative profile boundaries even when media contexts are available',
      async () => {
        renderEditor({
          profile:
            'compactNarrative',

          imageAssets,
          attachmentAssets,
          referenceContext,
        })

        await waitForToolbar()

        expect(
          toolbarButton(
            'Insert governed image',
          ),
        ).toBeNull()

        expect(
          toolbarButton(
            'Insert governed attachment',
          ),
        ).toBeNull()

        expect(
          toolbarButton(
            'Add comment to selection',
          ),
        ).toBeNull()

        const internalLink =
          await waitForToolbarButton(
            'Link to Arty Object',
          )

        const mention =
          await waitForToolbarButton(
            '@ Reference (@)',
          )

        expect(
          internalLink.disabled,
        ).toBe(
          false,
        )

        expect(
          mention.disabled,
        ).toBe(
          false,
        )
      },
    )

    it(
      'revokes reference authoring immediately when reference context is removed',
      async () => {
        renderEditor({
          referenceContext,
        })

        await waitForToolbar()

        await waitForToolbarButton(
          'Link to Arty Object',
        )

        await waitForToolbarButton(
          '@ Reference (@)',
        )

        renderEditor({
          referenceContext:
            undefined,
        })

        await expect.poll(
          () =>
            toolbarButton(
              'Link to Arty Object',
            ),
        ).toBeNull()

        await expect.poll(
          () =>
            toolbarButton(
              '@ Reference (@)',
            ),
        ).toBeNull()
      },
    )
  },
)
