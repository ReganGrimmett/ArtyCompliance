
import {
  createRoot,
} from 'react-dom/client'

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
} from 'vitest/browser'

import GovernedRichTextEditor
  from '../../src/components/richtext/GovernedRichTextEditor'

import type {
  GovernedRichTextCommentContext,
  GovernedRichTextCommentResult,
  GovernedRichTextCommentThreadResult,
} from '../../src/services/api/governedRichTextComments'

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

const organizationId =
  '11111111-1111-4111-8111-111111111111'

const artifactId =
  '22222222-2222-4222-8222-222222222222'

const escapedArtifactId =
  '99999999-9999-4999-8999-999999999999'

const threadId =
  '33333333-3333-4333-8333-333333333333'

const creatorId =
  '44444444-4444-4444-8444-444444444444'

const initialCommentId =
  '55555555-5555-4555-8555-555555555555'

const concurrencyOne =
  'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa'

const concurrencyTwo =
  'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb'

const concurrencyThree =
  'cccccccc-cccc-4ccc-8ccc-cccccccccccc'

const createdAtUtc =
  '2026-09-09T18:00:00Z'

const resolvedAtUtc =
  '2026-09-09T18:10:00Z'

const lifecycleAnchor =
  'lifecycle anchor'

const commentContext:
  GovernedRichTextCommentContext = {
    resourceType:
      'ArtifactNarrative',

    organizationId,

    artifactId,

    fieldKey:
      'Description',

    canCollaborate:
      true,

    canAnchor:
      false,
  }

const mountedRoots:
  Array<{
    root:
      ReturnType<typeof createRoot>
    container:
      HTMLDivElement
  }> = []

function makeComment(
  commentId: string,
  body: string,
): GovernedRichTextCommentResult {
  return {
    commentId,

    threadId,

    body,

    createdByUserId:
      creatorId,

    actorOrganizationId:
      organizationId,

    accessPath:
      'Direct',

    designation:
      'Reviewer',

    accessGrantId:
      null,

    createdAtUtc,
  }
}

const initialComment =
  makeComment(
    initialCommentId,
    'Initial lifecycle comment',
  )

function makeThread(
  overrides:
    Partial<GovernedRichTextCommentThreadResult> =
      {},
): GovernedRichTextCommentThreadResult {
  return {
    threadId,

    organizationId,

    resourceType:
      'ArtifactNarrative',

    resourceId:
      artifactId,

    assessmentId:
      null,

    fieldKey:
      'Description',

    anchorTextSnapshot:
      lifecycleAnchor,

    status:
      'Open',

    createdByUserId:
      creatorId,

    actorOrganizationId:
      organizationId,

    accessPath:
      'Direct',

    designation:
      'Reviewer',

    accessGrantId:
      null,

    createdAtUtc,

    resolvedByUserId:
      null,

    resolvedAtUtc:
      null,

    concurrencyToken:
      concurrencyOne,

    comments: [
      initialComment,
    ],

    ...overrides,
  }
}

type ReplyRequest = {
  commentId: string
  expectedConcurrencyToken: string
  body: string
}

function replyRequestAt(
  index: number,
) {
  return (
    commentApiMocks.reply
      .mock.calls[
        index
      ]?.[2] ??
    null
  ) as ReplyRequest | null
}

function renderLifecycle(
  thread:
    GovernedRichTextCommentThreadResult =
      makeThread(),
) {
  commentApiMocks.list
    .mockResolvedValue(
      [
        thread,
      ],
    )

  commentApiMocks.get
    .mockResolvedValue(
      thread,
    )

  const onChange =
    vi.fn()

  const onRequestFlush =
    vi.fn()

  const container =
    document.createElement(
      'div',
    )

  document.body.appendChild(
    container,
  )

  const root =
    createRoot(
      container,
    )

  mountedRoots.push({
    root,
    container,
  })

  root.render(
    <GovernedRichTextEditor
      label="Lifecycle narrative"
      value={null}
      profile="enterpriseNarrative"
      commentContext={
        commentContext
      }
      onChange={
        onChange
      }
      onRequestFlush={
        onRequestFlush
      }
    />,
  )

  return {
    onChange,
    onRequestFlush,
  }
}

async function openLifecycleThread() {
  const commentsToggle =
    page.getByRole(
      'button',
      {
        name:
          'Comments (1)',
      },
    )

  await expect
    .element(
      commentsToggle,
    )
    .toBeVisible()

  await commentsToggle
    .click()

  const threadButton =
    page.getByRole(
      'button',
      {
        name:
          /Open 1 message lifecycle anchor/i,
      },
    )

  await expect
    .element(
      threadButton,
    )
    .toBeVisible()

  await threadButton
    .click()

  const reply =
    page.getByRole(
      'textbox',
      {
        name:
          'Reply',
      },
    )

  await expect
    .element(
      reply,
    )
    .toBeVisible()

  return reply
}

