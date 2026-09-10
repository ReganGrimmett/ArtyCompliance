import {
  Node,
  mergeAttributes,
} from '@tiptap/core'

import {
  loadOrganizationArtifactRichTextImagePreview,
} from '../../features/artifacts/services/organizationArtifactRichTextImagePreview'

export type GovernedRichTextImageOpenRequest = {
  assetId: string
  alt: string
}

export type GovernedRichTextImageAssetContext = {
  organizationId: string
  artifactId: string
  interactionMode?:
    | 'edit'
    | 'view'
  onOpenImage?: (
    request:
      GovernedRichTextImageOpenRequest,
  ) => void
}

type GovernedRichTextImageExtensionOptions = {
  imageAssets:
    GovernedRichTextImageAssetContext
}

type GovernedImageAlignment =
  | 'left'
  | 'center'
  | 'right'

function normalizedWidth(
  value: unknown,
) {
  const numeric =
    typeof value ===
      'number'
      ? value
      : Number(
          value,
        )

  if (
    !Number.isFinite(
      numeric,
    )
  ) {
    return 100
  }

  return Math.max(
    20,
    Math.min(
      100,
      Math.round(
        numeric,
      ),
    ),
  )
}

function normalizedAlignment(
  value: unknown,
): GovernedImageAlignment {
  return value ===
      'left' ||
    value ===
      'right'
    ? value
    : 'center'
}

function normalizedAlt(
  value: unknown,
) {
  return typeof value ===
      'string'
    ? value.slice(
        0,
        500,
      )
    : ''
}

