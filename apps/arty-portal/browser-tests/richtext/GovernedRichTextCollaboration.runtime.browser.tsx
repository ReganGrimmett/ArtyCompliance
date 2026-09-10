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

const commentApiMocks =
  vi.hoisted(
    () => ({
      list:
        vi.fn(),

      get:
        vi.fn(),

      create:
        vi.fn(),

      reply:
        vi.fn(),

      resolve:
        vi.fn(),

      reopen:
        vi.fn(),
    }),
  )

vi.mock(
  '../../src/services/api/governedRichTextComments',
  async importOriginal => {
    const actual =
      await importOriginal<
        typeof import(
          '../../src/services/api/governedRichTextComments'
        )
      >()

    return {
      ...actual,

      listGovernedRichTextCommentThreads:
        commentApiMocks.list,

      getGovernedRichTextCommentThread:
        commentApiMocks.get,

      createGovernedRichTextCommentThread:
        commentApiMocks.create,

      addGovernedRichTextCommentReply:
        commentApiMocks.reply,

      resolveGovernedRichTextCommentThread:
        commentApiMocks.resolve,

      reopenGovernedRichTextCommentThread:
        commentApiMocks.reopen,
    }
  },
)

import GovernedRichTextEditor
  from '../../src/components/richtext/GovernedRichTextEditor'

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

const threadId =
  '33333333-3333-3333-3333-333333333333'

const initialCommentId =
  '44444444-4444-4444-4444-444444444444'

const actorId =
  '55555555-5555-5555-5555-555555555555'

const selectedText =
  'review this implementation'

const fullNarrative =
  `Please ${selectedText} before finalizing the assessment.`

const writableContext =
  {
    resourceType:
      'ArtifactNarrative',

    organizationId,
    artifactId,

    fieldKey:
      'Description',

    canCollaborate:
      true,

    canAnchor:
      true,
  } as NonNullable<
    GovernedRichTextEditorProps[
      'commentContext'
    ]
  >

const collaborationOnlyContext =
  {
    ...writableContext,

    canAnchor:
      false,

    canCollaborate:
      true,
  } as NonNullable<
    GovernedRichTextEditorProps[
      'commentContext'
    ]
  >

const readOnlyContext =
  {
    ...writableContext,

    canAnchor:
      false,

    canCollaborate:
      false,
  } as NonNullable<
    GovernedRichTextEditorProps[
      'commentContext'
    ]
  >

