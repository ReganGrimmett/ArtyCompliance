import type {
  Editor,
} from '@tiptap/react'

import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from 'react'

import GovernedRichTextCommentsPanel
  from './GovernedRichTextCommentsPanel'

import {
  addGovernedRichTextCommentReply,
  createGovernedRichTextCommentThread,
  getGovernedRichTextCommentThread,
  listGovernedRichTextCommentThreads,
  maximumGovernedRichTextAnchorTextLength,
  maximumGovernedRichTextCommentBodyLength,
  reopenGovernedRichTextCommentThread,
  resolveGovernedRichTextCommentThread,
} from '../../services/api/governedRichTextComments'

import type {
  GovernedRichTextCommentContext,
  GovernedRichTextCommentThreadResult,
} from '../../services/api/governedRichTextComments'

type SelectionSnapshot = {
  from: number
  to: number
  text: string
  contextKey: string
}

type PendingCreateIdentity = {
  threadId: string
  initialCommentId: string
  body:
    string | null
}

type PendingReplyIdentity = {
  threadId: string
  commentId: string
  body: string
}

type Options = {
  editor:
    Editor | null

  commentContext?:
    GovernedRichTextCommentContext

  onRequestFlush?: () =>
    void |
    Promise<void>
}

const commentThreadIdPattern =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

function sameIdentifier(
  left:
    string |
    null |
    undefined,
  right:
    string |
    null |
    undefined,
) {
  return (
    left ??
    ''
  )
    .trim()
    .toLowerCase() ===
    (
      right ??
      ''
    )
      .trim()
      .toLowerCase()
}

function commentContextIdentity(
  context:
    GovernedRichTextCommentContext |
    undefined,
) {
  if (!context) {
    return ''
  }

  if (
    context.resourceType ===
    'ArtifactNarrative'
  ) {
    return [
      context.resourceType,
      context.organizationId
        .trim()
        .toLowerCase(),
      context.artifactId
        .trim()
        .toLowerCase(),
      context.fieldKey,
    ].join(
      ':',
    )
  }

  return [
    context.resourceType,
    context.organizationId
      .trim()
      .toLowerCase(),
    context.assessmentId
      .trim()
      .toLowerCase(),
    context.assessmentNodeId
      .trim()
      .toLowerCase(),
    context.fieldKey,
  ].join(
    ':',
  )
}

function threadMatchesContext(
  thread:
    GovernedRichTextCommentThreadResult,
  context:
    GovernedRichTextCommentContext,
) {
  if (
    !sameIdentifier(
      thread.organizationId,
      context.organizationId,
    ) ||
    thread.resourceType !==
      context.resourceType ||
    thread.fieldKey !==
      context.fieldKey
  ) {
    return false
  }

  if (
    context.resourceType ===
    'ArtifactNarrative'
  ) {
    return (
      sameIdentifier(
        thread.resourceId,
        context.artifactId,
      ) &&
      thread.assessmentId ===
        null
    )
  }

  return (
    sameIdentifier(
      thread.resourceId,
      context.assessmentNodeId,
    ) &&
    sameIdentifier(
      thread.assessmentId,
      context.assessmentId,
    )
  )
}

function collaborationErrorMessage(
  caught: unknown,
) {
  if (
    caught instanceof
    Error
  ) {
    return caught.message
  }

  return 'Governed rich-text collaboration failed.'
}

function normalizedSelectionText(
  editor: Editor,
  from: number,
  to: number,
) {
  return editor.state.doc
    .textBetween(
      from,
      to,
      ' ',
      ' ',
    )
    .replace(
      /\s+/g,
      ' ',
    )
    .trim()
}

function selectionContainsCommentAnchor(
  editor: Editor,
  from: number,
  to: number,
) {
  let found =
    false

  editor.state.doc.nodesBetween(
    from,
    to,
    node => {
      if (
        node.marks.some(
          mark =>
            mark.type.name ===
            'artyCommentAnchor',
        )
      ) {
        found =
          true
      }
    },
  )

  return found
}

function selectionContainsNonTextAtom(
  editor: Editor,
  from: number,
  to: number,
) {
  let found =
    false

  editor.state.doc.nodesBetween(
    from,
    to,
    node => {
      if (
        node.isAtom &&
        !node.isText
      ) {
        found =
          true
      }
    },
  )

  return found
}

