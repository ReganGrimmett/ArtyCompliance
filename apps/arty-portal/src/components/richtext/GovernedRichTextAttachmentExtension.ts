import {
  Node,
  mergeAttributes,
} from '@tiptap/core'

import {
  getOrganizationArtifactRichTextAttachment,
} from '../../services/api/organizationArtifacts'

import {
  downloadOrganizationArtifactRichTextAttachment,
} from '../../features/artifacts/services/organizationArtifactRichTextAttachmentDownload'

export type GovernedRichTextAttachmentAssetContext = {
  organizationId: string
  artifactId: string
  interactionMode?:
    | 'edit'
    | 'view'
}

type GovernedRichTextAttachmentExtensionOptions = {
  attachmentAssets:
    GovernedRichTextAttachmentAssetContext
}

function formatBytes(
  value: number,
) {
  if (
    !Number.isFinite(
      value,
    ) ||
    value <=
      0
  ) {
    return ''
  }

  if (
    value <
    1024
  ) {
    return `${value} B`
  }

  const kilobytes =
    value /
    1024

  if (
    kilobytes <
    1024
  ) {
    return `${kilobytes.toFixed(1)} KB`
  }

  const megabytes =
    kilobytes /
    1024

  return `${megabytes.toFixed(1)} MB`
}

