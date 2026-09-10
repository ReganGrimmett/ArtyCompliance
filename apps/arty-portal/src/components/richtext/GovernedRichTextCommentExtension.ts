import {
  Mark,
  mergeAttributes,
} from '@tiptap/core'

const governedCommentThreadIdPattern =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

function normalizeGovernedCommentThreadId(
  value: unknown,
) {
  if (
    typeof value !==
    'string'
  ) {
    return null
  }

  const normalized =
    value.trim()

  return governedCommentThreadIdPattern.test(
    normalized,
  )
    ? normalized.toLowerCase()
    : null
}

export const GovernedRichTextCommentExtension =
  Mark.create({
    name:
      'artyCommentAnchor',

    inclusive:
      false,

    addAttributes() {
      return {
        threadId: {
          default:
            null,

          parseHTML:
            element =>
              normalizeGovernedCommentThreadId(
                element.getAttribute(
                  'data-thread-id',
                ),
              ),

          renderHTML:
            attributes => {
              const threadId =
                normalizeGovernedCommentThreadId(
                  attributes.threadId,
                )

              return threadId
                ? {
                    'data-thread-id':
                      threadId,
                  }
                : {}
            },
        },
      }
    },

    parseHTML() {
      return [
        {
          tag:
            'span[data-arty-comment-anchor="true"]',
        },
      ]
    },

    renderHTML({
      HTMLAttributes,
    }) {
      return [
        'span',
        mergeAttributes(
          {
            'data-arty-comment-anchor':
              'true',
          },
          HTMLAttributes,
        ),
        0,
      ]
    },
  })
