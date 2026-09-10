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
  GovernedRichTextDocument,
} from '../../src/components/richtext/GovernedRichTextEditor'

let root:
  Root |
  null =
    null

let host:
  HTMLDivElement |
  null =
    null

function documentWithText(
  text:
    string,
):
  GovernedRichTextDocument {
  return {
    schemaVersion:
      1,

    contentJson:
      JSON.stringify({
        type:
          'doc',

        content: [
          {
            type:
              'paragraph',

            content: [
              {
                type:
                  'text',

                text,
              },
            ],
          },
        ],
      }),
  }
}

function mountEditor({
  value =
    null,

  disabled =
    false,
}: {
  value?:
    GovernedRichTextDocument |
    null

  disabled?:
    boolean
} = {}) {
  host =
    document.createElement(
      'div',
    )

  host.setAttribute(
    'data-arty-productivity-runtime-host',
    'true',
  )

  document.body.appendChild(
    host,
  )

  root =
    createRoot(
      host,
    )

  flushSync(
    () => {
      root?.render(
        <GovernedRichTextEditor
          label="Productivity Runtime"
          value={
            value
          }
          disabled={
            disabled
          }
          profile="enterpriseNarrative"
          expandable
          onChange={() =>
            undefined
          }
        />,
      )
    },
  )
}

async function waitForEditor() {
  await expect.poll(
    () =>
      host?.querySelector(
        '.tiptap',
      ) ??
      null,
  ).not.toBeNull()

  const editor =
    host?.querySelector<HTMLElement>(
      '.tiptap',
    )

  if (!editor) {
    throw new Error(
      'TipTap runtime editor was not mounted.',
    )
  }

  return editor
}

function dispatchHtmlPaste(
  editor:
    HTMLElement,

  html:
    string,

  plainText:
    string,
) {
  editor.focus()

  const clipboard =
    new DataTransfer()

  clipboard.setData(
    'text/html',
    html,
  )

  clipboard.setData(
    'text/plain',
    plainText,
  )

  const pasteEvent =
    new ClipboardEvent(
      'paste',
      {
        bubbles:
          true,

        cancelable:
          true,

        clipboardData:
          clipboard,
      },
    )

  editor.dispatchEvent(
    pasteEvent,
  )

  return pasteEvent
}

async function openFindReplaceFromToolbar() {
  const moreButton =
    page.getByRole(
      'button',
      {
        name:
          'More',
      },
    )

  await expect
    .element(
      moreButton,
    )
    .toBeVisible()

  await moreButton.click()

  const findReplaceItem =
    page.getByRole(
      'menuitem',
      {
        name:
          'Find and Replace (Ctrl+F)',
      },
    )

  await expect
    .element(
      findReplaceItem,
    )
    .toBeVisible()

  await findReplaceItem.click()

  const findInput =
    page.getByRole(
      'textbox',
      {
        name:
          'Find',
      },
    )

  await expect
    .element(
      findInput,
    )
    .toBeVisible()

  return {
    findInput,

    replacementInput:
      page.getByRole(
        'textbox',
        {
          name:
            'Replace with',
        },
      ),

    status:
      page.getByRole(
        'status',
      ),
  }
}