export function createGovernedRichTextAttachmentExtension(
  attachmentAssets:
    GovernedRichTextAttachmentAssetContext,
) {
  return Node.create<
    GovernedRichTextAttachmentExtensionOptions
  >({
    name:
      'governedAttachment',

    group:
      'block',

    atom:
      true,

    selectable:
      true,

    draggable:
      false,

    addOptions() {
      return {
        attachmentAssets,
      }
    },

    addAttributes() {
      return {
        attachmentId: {
          default:
            null,

          parseHTML:
            element =>
              element.getAttribute(
                'data-attachment-id',
              ),

          renderHTML:
            attributes =>
              attributes.attachmentId
                ? {
                    'data-attachment-id':
                      attributes.attachmentId,
                  }
                : {},
        },
      }
    },

    parseHTML() {
      return [
        {
          tag:
            'div[data-governed-attachment="true"]',
        },
      ]
    },

    renderHTML({
      HTMLAttributes,
    }) {
      return [
        'div',
        mergeAttributes(
          {
            'data-governed-attachment':
              'true',
          },
          HTMLAttributes,
        ),
      ]
    },

    addNodeView() {
      const context =
        this.options
          .attachmentAssets

      return ({
        node,
        editor,
        getPos,
      }) => {
        const container =
          document.createElement(
            'div',
          )

        container.setAttribute(
          'data-governed-attachment-runtime',
          'true',
        )

        container.setAttribute(
          'contenteditable',
          'false',
        )

        container.setAttribute(
          'role',
          'button',
        )

        container.setAttribute(
          'tabindex',
          '0',
        )

        container.setAttribute(
          'aria-label',
          'Governed attachment',
        )

        container.style.display =
          'flex'

        container.style.alignItems =
          'center'

        container.style.gap =
          '12px'

        container.style.width =
          '100%'

        container.style.boxSizing =
          'border-box'

        container.style.padding =
          '12px 14px'

        container.style.margin =
          '12px 0'

        container.style.border =
          '1px solid currentColor'

        container.style.borderRadius =
          '8px'

        container.style.cursor =
          'pointer'

        const badge =
          document.createElement(
            'span',
          )

        badge.textContent =
          'FILE'

        badge.setAttribute(
          'aria-hidden',
          'true',
        )

        badge.style.fontWeight =
          '700'

        badge.style.fontSize =
          '11px'

        badge.style.opacity =
          '0.72'

        const text =
          document.createElement(
            'span',
          )

        text.style.display =
          'flex'

        text.style.flexDirection =
          'column'

        text.style.minWidth =
          '0'

        text.style.flex =
          '1'

        const primary =
          document.createElement(
            'span',
          )

        primary.textContent =
          'Loading governed attachment...'

        primary.style.fontWeight =
          '650'

        primary.style.overflow =
          'hidden'

        primary.style.textOverflow =
          'ellipsis'

        primary.style.whiteSpace =
          'nowrap'

        const secondary =
          document.createElement(
            'span',
          )

        secondary.textContent =
          'Verifying released metadata'

        secondary.setAttribute(
          'role',
          'status',
        )

        secondary.setAttribute(
          'aria-live',
          'polite',
        )

        secondary.style.fontSize =
          '12px'

        secondary.style.opacity =
          '0.72'

        text.append(
          primary,
          secondary,
        )

        container.append(
          badge,
          text,
        )

        const attachmentId =
          typeof node.attrs
              .attachmentId ===
            'string'
            ? node.attrs
                .attachmentId
            : ''

        const metadataController =
          new AbortController()

        const selectCurrentNode =
          () => {
            const position =
              getPos()

            if (
              typeof position !==
                'number'
            ) {
              return
            }

            editor
              .chain()
              .focus()
              .setNodeSelection(
                position,
              )
              .run()
          }

        const openCurrentAttachment =
          async () => {
            if (!attachmentId) {
              return
            }

            container.setAttribute(
              'aria-busy',
              'true',
            )

            try {
              await downloadOrganizationArtifactRichTextAttachment(
                context.organizationId,
                context.artifactId,
                attachmentId,
              )
            } catch (
              caught
            ) {
              secondary.setAttribute(
                'role',
                'alert',
              )

              secondary.textContent =
                caught instanceof
                  Error
                  ? caught.message
                  : 'Unable to download governed attachment.'
            } finally {
              container.removeAttribute(
                'aria-busy',
              )
            }
          }

        const handleClick =
          () => {
            if (
              context.interactionMode ===
                'view'
            ) {
              void openCurrentAttachment()

              return
            }

            selectCurrentNode()
          }

        const handleDoubleClick =
          () => {
            if (
              context.interactionMode ===
                'edit'
            ) {
              void openCurrentAttachment()
            }
          }

        const handleKeyDown =
          (
            event:
              KeyboardEvent,
          ) => {
            if (
              event.key !==
                'Enter' &&
              event.key !==
                ' '
            ) {
              return
            }

            event.preventDefault()

            if (
              context.interactionMode ===
                'view' ||
              (
                event.key ===
                  'Enter' &&
                event.shiftKey
              )
            ) {
              void openCurrentAttachment()

              return
            }

            selectCurrentNode()
          }

        const handleFocus =
          () => {
            container.setAttribute(
              'data-governed-attachment-keyboard-focus',
              'true',
            )
          }

        const handleBlur =
          () => {
            container.removeAttribute(
              'data-governed-attachment-keyboard-focus',
            )
          }

        container.addEventListener(
          'click',
          handleClick,
        )

        container.addEventListener(
          'dblclick',
          handleDoubleClick,
        )

        container.addEventListener(
          'keydown',
          handleKeyDown,
        )

        container.addEventListener(
          'focus',
          handleFocus,
        )

        container.addEventListener(
          'blur',
          handleBlur,
        )

        if (attachmentId) {
          void (
            async () => {
              try {
                const metadata =
                  await getOrganizationArtifactRichTextAttachment(
                    context.organizationId,
                    context.artifactId,
                    attachmentId,
                    metadataController.signal,
                  )

                if (
                  metadataController
                    .signal
                    .aborted
                ) {
                  return
                }

                if (
                  metadata.attachmentId !==
                    attachmentId ||
                  metadata.artifactId !==
                    context.artifactId ||
                  metadata.status !==
                    'Released' ||
                  metadata.securityState !==
                    'Released' ||
                  metadata.scanStatus !==
                    'Clean' ||
                  !metadata.signatureVerified ||
                  !metadata.releasedAtUtc
                ) {
                  throw new Error(
                    'Attachment is not currently released.',
                  )
                }

                primary.textContent =
                  metadata.fileName

                secondary.textContent =
                  [
                    metadata.contentType,
                    formatBytes(
                      metadata.fileSizeBytes,
                    ),
                  ]
                    .filter(
                      Boolean,
                    )
                    .join(
                      ' · ',
                    )

                secondary.setAttribute(
                  'role',
                  'status',
                )

                container.setAttribute(
                  'aria-label',
                  `Open governed attachment ${metadata.fileName}`,
                )
              } catch (
                caught
              ) {
                if (
                  metadataController
                    .signal
                    .aborted
                ) {
                  return
                }

                primary.textContent =
                  'Governed attachment unavailable'

                secondary.textContent =
                  caught instanceof
                    Error
                    ? caught.message
                    : 'Released attachment metadata could not be loaded.'

                secondary.setAttribute(
                  'role',
                  'alert',
                )

                container.setAttribute(
                  'aria-label',
                  'Governed attachment unavailable',
                )
              }
            }
          )()
        } else {
          primary.textContent =
            'Governed attachment unavailable'

          secondary.textContent =
            'Attachment identity is missing.'

          secondary.setAttribute(
            'role',
            'alert',
          )
        }

        return {
          dom:
            container,

          update(
            updatedNode,
          ) {
            return (
              updatedNode.type.name ===
                'governedAttachment' &&
              updatedNode.attrs
                .attachmentId ===
                attachmentId
            )
          },

          selectNode() {
            container.style.outline =
              '2px solid currentColor'

            container.style.outlineOffset =
              '3px'
          },

          deselectNode() {
            if (
              container.matches(
                ':focus',
              )
            ) {
              return
            }

            container.style.outline =
              ''

            container.style.outlineOffset =
              ''
          },

          ignoreMutation() {
            return true
          },

          destroy() {
            metadataController.abort()

            container.removeEventListener(
              'click',
              handleClick,
            )

            container.removeEventListener(
              'dblclick',
              handleDoubleClick,
            )

            container.removeEventListener(
              'keydown',
              handleKeyDown,
            )

            container.removeEventListener(
              'focus',
              handleFocus,
            )

            container.removeEventListener(
              'blur',
              handleBlur,
            )
          },
        }
      }
    },
  })
}
