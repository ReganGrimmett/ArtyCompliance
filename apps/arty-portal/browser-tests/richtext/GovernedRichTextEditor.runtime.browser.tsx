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

let root:
  Root |
  null =
    null

let host:
  HTMLDivElement |
  null =
    null

let originalBodyOverflow =
  ''

let originalBodyPaddingRight =
  ''

const runtimeLabel =
  'Runtime Narrative'

const focusableSelector =
  [
    'a[href]',
    'button:not([disabled])',
    'input:not([disabled]):not([type="hidden"])',
    'select:not([disabled])',
    'textarea:not([disabled])',
    '[contenteditable="true"]',
    '[tabindex]:not([tabindex="-1"])',
  ].join(
    ',',
  )

function visibleFocusableElements(
  rootElement:
    HTMLElement,
) {
  return Array.from(
    rootElement.querySelectorAll<HTMLElement>(
      focusableSelector,
    ),
  ).filter(
    element => {
      if (
        element.getAttribute(
          'aria-hidden',
        ) ===
        'true'
      ) {
        return false
      }

      const style =
        window.getComputedStyle(
          element,
        )

      return (
        style.display !==
          'none' &&
        style.visibility !==
          'hidden' &&
        element.getClientRects()
          .length >
          0
      )
    },
  )
}

function mountEditor() {
  host =
    document.createElement(
      'div',
    )

  host.setAttribute(
    'data-arty-browser-runtime-host',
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
          label={
            runtimeLabel
          }
          value={
            null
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

async function expandEditor() {
  const expandButton =
    page.getByRole(
      'button',
      {
        name:
          'Expand editor',
      },
    )

  await expect
    .element(
      expandButton,
    )
    .toBeVisible()

  await expandButton.click()

  const dialog =
    page.getByRole(
      'dialog',
      {
        name:
          `Expanded ${runtimeLabel} editor`,
      },
    )

  await expect
    .element(
      dialog,
    )
    .toBeVisible()

  return {
    expandButton,
    dialog,
  }
}

beforeEach(
  () => {
    originalBodyOverflow =
      document.body.style
        .overflow

    originalBodyPaddingRight =
      document.body.style
        .paddingRight

    document.body.style.overflow =
      'auto'

    document.body.style.paddingRight =
      '7px'

    mountEditor()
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

    document.body.style.overflow =
      originalBodyOverflow

    document.body.style.paddingRight =
      originalBodyPaddingRight
  },
)

describe(
  'Governed rich-text real Chromium expanded runtime',
  () => {
    it(
      'renders a modal full-viewport editor and locks background scrolling',
      async () => {
        const {
          dialog,
        } =
          await expandEditor()

        await expect
          .element(
            dialog,
          )
          .toHaveAttribute(
            'aria-modal',
            'true',
          )

        await expect.poll(
          () =>
            document.body.style
              .overflow,
        ).toBe(
          'hidden',
        )

        const dialogElement =
          dialog.element() as
            HTMLElement

        const style =
          window.getComputedStyle(
            dialogElement,
          )

        expect(
          style.position,
        ).toBe(
          'fixed',
        )

        expect(
          style.overflow,
        ).toBe(
          'hidden',
        )

        const rect =
          dialogElement
            .getBoundingClientRect()

        expect(
          Math.abs(
            rect.left,
          ),
        ).toBeLessThan(
          1,
        )

        expect(
          Math.abs(
            rect.top,
          ),
        ).toBeLessThan(
          1,
        )

        expect(
          Math.abs(
            rect.width -
              window.innerWidth,
          ),
        ).toBeLessThan(
          2,
        )

        expect(
          Math.abs(
            rect.height -
              window.innerHeight,
          ),
        ).toBeLessThan(
          2,
        )
      },
    )

    it(
      'preserves the same TipTap editor DOM instance when entering expanded mode',
      async () => {
        await expect.poll(
          () =>
            host?.querySelector(
              '.tiptap',
            ) ??
            null,
        ).not.toBeNull()

        const inlineEditor =
          host?.querySelector(
            '.tiptap',
          )

        await expandEditor()

        const expandedEditor =
          host?.querySelector(
            '.tiptap',
          )

        expect(
          expandedEditor,
        ).toBe(
          inlineEditor,
        )
      },
    )

    it(
      'closes with Escape, restores body presentation, and returns focus to the expand control',
      async () => {
        await expandEditor()

        await userEvent.keyboard(
          '{Escape}',
        )

        await expect.poll(
          () =>
            document.querySelector(
              '[data-arty-expanded-rich-text-workspace="true"]',
            ),
        ).toBeNull()

        await expect.poll(
          () =>
            document.body.style
              .overflow,
        ).toBe(
          'auto',
        )

        await expect.poll(
          () =>
            document.body.style
              .paddingRight,
        ).toBe(
          '7px',
        )

        await expect.poll(
          () =>
            document.activeElement
              ?.getAttribute(
                'aria-label',
              ),
        ).toBe(
          'Expand editor',
        )
      },
    )

    it(
      'closes through the explicit header control and restores focus',
      async () => {
        await expandEditor()

        const closeButton =
          page.getByRole(
            'button',
            {
              name:
                `Close expanded ${runtimeLabel} editor`,
            },
          )

        await expect
          .element(
            closeButton,
          )
          .toBeVisible()

        await closeButton.click()

        await expect.poll(
          () =>
            document.querySelector(
              '[data-arty-expanded-rich-text-workspace="true"]',
            ),
        ).toBeNull()

        await expect.poll(
          () =>
            document.activeElement
              ?.getAttribute(
                'aria-label',
              ),
        ).toBe(
          'Expand editor',
        )
      },
    )

    it(
      'wraps forward Tab navigation from the final control to the first control',
      async () => {
        const {
          dialog,
        } =
          await expandEditor()

        const dialogElement =
          dialog.element() as
            HTMLElement

        const focusable =
          visibleFocusableElements(
            dialogElement,
          )

        expect(
          focusable.length,
        ).toBeGreaterThan(
          1,
        )

        const first =
          focusable[0]

        const last =
          focusable[
            focusable.length -
            1
          ]

        expect(
          first,
        ).toBeTruthy()

        expect(
          last,
        ).toBeTruthy()

        last?.focus()

        expect(
          document.activeElement,
        ).toBe(
          last,
        )

        await userEvent.tab()

        expect(
          document.activeElement,
        ).toBe(
          first,
        )
      },
    )

    it(
      'wraps reverse Tab navigation from the first control to the final control',
      async () => {
        const {
          dialog,
        } =
          await expandEditor()

        const dialogElement =
          dialog.element() as
            HTMLElement

        const focusable =
          visibleFocusableElements(
            dialogElement,
          )

        expect(
          focusable.length,
        ).toBeGreaterThan(
          1,
        )

        const first =
          focusable[0]

        const last =
          focusable[
            focusable.length -
            1
          ]

        first?.focus()

        expect(
          document.activeElement,
        ).toBe(
          first,
        )

        await userEvent.tab({
          shift:
            true,
        })

        expect(
          document.activeElement,
        ).toBe(
          last,
        )
      },
    )
  },
)