beforeEach(
  () => {
    document.body
      .querySelectorAll(
        '[data-arty-productivity-runtime-host]',
      )
      .forEach(
        element =>
          element.remove(),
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
  'Governed rich-text real Chromium productivity runtime',
  () => {
    it(
      'strips executable pasted HTML and browser event handlers from the live editor',
      async () => {
        mountEditor()

        const editor =
          await waitForEditor()

        const pasteEvent =
          dispatchHtmlPaste(
            editor,
            [
              '<p>',
              '<script>window.__artyPasteAttack = true</script>',
              '<span onclick="window.__artyPasteAttack = true">',
              'Safe visible text',
              '</span>',
              '</p>',
            ].join(
              '',
            ),
            'Safe visible text',
          )

        expect(
          pasteEvent.defaultPrevented,
        ).toBe(
          true,
        )

        await expect.poll(
          () =>
            editor.textContent
              ?.trim() ??
            '',
        ).toContain(
          'Safe visible text',
        )

        expect(
          editor.querySelector(
            'script',
          ),
        ).toBeNull()

        expect(
          editor.querySelector(
            '[onclick]',
          ),
        ).toBeNull()

        expect(
          (
            window as typeof window & {
              __artyPasteAttack?:
                boolean
            }
          ).__artyPasteAttack,
        ).not.toBe(
          true,
        )
      },
    )

    it(
      'discards forged governed media payloads and remote images',
      async () => {
        mountEditor()

        const editor =
          await waitForEditor()

        dispatchHtmlPaste(
          editor,
          [
            '<p>',
            '<span ',
            'data-arty-comment-anchor="forged" ',
            'data-thread-id="11111111-1111-1111-1111-111111111111" ',
            'data-arty-reference-id="forged-reference">',
            'Reference text',
            '</span>',
            '<a ',
            'href="https://example.com/file.pdf" ',
            'data-governed-attachment="true" ',
            'data-attachment-id="22222222-2222-2222-2222-222222222222">',
            'Attachment text',
            '</a>',
            '<img ',
            'src="https://attacker.invalid/remote.png" ',
            'data-governed-image-asset-id="33333333-3333-3333-3333-333333333333">',
            '</p>',
          ].join(
            '',
          ),
          'Reference text Attachment text',
        )

        await expect.poll(
          () =>
            editor.textContent ??
            '',
        ).toContain(
          'Reference text',
        )

        expect(
          editor.querySelector(
            '[data-arty-comment-anchor]',
          ),
        ).toBeNull()

        expect(
          editor.querySelector(
            '[data-thread-id]',
          ),
        ).toBeNull()

        expect(
          editor.querySelector(
            '[data-arty-reference-id]',
          ),
        ).toBeNull()

        expect(
          editor.querySelector(
            '[data-governed-attachment]',
          ),
        ).toBeNull()

        expect(
          editor.querySelector(
            '[data-governed-image-asset-id]',
          ),
        ).toBeNull()

        expect(
          editor.querySelector(
            'img[src="https://attacker.invalid/remote.png"]',
          ),
        ).toBeNull()

        expect(
          editor.textContent,
        ).not.toContain(
          'Attachment text',
        )
      },
    )

    it(
      'preserves safe semantic content and safe HTTPS links while rejecting executable links',
      async () => {
        mountEditor()

        const editor =
          await waitForEditor()

        dispatchHtmlPaste(
          editor,
          [
            '<h2 class="MsoHeading2">',
            'Security Heading',
            '</h2>',
            '<p class="MsoNormal">',
            '<strong>Important</strong>',
            ' ',
            '<a href="https://example.com/safe">',
            'Safe Link',
            '</a>',
            ' ',
            '<a href="javascript:alert(1)">',
            'Unsafe Link',
            '</a>',
            '</p>',
          ].join(
            '',
          ),
          'Security Heading Important Safe Link Unsafe Link',
        )

        await expect.poll(
          () =>
            editor.textContent ??
            '',
        ).toContain(
          'Security Heading',
        )

        expect(
          editor.querySelector(
            'h2',
          ),
        ).not.toBeNull()

        expect(
          editor.querySelector(
            'strong',
          ),
        ).not.toBeNull()

        expect(
          editor.querySelector(
            'a[href="https://example.com/safe"]',
          ),
        ).not.toBeNull()

        expect(
          editor.querySelector(
            'a[href^="javascript:"]',
          ),
        ).toBeNull()

        expect(
          editor.querySelector(
            '.MsoNormal',
          ),
        ).toBeNull()

        expect(
          editor.querySelector(
            '.MsoHeading2',
          ),
        ).toBeNull()

        expect(
          editor.textContent,
        ).toContain(
          'Unsafe Link',
        )
      },
    )

    it(
      'opens Find and Replace from the real toolbar and replaces every case-insensitive match',
      async () => {
        mountEditor({
          value:
            documentWithText(
              'Alpha beta alpha ALPHA',
            ),
        })

        const editor =
          await waitForEditor()

        const {
          findInput,
          replacementInput,
          status,
        } =
          await openFindReplaceFromToolbar()

        await findInput.fill(
          'alpha',
        )

        await expect
          .element(
            status,
          )
          .toHaveTextContent(
            '1 of 3',
          )

        await replacementInput.fill(
          'gamma',
        )

        const replaceAll =
          page.getByRole(
            'button',
            {
              name:
                'Replace All',
            },
          )

        await expect
          .element(
            replaceAll,
          )
          .toBeEnabled()

        await replaceAll.click()

        await expect.poll(
          () =>
            editor.textContent
              ?.trim() ??
            '',
        ).toBe(
          'gamma beta gamma gamma',
        )
      },
    )

    it(
      'honors Match case in the live Find and Replace surface',
      async () => {
        mountEditor({
          value:
            documentWithText(
              'Alpha alpha ALPHA',
            ),
        })

        await waitForEditor()

        const {
          findInput,
          status,
        } =
          await openFindReplaceFromToolbar()

        await findInput.fill(
          'alpha',
        )

        await expect
          .element(
            status,
          )
          .toHaveTextContent(
            '1 of 3',
          )

        const matchCase =
          page.getByRole(
            'checkbox',
            {
              name:
                'Match case',
            },
          )

        await matchCase.click()

        await expect
          .element(
            status,
          )
          .toHaveTextContent(
            '1 of 1',
          )
      },
    )

    it(
      'allows Find in read-only mode while keeping replacement controls unavailable',
      async () => {
        mountEditor({
          value:
            documentWithText(
              'alpha beta alpha',
            ),

          disabled:
            true,
        })

        await waitForEditor()

        const {
          findInput,
          replacementInput,
          status,
        } =
          await openFindReplaceFromToolbar()

        await findInput.fill(
          'alpha',
        )

        await expect
          .element(
            status,
          )
          .toHaveTextContent(
            '1 of 2',
          )

        await expect
          .element(
            replacementInput,
          )
          .toBeDisabled()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Replace',

                exact:
                  true,
              },
            ),
          )
          .toBeDisabled()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Replace All',
              },
            ),
          )
          .toBeDisabled()
      },
    )

    it(
      'intercepts editor-scoped Ctrl+F and opens the governed Find and Replace surface',
      async () => {
        mountEditor({
          value:
            documentWithText(
              'alpha beta',
            ),
        })

        const editor =
          await waitForEditor()

        editor.focus()

        const keyboardEvent =
          new KeyboardEvent(
            'keydown',
            {
              key:
                'f',

              code:
                'KeyF',

              ctrlKey:
                true,

              bubbles:
                true,

              cancelable:
                true,
            },
          )

        const dispatchResult =
          editor.dispatchEvent(
            keyboardEvent,
          )

        expect(
          dispatchResult,
        ).toBe(
          false,
        )

        expect(
          keyboardEvent.defaultPrevented,
        ).toBe(
          true,
        )

        await expect
          .element(
            page.getByRole(
              'textbox',
              {
                name:
                  'Find',
              },
            ),
          )
          .toBeVisible()
      },
    )
  },
)