describe(
  'Governed rich-text real Chromium comment lifecycle runtime',
  () => {
    beforeEach(
      () => {
        vi.resetAllMocks()
      },
    )

    afterEach(
      () => {
        while (
          mountedRoots.length > 0
        ) {
          const mounted =
            mountedRoots.pop()

          if (!mounted) {
            continue
          }

          mounted.root.unmount()
          mounted.container.remove()
        }
      },
    )

    it(
      'replies with the current thread concurrency token and publishes the returned canonical thread',
      async () => {
        const replyBody =
          'Lifecycle reply one'

        commentApiMocks.reply
          .mockImplementation(
            async (
              _context: unknown,
              _threadId: string,
              request:
                ReplyRequest,
            ) =>
              makeThread({
                concurrencyToken:
                  concurrencyTwo,

                comments: [
                  initialComment,
                  makeComment(
                    request.commentId,
                    request.body,
                  ),
                ],
              }),
          )

        const {
          onRequestFlush,
        } =
          renderLifecycle()

        const reply =
          await openLifecycleThread()

        onRequestFlush
          .mockClear()

        await reply.fill(
          replyBody,
        )

        await page
          .getByRole(
            'button',
            {
              name:
                'Add Reply',
            },
          )
          .click()

        await expect.poll(
          () =>
            commentApiMocks.reply
              .mock.calls.length,
        ).toBe(
          1,
        )

        const request =
          replyRequestAt(
            0,
          )

        expect(
          request,
        ).not.toBeNull()

        expect(
          request
            ?.expectedConcurrencyToken,
        ).toBe(
          concurrencyOne,
        )

        expect(
          request?.body,
        ).toBe(
          replyBody,
        )

        expect(
          request?.commentId,
        ).toMatch(
          /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i,
        )

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  /Open 2 messages lifecycle anchor/i,
              },
            ),
          )
          .toBeVisible()

        await expect
          .element(
            page.getByText(
              replyBody,
            ),
          )
          .toBeVisible()

        expect(
          onRequestFlush,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'retains the same generated comment identity across a same-body retry after a stale concurrency failure',
      async () => {
        const replyBody =
          'Retry this lifecycle reply'

        commentApiMocks.reply
          .mockRejectedValueOnce(
            new Error(
              'stale lifecycle concurrency',
            ),
          )
          .mockImplementationOnce(
            async (
              _context: unknown,
              _threadId: string,
              request:
                ReplyRequest,
            ) =>
              makeThread({
                concurrencyToken:
                  concurrencyTwo,

                comments: [
                  initialComment,
                  makeComment(
                    request.commentId,
                    request.body,
                  ),
                ],
              }),
          )

        const {
          onRequestFlush,
        } =
          renderLifecycle()

        const reply =
          await openLifecycleThread()

        onRequestFlush
          .mockClear()

        await reply.fill(
          replyBody,
        )

        const addReply =
          page.getByRole(
            'button',
            {
              name:
                'Add Reply',
            },
          )

        await addReply
          .click()

        await expect.poll(
          () =>
            commentApiMocks.reply
              .mock.calls.length,
        ).toBe(
          1,
        )

        await expect
          .element(
            page.getByText(
              'stale lifecycle concurrency',
            ),
          )
          .toBeVisible()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Refresh',
              },
            ),
          )
          .toBeVisible()

        const firstRequest =
          replyRequestAt(
            0,
          )

        await addReply
          .click()

        await expect.poll(
          () =>
            commentApiMocks.reply
              .mock.calls.length,
        ).toBe(
          2,
        )

        const secondRequest =
          replyRequestAt(
            1,
          )

        expect(
          firstRequest
            ?.commentId,
        ).toBe(
          secondRequest
            ?.commentId,
        )

        expect(
          firstRequest
            ?.expectedConcurrencyToken,
        ).toBe(
          concurrencyOne,
        )

        expect(
          secondRequest
            ?.expectedConcurrencyToken,
        ).toBe(
          concurrencyOne,
        )

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  /Open 2 messages lifecycle anchor/i,
              },
            ),
          )
          .toBeVisible()

        expect(
          onRequestFlush,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'generates a new reply identity when the retry body changes',
      async () => {
        const firstBody =
          'Original failed reply'

        const secondBody =
          'Changed retry reply'

        commentApiMocks.reply
          .mockRejectedValueOnce(
            new Error(
              'stale lifecycle concurrency',
            ),
          )
          .mockImplementationOnce(
            async (
              _context: unknown,
              _threadId: string,
              request:
                ReplyRequest,
            ) =>
              makeThread({
                concurrencyToken:
                  concurrencyTwo,

                comments: [
                  initialComment,
                  makeComment(
                    request.commentId,
                    request.body,
                  ),
                ],
              }),
          )

        const {
          onRequestFlush,
        } =
          renderLifecycle()

        const reply =
          await openLifecycleThread()

        onRequestFlush
          .mockClear()

        await reply.fill(
          firstBody,
        )

        const addReply =
          page.getByRole(
            'button',
            {
              name:
                'Add Reply',
            },
          )

        await addReply
          .click()

        await expect.poll(
          () =>
            commentApiMocks.reply
              .mock.calls.length,
        ).toBe(
          1,
        )

        const firstRequest =
          replyRequestAt(
            0,
          )

        await reply.fill(
          secondBody,
        )

        await addReply
          .click()

        await expect.poll(
          () =>
            commentApiMocks.reply
              .mock.calls.length,
        ).toBe(
          2,
        )

        const secondRequest =
          replyRequestAt(
            1,
          )

        expect(
          firstRequest
            ?.commentId,
        ).not.toBe(
          secondRequest
            ?.commentId,
        )

        expect(
          secondRequest
            ?.body,
        ).toBe(
          secondBody,
        )

        await expect
          .element(
            page.getByText(
              secondBody,
            ),
          )
          .toBeVisible()

        expect(
          onRequestFlush,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'resolves and reopens with each returned concurrency token while toggling reply authoring',
      async () => {
        const resolved =
          makeThread({
            status:
              'Resolved',

            concurrencyToken:
              concurrencyTwo,

            resolvedByUserId:
              creatorId,

            resolvedAtUtc,
          })

        const reopened =
          makeThread({
            status:
              'Open',

            concurrencyToken:
              concurrencyThree,

            resolvedByUserId:
              null,

            resolvedAtUtc:
              null,
          })

        commentApiMocks.resolve
          .mockResolvedValue(
            resolved,
          )

        commentApiMocks.reopen
          .mockResolvedValue(
            reopened,
          )

        const {
          onRequestFlush,
        } =
          renderLifecycle()

        await openLifecycleThread()

        onRequestFlush
          .mockClear()

        await page
          .getByRole(
            'button',
            {
              name:
                'Resolve',
            },
          )
          .click()

        await expect.poll(
          () =>
            commentApiMocks.resolve
              .mock.calls.length,
        ).toBe(
          1,
        )

        expect(
          commentApiMocks.resolve
            .mock.calls[0]?.[1],
        ).toBe(
          threadId,
        )

        expect(
          commentApiMocks.resolve
            .mock.calls[0]?.[2],
        ).toBe(
          concurrencyOne,
        )

        const reopen =
          page.getByRole(
            'button',
            {
              name:
                'Reopen',
            },
          )

        await expect
          .element(
            reopen,
          )
          .toBeVisible()

        await expect.poll(
          () =>
            document.body.textContent
              ?.includes(
                'Add Reply',
              ) ??
            false,
        ).toBe(
          false,
        )

        await reopen.click()

        await expect.poll(
          () =>
            commentApiMocks.reopen
              .mock.calls.length,
        ).toBe(
          1,
        )

        expect(
          commentApiMocks.reopen
            .mock.calls[0]?.[1],
        ).toBe(
          threadId,
        )

        expect(
          commentApiMocks.reopen
            .mock.calls[0]?.[2],
        ).toBe(
          concurrencyTwo,
        )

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

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Add Reply',
              },
            ),
          )
          .toBeVisible()

        expect(
          onRequestFlush,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'fails closed when a reply response escapes the exact governed field scope without narrative flush',
      async () => {
        const replyBody =
          'Scoped lifecycle reply'

        commentApiMocks.reply
          .mockImplementation(
            async (
              _context: unknown,
              _threadId: string,
              request:
                ReplyRequest,
            ) =>
              makeThread({
                resourceId:
                  escapedArtifactId,

                concurrencyToken:
                  concurrencyTwo,

                comments: [
                  initialComment,
                  makeComment(
                    request.commentId,
                    request.body,
                  ),
                ],
              }),
          )

        const {
          onRequestFlush,
        } =
          renderLifecycle()

        const reply =
          await openLifecycleThread()

        onRequestFlush
          .mockClear()

        await reply.fill(
          replyBody,
        )

        await page
          .getByRole(
            'button',
            {
              name:
                'Add Reply',
            },
          )
          .click()

        await expect.poll(
          () =>
            commentApiMocks.reply
              .mock.calls.length,
        ).toBe(
          1,
        )

        await expect
          .element(
            page.getByText(
              'Arty rejected a collaboration response that did not match the exact governed field scope.',
            ),
          )
          .toBeVisible()

        await expect
          .element(
            page.getByRole(
              'button',
              {
                name:
                  'Refresh',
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
                  /Open 1 message lifecycle anchor/i,
              },
            ),
          )
          .toBeVisible()

        expect(
          onRequestFlush,
        ).not.toHaveBeenCalled()
      },
    )
  },
)