function rangeStillMatches(
  editor: Editor,
  selection:
    SelectionSnapshot,
  currentContextKey:
    string,
) {
  if (
    selection.contextKey !==
      currentContextKey ||
    selection.from <
      0 ||
    selection.to >
      editor.state.doc
        .content.size
  ) {
    return false
  }

  return (
    normalizedSelectionText(
      editor,
      selection.from,
      selection.to,
    ) ===
      selection.text &&
    !selectionContainsCommentAnchor(
      editor,
      selection.from,
      selection.to,
    ) &&
    !selectionContainsNonTextAtom(
      editor,
      selection.from,
      selection.to,
    )
  )
}

export default function useGovernedRichTextCommentAuthoring({
  editor,
  commentContext,
  onRequestFlush,
}: Options) {
  const commentContextKey =
    commentContextIdentity(
      commentContext,
    )

  const contextRef =
    useRef<
      GovernedRichTextCommentContext |
      undefined
    >(
      commentContext,
    )

  const threadsRef =
    useRef<
      GovernedRichTextCommentThreadResult[]
    >(
      [],
    )

  const [
    threads,
    setThreads,
  ] =
    useState<
      GovernedRichTextCommentThreadResult[]
    >(
      [],
    )

  const [
    selectedThreadId,
    setSelectedThreadId,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    panelOpen,
    setPanelOpen,
  ] =
    useState(
      false,
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      false,
    )

  const [
    busy,
    setBusy,
  ] =
    useState(
      false,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    refreshRevision,
    setRefreshRevision,
  ] =
    useState(
      0,
    )

  const [
    createOpen,
    setCreateOpen,
  ] =
    useState(
      false,
    )

  const [
    createBody,
    setCreateBody,
  ] =
    useState(
      '',
    )

  const [
    selectedRange,
    setSelectedRange,
  ] =
    useState<
      SelectionSnapshot | null
    >(
      null,
    )

  const [
    replyBody,
    setReplyBody,
  ] =
    useState(
      '',
    )

  const createIdentityRef =
    useRef<
      PendingCreateIdentity | null
    >(
      null,
    )

  const replyIdentityRef =
    useRef<
      PendingReplyIdentity | null
    >(
      null,
    )

  useEffect(
    () => {
      contextRef.current =
        commentContext
    },
    [
      commentContext,
    ],
  )

  useEffect(
    () => {
      threadsRef.current =
        threads
    },
    [
      threads,
    ],
  )

  const replaceThread =
    useCallback(
      (
        next:
          GovernedRichTextCommentThreadResult,
      ) => {
        const context =
          contextRef.current

        if (
          !context ||
          !threadMatchesContext(
            next,
            context,
          )
        ) {
          setError(
            'Arty rejected a collaboration response that did not match the exact governed field scope.',
          )

          return false
        }

        setThreads(
          current => {
            const exists =
              current.some(
                item =>
                  sameIdentifier(
                    item.threadId,
                    next.threadId,
                  ),
              )

            const updated =
              exists
                ? current.map(
                    item =>
                      sameIdentifier(
                        item.threadId,
                        next.threadId,
                      )
                        ? next
                        : item,
                  )
                : [
                    ...current,
                    next,
                  ]

            return updated.sort(
              (
                left,
                right,
              ) =>
                left.createdAtUtc
                  .localeCompare(
                    right.createdAtUtc,
                  ) ||
                left.threadId
                  .localeCompare(
                    right.threadId,
                  ),
            )
          },
        )

        return true
      },
      [],
    )

  useEffect(
    () => {
      const controller =
        new AbortController()

      const timer =
        globalThis.setTimeout(
          () => {
            const context =
              contextRef.current

            setError(
              null,
            )

            setReplyBody(
              '',
            )

            if (
              !context ||
              !commentContextKey
            ) {
              setThreads(
                [],
              )

              setSelectedThreadId(
                null,
              )

              setLoading(
                false,
              )

              return
            }

            setLoading(
              true,
            )

            void listGovernedRichTextCommentThreads(
              context,
              controller.signal,
            )
              .then(
                next => {
                  if (
                    controller.signal
                      .aborted
                  ) {
                    return
                  }

                  if (
                    !next.every(
                      thread =>
                        threadMatchesContext(
                          thread,
                          context,
                        ),
                    )
                  ) {
                    throw new Error(
                      'Arty rejected collaboration threads that did not match the exact governed field scope.',
                    )
                  }

                  setThreads(
                    next,
                  )

                  setSelectedThreadId(
                    current =>
                      current &&
                      next.some(
                        thread =>
                          sameIdentifier(
                            thread.threadId,
                            current,
                          ),
                      )
                        ? current
                        : (
                            next[0]
                              ?.threadId ??
                            null
                          ),
                  )
                },
              )
              .catch(
                caught => {
                  if (
                    controller.signal
                      .aborted
                  ) {
                    return
                  }

                  setThreads(
                    [],
                  )

                  setSelectedThreadId(
                    null,
                  )

                  setError(
                    collaborationErrorMessage(
                      caught,
                    ),
                  )
                },
              )
              .finally(
                () => {
                  if (
                    !controller.signal
                      .aborted
                  ) {
                    setLoading(
                      false,
                    )
                  }
                },
              )
          },
          0,
        )

      return () => {
        globalThis.clearTimeout(
          timer,
        )

        controller.abort()
      }
    },
    [
      commentContextKey,
      refreshRevision,
    ],
  )

  const openThread =
    useCallback(
      (
        threadId: string,
      ) => {
        const normalizedThreadId =
          threadId
            .trim()
            .toLowerCase()

        setSelectedThreadId(
          normalizedThreadId,
        )

        setPanelOpen(
          true,
        )

        setReplyBody(
          '',
        )

        setError(
          null,
        )

        if (
          threadsRef.current.some(
            thread =>
              sameIdentifier(
                thread.threadId,
                normalizedThreadId,
              ),
          )
        ) {
          return
        }

        const context =
          contextRef.current

        if (!context) {
          return
        }

        void getGovernedRichTextCommentThread(
          context,
          normalizedThreadId,
        )
          .then(
            next => {
              if (
                replaceThread(
                  next,
                )
              ) {
                setSelectedThreadId(
                  next.threadId,
                )
              }
            },
          )
          .catch(
            caught =>
              setError(
                collaborationErrorMessage(
                  caught,
                ),
              ),
          )
      },
      [
        replaceThread,
      ],
    )

  useEffect(
    () => {
      if (
        !editor ||
        !commentContextKey
      ) {
        return
      }

      const root =
        editor.view.dom

      const handleCommentAnchorClick =
        (
          event:
            MouseEvent,
        ) => {
          const target =
            event.target

          if (
            !(target instanceof
              Element)
          ) {
            return
          }

          const anchor =
            target.closest(
              '[data-arty-comment-anchor="true"]',
            )

          if (
            !anchor ||
            !root.contains(
              anchor,
            )
          ) {
            return
          }

          const threadId =
            anchor
              .getAttribute(
                'data-thread-id',
              )
              ?.trim() ??
            ''

          if (
            !commentThreadIdPattern.test(
              threadId,
            )
          ) {
            return
          }

          openThread(
            threadId.toLowerCase(),
          )
        }

      root.addEventListener(
        'click',
        handleCommentAnchorClick,
      )

      return () => {
        root.removeEventListener(
          'click',
          handleCommentAnchorClick,
        )
      }
    },
    [
      commentContextKey,
      editor,
      openThread,
    ],
  )

  function requestComment() {
    const context =
      contextRef.current

    if (
      !editor ||
      !editor.isEditable ||
      !context ||
      !context.canAnchor ||
      !onRequestFlush ||
      busy
    ) {
      return
    }

    const selection =
      editor.state.selection

    if (
      selection.empty
    ) {
      setError(
        'Select text before creating a governed comment.',
      )

      setPanelOpen(
        true,
      )

      return
    }

    if (
      selectionContainsNonTextAtom(
        editor,
        selection.from,
        selection.to,
      )
    ) {
      setError(
        'Governed comment anchors can contain text only. Select text without embedded images, attachments, or references.',
      )

      setPanelOpen(
        true,
      )

      return
    }

    if (
      selectionContainsCommentAnchor(
        editor,
        selection.from,
        selection.to,
      )
    ) {
      setError(
        'The selected text already intersects a governed comment anchor. Open the existing thread instead.',
      )

      setPanelOpen(
        true,
      )

      return
    }

    const text =
      normalizedSelectionText(
        editor,
        selection.from,
        selection.to,
      )

    if (!text) {
      setError(
        'The selected comment anchor must contain text.',
      )

      setPanelOpen(
        true,
      )

      return
    }

    if (
      text.length >
      maximumGovernedRichTextAnchorTextLength
    ) {
      setError(
        `The selected comment anchor cannot exceed ${maximumGovernedRichTextAnchorTextLength} characters.`,
      )

      setPanelOpen(
        true,
      )

      return
    }

    setSelectedRange({
      from:
        selection.from,
      to:
        selection.to,
      text,
      contextKey:
        commentContextIdentity(
          context,
        ),
    })

    setCreateBody(
      '',
    )

    createIdentityRef.current = {
      threadId:
        crypto.randomUUID(),
      initialCommentId:
        crypto.randomUUID(),
      body:
        null,
    }

    setError(
      null,
    )

    setCreateOpen(
      true,
    )
  }

  function closeCreate() {
    if (busy) {
      return
    }

    setCreateOpen(
      false,
    )

    setCreateBody(
      '',
    )

    setSelectedRange(
      null,
    )

    createIdentityRef.current =
      null
  }

  async function submitCreate() {
    const context =
      contextRef.current

    const range =
      selectedRange

    const body =
      createBody.trim()

    if (
      !editor ||
      !editor.isEditable ||
      !context ||
      !context.canAnchor ||
      !onRequestFlush ||
      !range ||
      busy
    ) {
      return
    }

    if (!body) {
      setError(
        'Comment body is required.',
      )

      return
    }

    if (
      body.length >
      maximumGovernedRichTextCommentBodyLength
    ) {
      setError(
        `Comment body cannot exceed ${maximumGovernedRichTextCommentBodyLength} characters.`,
      )

      return
    }

    const currentContextKey =
      commentContextIdentity(
        context,
      )

    if (
      !rangeStillMatches(
        editor,
        range,
        currentContextKey,
      )
    ) {
      setError(
        'The selected text or governed field changed before the comment could be created. Close this dialog and select the intended text again.',
      )

      return
    }

    let identity =
      createIdentityRef.current

    if (
      !identity ||
      (
        identity.body !==
          null &&
        identity.body !==
          body
      )
    ) {
      identity = {
        threadId:
          crypto.randomUUID(),
        initialCommentId:
          crypto.randomUUID(),
        body:
          null,
      }

      createIdentityRef.current =
        identity
    }

    identity.body =
      body

    setBusy(
      true,
    )

    setError(
      null,
    )

    let created:
      GovernedRichTextCommentThreadResult |
      null =
        null

    try {
      /*
       * Thread-first ordering is required by the server-side
       * persisted anchor validator. The document may only persist a
       * threadId after the exact scoped sidecar thread exists.
       */
      created =
        await createGovernedRichTextCommentThread(
          context,
          {
            threadId:
              identity.threadId,
            initialCommentId:
              identity.initialCommentId,
            anchorTextSnapshot:
              range.text,
            initialCommentBody:
              body,
          },
        )

      if (
        !threadMatchesContext(
          created,
          context,
        )
      ) {
        throw new Error(
          'Arty rejected a created comment thread that did not match the exact governed field scope.',
        )
      }

      replaceThread(
        created,
      )

      setSelectedThreadId(
        created.threadId,
      )

      setPanelOpen(
        true,
      )

      if (
        !contextRef.current
          ?.canAnchor ||
        !editor.isEditable ||
        !rangeStillMatches(
          editor,
          range,
          commentContextIdentity(
            contextRef.current,
          ),
        )
      ) {
        setCreateOpen(
          false,
        )

        setSelectedRange(
          null,
        )

        createIdentityRef.current =
          null

        throw new Error(
          'The governed comment thread was created, but the selected text changed or this session lost its writable rich-text boundary before the anchor could be applied. The append-only thread remains in collaboration history.',
        )
      }

      const marked =
        editor
          .chain()
          .focus()
          .setTextSelection({
            from:
              range.from,
            to:
              range.to,
          })
          .setMark(
            'artyCommentAnchor',
            {
              threadId:
                created.threadId,
            },
          )
          .run()

      if (!marked) {
        setCreateOpen(
          false,
        )

        setSelectedRange(
          null,
        )

        createIdentityRef.current =
          null

        throw new Error(
          'The governed comment thread was created, but the document anchor could not be applied. The append-only thread remains in collaboration history.',
        )
      }

      setCreateOpen(
        false,
      )

      setCreateBody(
        '',
      )

      setSelectedRange(
        null,
      )

      createIdentityRef.current =
        null

      try {
        /*
         * The existing Artifact/Objective flush path remains
         * authoritative for edit leases, concurrency and recovery.
         */
        await onRequestFlush()
      } catch (
        flushError
      ) {
        throw new Error(
          `The governed comment thread and local anchor were created, but the rich-text document has not synchronized yet. Existing autosave and local recovery remain authoritative. ${collaborationErrorMessage(
            flushError,
          )}`,
          {
            cause:
              flushError,
          },
        )
      }
    } catch (
      caught
    ) {
      if (created) {
        replaceThread(
          created,
        )
      }

      setError(
        collaborationErrorMessage(
          caught,
        ),
      )
    } finally {
      setBusy(
        false,
      )
    }
  }

  async function submitReply() {
    const context =
      contextRef.current

    const thread =
      threads.find(
        item =>
          sameIdentifier(
            item.threadId,
            selectedThreadId,
          ),
      ) ??
      null

    const body =
      replyBody.trim()

    if (
      !context ||
      !context.canCollaborate ||
      !thread ||
      thread.status !==
        'Open' ||
      busy
    ) {
      return
    }

    if (!body) {
      setError(
        'Reply body is required.',
      )

      return
    }

    if (
      body.length >
      maximumGovernedRichTextCommentBodyLength
    ) {
      setError(
        `Reply body cannot exceed ${maximumGovernedRichTextCommentBodyLength} characters.`,
      )

      return
    }

    let pending =
      replyIdentityRef.current

    if (
      !pending ||
      !sameIdentifier(
        pending.threadId,
        thread.threadId,
      ) ||
      pending.body !==
        body
    ) {
      pending = {
        threadId:
          thread.threadId,
        commentId:
          crypto.randomUUID(),
        body,
      }

      replyIdentityRef.current =
        pending
    }

    setBusy(
      true,
    )

    setError(
      null,
    )

    try {
      const next =
        await addGovernedRichTextCommentReply(
          context,
          thread.threadId,
          {
            commentId:
              pending.commentId,
            expectedConcurrencyToken:
              thread.concurrencyToken,
            body,
          },
        )

      if (
        replaceThread(
          next,
        )
      ) {
        setReplyBody(
          '',
        )

        replyIdentityRef.current =
          null
      }
    } catch (
      caught
    ) {
      /*
       * Same thread + same body retries retain CommentId so the
       * backend idempotency contract remains effective.
       */
      setError(
        collaborationErrorMessage(
          caught,
        ),
      )
    } finally {
      setBusy(
        false,
      )
    }
  }

  async function changeStatus() {
    const context =
      contextRef.current

    const thread =
      threads.find(
        item =>
          sameIdentifier(
            item.threadId,
            selectedThreadId,
          ),
      ) ??
      null

    if (
      !context ||
      !context.canCollaborate ||
      !thread ||
      busy
    ) {
      return
    }

    setBusy(
      true,
    )

    setError(
      null,
    )

    try {
      const next =
        thread.status ===
          'Open'
          ? await resolveGovernedRichTextCommentThread(
              context,
              thread.threadId,
              thread.concurrencyToken,
            )
          : await reopenGovernedRichTextCommentThread(
              context,
              thread.threadId,
              thread.concurrencyToken,
            )

      replaceThread(
        next,
      )
    } catch (
      caught
    ) {
      setError(
        collaborationErrorMessage(
          caught,
        ),
      )
    } finally {
      setBusy(
        false,
      )
    }
  }

  const selectedThread =
    threads.find(
      item =>
        sameIdentifier(
          item.threadId,
          selectedThreadId,
        ),
    ) ??
    null

  const canCreate =
    Boolean(
      editor &&
      editor.isEditable &&
      commentContext &&
      commentContext.canAnchor &&
      onRequestFlush,
    )

  const surface =
    commentContext
      ? (
          <GovernedRichTextCommentsPanel
            context={
              commentContext
            }
            threads={
              threads
            }
            selectedThread={
              selectedThread
            }
            selectedThreadId={
              selectedThreadId
            }
            panelOpen={
              panelOpen
            }
            loading={
              loading
            }
            busy={
              busy
            }
            error={
              error
            }
            replyBody={
              replyBody
            }
            createOpen={
              createOpen
            }
            createBody={
              createBody
            }
            selectedAnchorText={
              selectedRange
                ?.text ??
              null
            }
            maximumCommentBodyLength={
              maximumGovernedRichTextCommentBodyLength
            }
            onTogglePanel={() =>
              setPanelOpen(
                current =>
                  !current,
              )
            }
            onSelectThread={
              openThread
            }
            onRefresh={() =>
              setRefreshRevision(
                current =>
                  current +
                  1,
              )
            }
            onReplyBodyChange={
              setReplyBody
            }
            onSubmitReply={
              submitReply
            }
            onChangeStatus={
              changeStatus
            }
            onCreateBodyChange={
              setCreateBody
            }
            onCloseCreate={
              closeCreate
            }
            onSubmitCreate={
              submitCreate
            }
          />
        )
      : null

  return {
    canCreate,
    busy,
    openThread,
    onRequestComment:
      requestComment,
    surface,
  }
}