function normalizedCaption(
  value: unknown,
) {
  return typeof value ===
      'string'
    ? Array.from(
        value,
      )
        .map(
          character => {
            const codePoint =
              character.codePointAt(
                0,
              ) ??
              0

            return (
              codePoint < 32 ||
              codePoint ===
                127
                ? ' '
                : character
            )
          },
        )
        .join('')
        .slice(
          0,
          1000,
        )
    : ''
}
function applyPresentation(
  figure: HTMLElement,
  mediaRow: HTMLElement,
  image: HTMLImageElement,
  caption: HTMLElement,
  attrs:
    Record<string, unknown>,
) {
  const widthPct =
    normalizedWidth(
      attrs.widthPct,
    )

  const alignment =
    normalizedAlignment(
      attrs.alignment,
    )

  const captionText =
    normalizedCaption(
      attrs.caption,
    )

  image.alt =
    normalizedAlt(
      attrs.alt,
    )

  image.style.width =
    `${widthPct}%`

  image.style.maxWidth =
    '100%'

  image.style.height =
    'auto'

  image.style.objectFit =
    'contain'

  image.style.display =
    'block'

  figure.style.display =
    'block'

  figure.style.width =
    '100%'

  figure.style.margin =
    '16px 0'

  mediaRow.style.display =
    'flex'

  mediaRow.style.width =
    '100%'

  mediaRow.style.position =
    'relative'

  mediaRow.style.overflow =
    'visible'

  mediaRow.style.justifyContent =
    alignment ===
      'left'
      ? 'flex-start'
      : alignment ===
          'right'
        ? 'flex-end'
        : 'center'

  caption.textContent =
    captionText

  caption.hidden =
    captionText.length ===
    0

  caption.style.maxWidth =
    `${widthPct}%`

  caption.style.marginTop =
    '6px'

  caption.style.marginLeft =
    alignment ===
      'left'
      ? '0'
      : 'auto'

  caption.style.marginRight =
    alignment ===
      'right'
      ? '0'
      : 'auto'

  caption.style.fontSize =
    '0.875em'

  caption.style.lineHeight =
    '1.45'

  caption.style.opacity =
    '0.78'

  caption.style.overflowWrap =
    'anywhere'

  caption.style.textAlign =
    alignment
}
export function createGovernedRichTextImageExtension(
  imageAssets:
    GovernedRichTextImageAssetContext,
) {
  return Node.create<
    GovernedRichTextImageExtensionOptions
  >({
    name:
      'governedImage',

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
        imageAssets,
      }
    },

    addAttributes() {
      return {
        assetId: {
          default:
            null,

          parseHTML:
            element =>
              element.getAttribute(
                'data-asset-id',
              ),

          renderHTML:
            attributes =>
              attributes.assetId
                ? {
                    'data-asset-id':
                      attributes.assetId,
                  }
                : {},
        },

        alt: {
          default:
            '',

          parseHTML:
            element =>
              element.getAttribute(
                'data-alt',
              ) ??
              '',

          renderHTML:
            attributes => ({
              'data-alt':
                normalizedAlt(
                  attributes.alt,
                ),
            }),
        },

        caption: {
          default:
            '',

          parseHTML:
            element =>
              element.getAttribute(
                'data-caption',
              ) ??
              '',

          renderHTML:
            attributes => ({
              'data-caption':
                normalizedCaption(
                  attributes.caption,
                ),
            }),
        },
        widthPct: {
          default:
            100,

          parseHTML:
            element =>
              normalizedWidth(
                element.getAttribute(
                  'data-width-pct',
                ),
              ),

          renderHTML:
            attributes => ({
              'data-width-pct':
                String(
                  normalizedWidth(
                    attributes.widthPct,
                  ),
                ),
            }),
        },

        alignment: {
          default:
            'center',

          parseHTML:
            element =>
              normalizedAlignment(
                element.getAttribute(
                  'data-alignment',
                ),
              ),

          renderHTML:
            attributes => ({
              'data-alignment':
                normalizedAlignment(
                  attributes.alignment,
                ),
            }),
        },
      }
    },

    parseHTML() {
      return [
        {
          tag:
            'figure[data-governed-image="true"]',
        },
      ]
    },

    renderHTML({
      HTMLAttributes,
    }) {
      return [
        'figure',
        mergeAttributes(
          {
            'data-governed-image':
              'true',
          },
          HTMLAttributes,
        ),
      ]
    },

    addNodeView() {
      const context =
        this.options
          .imageAssets

      return ({
        node,
        editor,
        getPos,
      }) => {
        let currentNode =
          node

        const figure =
          document.createElement(
            'figure',
          )

        figure.setAttribute(
          'data-governed-image-runtime',
          'true',
        )

        figure.setAttribute(
          'contenteditable',
          'false',
        )

        figure.tabIndex =
          0

        figure.style.cursor =
          'pointer'

        const accessibleImageDescription =
          () => {
            const alt =
              normalizedAlt(
                currentNode.attrs
                  .alt,
              )
                .trim()

            if (alt) {
              return alt
            }

            const caption =
              normalizedCaption(
                currentNode.attrs
                  .caption,
              )
                .trim()

            return (
              caption ||
              'Governed image'
            )
          }

        const syncImageAccessibility =
          () => {
            const description =
              accessibleImageDescription()

            if (
              context
                .interactionMode ===
                'view'
            ) {
              figure.setAttribute(
                'role',
                'button',
              )

              figure.setAttribute(
                'aria-label',
                `Open full resolution image: ${description}`,
              )

              return
            }

            figure.setAttribute(
              'role',
              'group',
            )

            figure.setAttribute(
              'aria-label',
              `Governed image: ${description}. Press Enter or Space to select. Press Shift+Enter to open full resolution.`,
            )
          }

        syncImageAccessibility()

        const selectCurrentNode =
          () => {
            const position =
              getPos()

            if (
              typeof position ===
                'number'
            ) {
              editor
                .chain()
                .focus()
                .setNodeSelection(
                  position,
                )
                .run()
            }
          }

        const openCurrentImage =
          () => {
            if (
              !assetId ||
              !context
                .onOpenImage
            ) {
              return
            }

            context.onOpenImage({
              assetId,
              alt:
                normalizedAlt(
                  currentNode.attrs
                    .alt,
                ),
            })
          }

        const handleClick =
          () => {
            if (
              context
                .interactionMode ===
              'view'
            ) {
              openCurrentImage()

              return
            }

            selectCurrentNode()
          }

        const handleImageKeyDown =
          (
            event:
              KeyboardEvent,
          ) => {
            if (
              event.target !==
                figure
            ) {
              return
            }

            const isEnter =
              event.key ===
                'Enter'

            const isSpace =
              event.key ===
                ' '

            if (
              !isEnter &&
              !isSpace
            ) {
              return
            }

            event.preventDefault()
            event.stopPropagation()

            if (
              context
                .interactionMode ===
                'view'
            ) {
              openCurrentImage()

              return
            }

            if (
              isEnter &&
              event.shiftKey
            ) {
              openCurrentImage()

              return
            }

            selectCurrentNode()
          }

        const handleImageFocus =
          () => {
            figure.setAttribute(
              'data-governed-image-keyboard-focus',
              'true',
            )

            if (
              !nodeSelected
            ) {
              figure.style.outline =
                '2px solid currentColor'

              figure.style.outlineOffset =
                '3px'
            }
          }

        const handleImageBlur =
          () => {
            figure.removeAttribute(
              'data-governed-image-keyboard-focus',
            )

            if (
              !nodeSelected
            ) {
              figure.style.outline =
                ''

              figure.style.outlineOffset =
                ''
            }
          }
        figure.addEventListener(
          'click',
          handleClick,
        )

        figure.addEventListener(
          'dblclick',
          openCurrentImage,
        )

        figure.addEventListener(
          'keydown',
          handleImageKeyDown,
        )

        figure.addEventListener(
          'focus',
          handleImageFocus,
        )

        figure.addEventListener(
          'blur',
          handleImageBlur,
        )

        if (
          context.onOpenImage
        ) {
          figure.title =
            context
                .interactionMode ===
              'view'
              ? 'Open full resolution image'
              : 'Double click to open full resolution image'
        }

        const status =
          document.createElement(
            'span',
          )

        status.setAttribute(
          'role',
          'status',
        )

        status.setAttribute(
          'aria-live',
          'polite',
        )

        status.textContent =
          'Loading governed image...'

        status.style.display =
          'inline-flex'

        status.style.alignItems =
          'center'

        status.style.minHeight =
          '64px'

        status.style.padding =
          '12px'

        status.style.border =
          '1px solid currentColor'

        status.style.borderRadius =
          '8px'

        status.style.opacity =
          '0.72'

        const mediaRow =
          document.createElement(
            'div',
          )

        mediaRow.setAttribute(
          'data-governed-image-media',
          'true',
        )

        const caption =
          document.createElement(
            'figcaption',
          )

        caption.setAttribute(
          'data-governed-image-caption',
          'true',
        )

        const image =
          document.createElement(
            'img',
          )

        image.loading =
          'lazy'

        image.decoding =
          'async'

        applyPresentation(
          figure,
          mediaRow,
          image,
          caption,
          currentNode.attrs,
        )

        mediaRow.append(
          status,
        )

        figure.append(
          mediaRow,
          caption,
        )

        const createResizeHandle =
          (
            side:
              'left' |
              'right',
          ) => {
            const handle =
              document.createElement(
                'button',
              )

            handle.type =
              'button'

            handle.tabIndex =
              -1

            handle.setAttribute(
              'aria-hidden',
              'true',
            )

            handle.setAttribute(
              'data-governed-image-resize-handle',
              side,
            )

            handle.setAttribute(
              'aria-label',
              `Resize governed image from ${side} edge`,
            )

            handle.style.position =
              'absolute'

            handle.style.top =
              '50%'

            handle.style.width =
              '14px'

            handle.style.height =
              '30px'

            handle.style.padding =
              '0'

            handle.style.border =
              '2px solid currentColor'

            handle.style.borderRadius =
              '7px'

            handle.style.background =
              'Canvas'

            handle.style.color =
              'CanvasText'

            handle.style.alignItems =
              'center'

            handle.style.justifyContent =
              'center'

            handle.style.cursor =
              'ew-resize'

            handle.style.transform =
              'translate(-50%, -50%)'

            handle.style.touchAction =
              'none'

            handle.style.zIndex =
              '3'

            handle.style.display =
              'none'

            return handle
          }

        const leftResizeHandle =
          createResizeHandle(
            'left',
          )

        const rightResizeHandle =
          createResizeHandle(
            'right',
          )

        mediaRow.append(
          leftResizeHandle,
          rightResizeHandle,
        )

        let nodeSelected =
          false

        type ActiveResize = {
          pointerId: number
          side:
            | 'left'
            | 'right'
          startClientX: number
          startWidthPct: number
          nextWidthPct: number
          alignment:
            GovernedImageAlignment
          surfaceWidth: number
        }

        let activeResize:
          ActiveResize |
          null =
            null

        const resizeHandlePositions =
          (
            widthPct: number,
            alignment:
              GovernedImageAlignment,
          ) => {
            switch (
              alignment
            ) {
              case 'left':
                return {
                  left:
                    0,
                  right:
                    widthPct,
                }

              case 'right':
                return {
                  left:
                    100 -
                    widthPct,
                  right:
                    100,
                }

              default:
                return {
                  left:
                    (
                      100 -
                      widthPct
                    ) /
                    2,
                  right:
                    (
                      100 +
                      widthPct
                    ) /
                    2,
                }
            }
          }

        const syncResizeHandles =
          (
            attrs:
              Record<
                string,
                unknown
              >,
          ) => {
            const widthPct =
              normalizedWidth(
                attrs.widthPct,
              )

            const alignment =
              normalizedAlignment(
                attrs.alignment,
              )

            const positions =
              resizeHandlePositions(
                widthPct,
                alignment,
              )

            leftResizeHandle
              .style
              .left =
                `${positions.left}%`

            rightResizeHandle
              .style
              .left =
                `${positions.right}%`

            const editable =
              context
                .interactionMode ===
                'edit' &&
              editor.isEditable

            leftResizeHandle
              .style
              .display =
                nodeSelected &&
                editable &&
                alignment !==
                  'left'
                  ? 'flex'
                  : 'none'

            rightResizeHandle
              .style
              .display =
                nodeSelected &&
                editable &&
                alignment !==
                  'right'
                  ? 'flex'
                  : 'none'
          }

        const applyTransientResize =
          (
            widthPct: number,
          ) => {
            const normalized =
              normalizedWidth(
                widthPct,
              )

            image.style.width =
              `${normalized}%`

            caption.style.maxWidth =
              `${normalized}%`

            syncResizeHandles({
              ...currentNode.attrs,
              widthPct:
                normalized,
            })
          }

        const commitResize =
          (
            widthPct: number,
          ) => {
            const position =
              getPos()

            if (
              typeof position !==
                'number'
            ) {
              return
            }

            const targetNode =
              editor.state.doc.nodeAt(
                position,
              )

            if (
              !targetNode ||
              targetNode.type.name !==
                'governedImage'
            ) {
              return
            }

            const normalized =
              normalizedWidth(
                widthPct,
              )

            if (
              normalized ===
              normalizedWidth(
                targetNode.attrs
                  .widthPct,
              )
            ) {
              return
            }

            const transaction =
              editor.state.tr
                .setNodeMarkup(
                  position,
                  undefined,
                  {
                    ...targetNode.attrs,
                    widthPct:
                      normalized,
                  },
                )

            editor.view.dispatch(
              transaction,
            )
          }

        const beginResize =
          (
            side:
              'left' |
              'right',
            event:
              PointerEvent,
          ) => {
            if (
              context
                .interactionMode !==
                'edit' ||
              !editor.isEditable
            ) {
              return
            }

            event.preventDefault()
            event.stopPropagation()

            selectCurrentNode()

            const surfaceWidth =
              mediaRow
                .getBoundingClientRect()
                .width

            if (
              !Number.isFinite(
                surfaceWidth,
              ) ||
              surfaceWidth <=
                0
            ) {
              return
            }

            const widthPct =
              normalizedWidth(
                currentNode.attrs
                  .widthPct,
              )

            const alignment =
              normalizedAlignment(
                currentNode.attrs
                  .alignment,
              )

            activeResize = {
              pointerId:
                event.pointerId,
              side,
              startClientX:
                event.clientX,
              startWidthPct:
                widthPct,
              nextWidthPct:
                widthPct,
              alignment,
              surfaceWidth,
            }

            const target =
              event.currentTarget

            if (
              target instanceof
                HTMLElement
            ) {
              target.setPointerCapture(
                event.pointerId,
              )
            }
          }

        const moveResize =
          (
            event:
              PointerEvent,
          ) => {
            if (
              !activeResize ||
              activeResize.pointerId !==
                event.pointerId
            ) {
              return
            }

            event.preventDefault()
            event.stopPropagation()

            const deltaPixels =
              event.clientX -
              activeResize
                .startClientX

            const deltaPercent =
              (
                deltaPixels /
                activeResize
                  .surfaceWidth
              ) *
              100

            const direction =
              activeResize.side ===
                'right'
                ? 1
                : -1

            /*
             * A centered image grows from both edges, so one dragged
             * edge moves half of the total width delta.
             */
            const alignmentScale =
              activeResize
                .alignment ===
                'center'
                ? 2
                : 1

            const nextWidth =
              normalizedWidth(
                activeResize
                  .startWidthPct +
                (
                  deltaPercent *
                  direction *
                  alignmentScale
                ),
              )

            activeResize
              .nextWidthPct =
                nextWidth

            applyTransientResize(
              nextWidth,
            )
          }

        const endResize =
          (
            event:
              PointerEvent,
            commit:
              boolean,
          ) => {
            if (
              !activeResize ||
              activeResize.pointerId !==
                event.pointerId
            ) {
              return
            }

            event.preventDefault()
            event.stopPropagation()

            const completed =
              activeResize

            activeResize =
              null

            const target =
              event.currentTarget

            if (
              target instanceof
                HTMLElement &&
              target.hasPointerCapture(
                event.pointerId,
              )
            ) {
              target.releasePointerCapture(
                event.pointerId,
              )
            }

            if (commit) {
              /*
               * Commit exactly once after the pointer gesture.
               * Intermediate movement never creates document history
               * or autosave mutations.
               */
              commitResize(
                completed
                  .nextWidthPct,
              )

              return
            }

            applyPresentation(
              figure,
              mediaRow,
              image,
              caption,
              currentNode.attrs,
            )

            syncResizeHandles(
              currentNode.attrs,
            )
          }

        const leftPointerDown =
          (
            event:
              PointerEvent,
          ) =>
            beginResize(
              'left',
              event,
            )

        const rightPointerDown =
          (
            event:
              PointerEvent,
          ) =>
            beginResize(
              'right',
              event,
            )

        const pointerMove =
          (
            event:
              PointerEvent,
          ) =>
            moveResize(
              event,
            )

        const pointerUp =
          (
            event:
              PointerEvent,
          ) =>
            endResize(
              event,
              true,
            )

        const pointerCancel =
          (
            event:
              PointerEvent,
          ) =>
            endResize(
              event,
              false,
            )

        const stopResizeHandleClick =
          (
            event:
              MouseEvent,
          ) => {
            event.preventDefault()
            event.stopPropagation()
          }

        for (
          const handle
          of [
            leftResizeHandle,
            rightResizeHandle,
          ]
        ) {
          handle.addEventListener(
            'pointermove',
            pointerMove,
          )

          handle.addEventListener(
            'pointerup',
            pointerUp,
          )

          handle.addEventListener(
            'pointercancel',
            pointerCancel,
          )

          handle.addEventListener(
            'click',
            stopResizeHandleClick,
          )
        }

        leftResizeHandle
          .addEventListener(
            'pointerdown',
            leftPointerDown,
          )

        rightResizeHandle
          .addEventListener(
            'pointerdown',
            rightPointerDown,
          )

        syncResizeHandles(
          currentNode.attrs,
        )
        const assetId =
          typeof node.attrs
              .assetId ===
            'string'
            ? node.attrs
                .assetId
            : ''

        const controller =
          new AbortController()

        let objectUrl:
          string |
          null =
            null

        let observer:
          IntersectionObserver |
          null =
            null

        let loadStarted =
          false

        const loadPreview =
          async () => {
            if (
              loadStarted ||
              !assetId
            ) {
              return
            }

            loadStarted =
              true

            status.textContent =
              'Loading optimized image preview...'

            try {
              const preview =
                await loadOrganizationArtifactRichTextImagePreview(
                  context.organizationId,
                  context.artifactId,
                  assetId,
                  controller.signal,
                )

              if (
                controller
                  .signal
                  .aborted
              ) {
                return
              }

              objectUrl =
                URL.createObjectURL(
                  preview.blob,
                )

              image.src =
                objectUrl

              image.style.aspectRatio =
                `${preview.width} / ${preview.height}`

              status.remove()

              mediaRow.append(
                image,
              )
            } catch (caught) {
              if (
                controller
                  .signal
                  .aborted
              ) {
                return
              }

              status.setAttribute(
                'role',
                'alert',
              )

              status.textContent =
                caught instanceof
                  Error
                  ? caught.message
                  : 'Unable to render optimized governed image preview.'
            }
          }

        if (!assetId) {
          status.textContent =
            'Governed image identity is unavailable.'
        } else if (
          typeof IntersectionObserver ===
            'function'
        ) {
          status.textContent =
            'Image preview will load when it approaches the viewport.'

          observer =
            new IntersectionObserver(
              entries => {
                if (
                  !entries.some(
                    entry =>
                      entry.isIntersecting,
                  )
                ) {
                  return
                }

                observer?.disconnect()

                observer =
                  null

                void loadPreview()
              },
              {
                root:
                  null,
                rootMargin:
                  '600px 0px',
                threshold:
                  0.01,
              },
            )

          observer.observe(
            figure,
          )
        } else {
          void loadPreview()
        }

        return {
          dom:
            figure,

          update(
            updatedNode,
          ) {
            if (
              updatedNode.type.name !==
                'governedImage'
            ) {
              return false
            }

            if (
              updatedNode.attrs
                .assetId !==
              assetId
            ) {
              return false
            }

            currentNode =
              updatedNode

            syncImageAccessibility()

            applyPresentation(
              figure,
              mediaRow,
              image,
              caption,
              updatedNode.attrs,
            )

            syncResizeHandles(
              updatedNode.attrs,
            )

            return true
          },

          selectNode() {
            nodeSelected =
              true

            figure.style.outline =
              '2px solid currentColor'

            figure.style.outlineOffset =
              '3px'

            syncResizeHandles(
              currentNode.attrs,
            )
          },

          deselectNode() {
            nodeSelected =
              false

            if (
              document.activeElement !==
                figure
            ) {
              figure.style.outline =
                ''

              figure.style.outlineOffset =
                ''
            }

            syncResizeHandles(
              currentNode.attrs,
            )
          },

          ignoreMutation() {
            return true
          },

          destroy() {
            observer?.disconnect()

            controller.abort()

            figure.removeEventListener(
              'click',
              handleClick,
            )

            figure.removeEventListener(
              'dblclick',
              openCurrentImage,
            )

            figure.removeEventListener(
              'keydown',
              handleImageKeyDown,
            )

            figure.removeEventListener(
              'focus',
              handleImageFocus,
            )

            figure.removeEventListener(
              'blur',
              handleImageBlur,
            )

            leftResizeHandle
              .removeEventListener(
                'pointerdown',
                leftPointerDown,
              )

            rightResizeHandle
              .removeEventListener(
                'pointerdown',
                rightPointerDown,
              )

            for (
              const handle
              of [
                leftResizeHandle,
                rightResizeHandle,
              ]
            ) {
              handle.removeEventListener(
                'pointermove',
                pointerMove,
              )

              handle.removeEventListener(
                'pointerup',
                pointerUp,
              )

              handle.removeEventListener(
                'pointercancel',
                pointerCancel,
              )

              handle.removeEventListener(
                'click',
                stopResizeHandleClick,
              )
            }

            if (objectUrl) {
              URL.revokeObjectURL(
                objectUrl,
              )
            }
          },
        }
      }
    },
  })
}