function documentWithText(
  text:
    string,
): GovernedRichTextDocument {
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

function buildThread(
  options:
    {
      id?:
        string

      anchorText?:
        string

      resourceId?:
        string

      status?:
        'Open' |
        'Resolved'

      commentId?:
        string

      commentBody?:
        string

      concurrencyToken?:
        string
    } =
      {},
) {
  return {
    threadId:
      options.id ??
      threadId,

    organizationId,

    resourceType:
      'ArtifactNarrative',

    resourceId:
      options.resourceId ??
      artifactId,

    assessmentId:
      null,

    fieldKey:
      'Description',

    anchorTextSnapshot:
      options.anchorText ??
      selectedText,

    status:
      options.status ??
      'Open',

    concurrencyToken:
      options.concurrencyToken ??
      'concurrency-1',

    createdAtUtc:
      '2026-09-09T18:00:00Z',

    updatedAtUtc:
      '2026-09-09T18:00:00Z',

    resolvedAtUtc:
      null,

    resolvedByUserId:
      null,

    comments: [
      {
        commentId:
          options.commentId ??
          initialCommentId,

        threadId:
          options.id ??
          threadId,

        body:
          options.commentBody ??
          'Initial governed comment',

        createdByUserId:
          actorId,

        designation:
          'Assessor',

        accessPath:
          'Organization',

        createdAtUtc:
          '2026-09-09T18:00:00Z',
      },
    ],
  }
}

type RenderOptions = {
  commentContext?:
    GovernedRichTextEditorProps[
      'commentContext'
    ]

  disabled?:
    boolean

  onRequestFlush?:
    () =>
      void |
      Promise<void>

  onChange?:
    (
      value:
        GovernedRichTextDocument |
        null,
    ) => void
}

function renderEditor(
  options:
    RenderOptions =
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
          label="Collaboration Runtime"
          value={
            documentWithText(
              fullNarrative,
            )
          }
          disabled={
            options.disabled ??
            false
          }
          profile="enterpriseNarrative"
          commentContext={
            options.commentContext
          }
          expandable
          onRequestFlush={
            options.onRequestFlush
          }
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

function commentButton() {
  return host?.querySelector<HTMLButtonElement>(
    'button[aria-label="Add comment to selection"]',
  ) ??
    null
}

function tiptapEditor() {
  const editor =
    host?.querySelector<HTMLElement>(
      '.tiptap[contenteditable]',
    ) ??
    null

  if (!editor) {
    throw new Error(
      'TipTap contenteditable runtime surface was not found.',
    )
  }

  return editor
}

async function waitForEditor() {
  await expect.poll(
    () =>
      host?.querySelector(
        '.tiptap[contenteditable]',
      ) ??
      null,
  ).not.toBeNull()
}

async function waitForCommentListCall() {
  await expect.poll(
    () =>
      commentApiMocks.list.mock
        .calls.length,
  ).toBeGreaterThan(
    0,
  )
}

async function selectEditorText(
  text:
    string,
) {
  const editor =
    tiptapEditor()

  editor.focus()

  const walker =
    document.createTreeWalker(
      editor,
      NodeFilter.SHOW_TEXT,
  )

  let target:
    Text |
    null =
      null

  let offset =
    -1

  while (
    walker.nextNode()
  ) {
    const node =
      walker.currentNode

    if (
      !(node instanceof Text)
    ) {
      continue
    }

    const candidate =
      node.data.indexOf(
        text,
      )

    if (candidate >= 0) {
      target =
        node

      offset =
        candidate

      break
    }
  }

  if (
    !target ||
    offset < 0
  ) {
    throw new Error(
      `Unable to locate selection text: ${text}`,
    )
  }

  const range =
    document.createRange()

  range.setStart(
    target,
    offset,
  )

  range.setEnd(
    target,
    offset +
      text.length,
  )

  const selection =
    window.getSelection()

  if (!selection) {
    throw new Error(
      'Browser Selection API is unavailable.',
    )
  }

  selection.removeAllRanges()
  selection.addRange(
    range,
  )

  document.dispatchEvent(
    new Event(
      'selectionchange',
    ),
  )

  editor.dispatchEvent(
    new MouseEvent(
      'mouseup',
      {
        bubbles:
          true,
      },
    ),
  )

  await expect.poll(
    () =>
      window.getSelection()
        ?.toString()
        .trim() ??
      '',
  ).toBe(
    text,
  )

  await new Promise<void>(
    resolve =>
      globalThis.setTimeout(
        resolve,
        25,
      ),
  )
}

async function openCommentCreation() {
  await selectEditorText(
    selectedText,
  )

  const button =
    page.getByRole(
      'button',
      {
        name:
          'Add comment to selection',
      },
    )

  await expect
    .element(
      button,
    )
    .toBeEnabled()

  await button.click()

  await expect
    .element(
      page.getByText(
        'Add Governed Comment',
      ),
    )
    .toBeVisible()
}

beforeEach(
  () => {
    vi.clearAllMocks()

    commentApiMocks.list
      .mockResolvedValue(
        [],
      )

    commentApiMocks.get
      .mockRejectedValue(
        new Error(
          'Unexpected thread lookup in collaboration runtime test.',
        ),
      )

    commentApiMocks.create
      .mockImplementation(
        async (
          _context:
            unknown,
          request:
            {
              threadId:
                string

              initialCommentId:
                string

              anchorTextSnapshot:
                string

              initialCommentBody:
                string
            },
        ) =>
          buildThread({
            id:
              request.threadId,

            commentId:
              request.initialCommentId,

            anchorText:
              request.anchorTextSnapshot,

            commentBody:
              request.initialCommentBody,
          }),
      )

    commentApiMocks.reply
      .mockRejectedValue(
        new Error(
          'Unexpected reply in collaboration runtime test.',
        ),
      )

    commentApiMocks.resolve
      .mockRejectedValue(
        new Error(
          'Unexpected resolve in collaboration runtime test.',
        ),
      )

    commentApiMocks.reopen
      .mockRejectedValue(
        new Error(
          'Unexpected reopen in collaboration runtime test.',
        ),
      )

    host =
      document.createElement(
        'div',
      )

    host.setAttribute(
      'data-arty-collaboration-runtime-host',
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

    window.getSelection()
      ?.removeAllRanges()

    await userEvent.cleanup()
  },
)

describe(
  'Governed rich-text real Chromium collaboration runtime',
  () => {
    it(
      'loads exact scoped comment threads and renders the shared discussion surface',
      async () => {
        commentApiMocks.list
          .mockResolvedValue([
            buildThread(),
          ])

        renderEditor({
          commentContext:
            writableContext,

          onRequestFlush:
            () =>
              undefined,
        })

        await waitForEditor()
        await waitForCommentListCall()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Comments (1)',
              },
            ),
          )
          .toBeVisible()

        await page
          .getByRole(
            'button',
            {
              name:
                'Comments (1)',
            },
          )
          .click()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  /Open 1 message review this implementation/i,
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
                  'Resolve',
              },
            ),
          )
          .toBeVisible()

        await expect
          .element(
            page.getByRole(
              'textbox',
              {
                name:
                  'Reply',
              },
            ),
          )
          .toBeVisible()

        expect(
          commentApiMocks.list
            .mock.calls[0][0],
        ).toMatchObject({
          resourceType:
            'ArtifactNarrative',

          organizationId,
          artifactId,

          fieldKey:
            'Description',
        })
      },
    )

    it(
      'separates collaboration permission from anchor permission in read-only narrative viewing',
      async () => {
        commentApiMocks.list
          .mockResolvedValue([
            buildThread(),
          ])

        renderEditor({
          commentContext:
            collaborationOnlyContext,

          disabled:
            true,
        })

        await waitForEditor()
        await waitForCommentListCall()

        expect(
          commentButton(),
        ).toBeNull()

        await page
          .getByRole(
            'button',
            {
              name:
                'Comments (1)',
            },
          )
          .click()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Resolve',
              },
            ),
          )
          .toBeVisible()

        await expect
          .element(
            page.getByRole(
              'textbox',
              {
                name:
                  'Reply',
              },
            ),
          )
          .toBeVisible()
      },
    )

    it(
      'keeps collaboration fully read only when canCollaborate and canAnchor are both denied',
      async () => {
        commentApiMocks.list
          .mockResolvedValue([
            buildThread(),
          ])

        renderEditor({
          commentContext:
            readOnlyContext,

          disabled:
            true,
        })

        await waitForEditor()
        await waitForCommentListCall()

        expect(
          commentButton(),
        ).toBeNull()

        await page
          .getByRole(
            'button',
            {
              name:
                'Comments (1)',
            },
          )
          .click()

        expect(
          host?.querySelector(
            'textarea',
          ) ??
          null,
        ).toBeNull()

        expect(
          Array.from(
            host?.querySelectorAll(
              'button',
            ) ??
              [],
          ).some(
            button =>
              button.textContent
                ?.trim() ===
              'Resolve',
          ),
        ).toBe(
          false,
        )
      },
    )

    it(
      'disables comment creation for an empty selection before calling the collaboration API',
      async () => {
        const flush =
          vi.fn()

        renderEditor({
          commentContext:
            writableContext,

          onRequestFlush:
            flush,
        })

        await waitForEditor()
        await waitForCommentListCall()

        const button =
          page.getByRole(
            'button',
            {
              name:
                'Add comment to selection',
            },
          )

        await expect
          .element(
            button,
          )
          .toBeDisabled()

        expect(
          commentApiMocks.create,
        ).not.toHaveBeenCalled()

        expect(
          flush,
        ).not.toHaveBeenCalled()
      },
    )
    it(
      'opens governed comment creation only for an actual live text selection',
      async () => {
        renderEditor({
          commentContext:
            writableContext,

          onRequestFlush:
            () =>
              undefined,
        })

        await waitForEditor()
        await waitForCommentListCall()

        await openCommentCreation()

        await expect
          .element(
            page.getByText(
              `Commenting on: “${selectedText}”`,
            ),
          )
          .toBeVisible()

        await expect
          .element(
            page.getByRole(
              'textbox',
              {
                name:
                  'Comment',
              },
            ),
          )
          .toBeVisible()

        expect(
          commentApiMocks.create,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'creates the scoped sidecar thread before applying the anchor and canonical flush',
      async () => {
        const order:
          string[] =
            []

        commentApiMocks.create
          .mockImplementation(
            async (
              _context:
                unknown,
              request:
                {
                  threadId:
                    string

                  initialCommentId:
                    string

                  anchorTextSnapshot:
                    string

                  initialCommentBody:
                    string
                },
            ) => {
              order.push(
                'create-thread',
              )

              return buildThread({
                id:
                  request.threadId,

                commentId:
                  request.initialCommentId,

                anchorText:
                  request.anchorTextSnapshot,

                commentBody:
                  request.initialCommentBody,
              })
            },
          )

        const flush =
          vi.fn(
            async () => {
              order.push(
                'flush-document',
              )
            },
          )

        let latest:
          GovernedRichTextDocument |
          null =
            null

        renderEditor({
          commentContext:
            writableContext,

          onRequestFlush:
            flush,

          onChange:
            next => {
              latest =
                next
            },
        })

        await waitForEditor()
        await waitForCommentListCall()
        await openCommentCreation()

        await page.getByRole(
              'textbox',
              {
                name:
                  'Comment',
              },
            )
          .fill(
            'Runtime collaboration comment',
          )

        await page
          .getByRole(
            'button',
            {
              name:
                'Add Comment',
            },
          )
          .click()

        await expect.poll(
          () =>
            commentApiMocks.create
              .mock.calls.length,
        ).toBe(
          1,
        )

        await expect.poll(
          () =>
            flush.mock
              .calls.length,
        ).toBe(
          1,
        )

        expect(
          order,
        ).toEqual([
          'create-thread',
          'flush-document',
        ])

        const createRequest =
          commentApiMocks.create
            .mock.calls[0][1]

        expect(
          createRequest.anchorTextSnapshot,
        ).toBe(
          selectedText,
        )

        expect(
          createRequest.initialCommentBody,
        ).toBe(
          'Runtime collaboration comment',
        )

        expect(
          createRequest.threadId,
        ).toMatch(
          /^[0-9a-f-]{36}$/i,
        )

        expect(
          createRequest.initialCommentId,
        ).toMatch(
          /^[0-9a-f-]{36}$/i,
        )

        await expect.poll(
          () =>
            host?.querySelector(
              '[data-arty-comment-anchor="true"]',
            ) ??
            null,
        ).not.toBeNull()

        const anchor =
          host?.querySelector<HTMLElement>(
            '[data-arty-comment-anchor="true"]',
          ) ??
          null

        expect(
          anchor?.getAttribute(
            'data-thread-id',
          ),
        ).toBe(
          createRequest.threadId,
        )

        expect(
          latest,
        ).not.toBeNull()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Comments (1)',
              },
            ),
          )
          .toBeVisible()
      },
    )

    it(
      'fails closed when a collaboration response escapes the exact governed resource scope',
      async () => {
        commentApiMocks.create
          .mockImplementation(
            async (
              _context:
                unknown,
              request:
                {
                  threadId:
                    string

                  initialCommentId:
                    string

                  anchorTextSnapshot:
                    string

                  initialCommentBody:
                    string
                },
            ) =>
              buildThread({
                id:
                  request.threadId,

                commentId:
                  request.initialCommentId,

                anchorText:
                  request.anchorTextSnapshot,

                commentBody:
                  request.initialCommentBody,

                resourceId:
                  '99999999-9999-9999-9999-999999999999',
              }),
          )

        const flush =
          vi.fn()

        renderEditor({
          commentContext:
            writableContext,

          onRequestFlush:
            flush,
        })

        await waitForEditor()
        await waitForCommentListCall()
        await openCommentCreation()

        await page.getByRole(
              'textbox',
              {
                name:
                  'Comment',
              },
            )
          .fill(
            'Scope escape attempt',
          )

        await page
          .getByRole(
            'button',
            {
              name:
                'Add Comment',
            },
          )
          .click()

        await expect
          .element(
            page.getByText(
              'Arty rejected a created comment thread that did not match the exact governed field scope.',
            ),
          )
          .toBeVisible()

        expect(
          flush,
        ).not.toHaveBeenCalled()

        expect(
          host?.querySelector(
            '[data-arty-comment-anchor="true"]',
          ) ??
          null,
        ).toBeNull()
      },
    )

    it(
      'retains the append-only thread and local anchor when canonical document flush fails',
      async () => {
        const flush =
          vi.fn(
            async () => {
              throw new Error(
                'Synthetic concurrency failure',
              )
            },
          )

        renderEditor({
          commentContext:
            writableContext,

          onRequestFlush:
            flush,
        })

        await waitForEditor()
        await waitForCommentListCall()
        await openCommentCreation()

        await page.getByRole(
              'textbox',
              {
                name:
                  'Comment',
              },
            )
          .fill(
            'Retained append-only history',
          )

        await page
          .getByRole(
            'button',
            {
              name:
                'Add Comment',
            },
          )
          .click()

        await expect.poll(
          () =>
            commentApiMocks.create
              .mock.calls.length,
        ).toBe(
          1,
        )

        await expect.poll(
          () =>
            flush.mock
              .calls.length,
        ).toBe(
          1,
        )

        await expect.poll(
          () =>
            host?.querySelector(
              '[data-arty-comment-anchor="true"]',
            ) ??
            null,
        ).not.toBeNull()

        await expect
          .element(
            page.getByText(
              /thread and local anchor were created, but the rich-text document has not synchronized yet/i,
            ),
          )
          .toBeVisible()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Comments (1)',
              },
            ),
          )
          .toBeVisible()
      },
    )
  },
)
