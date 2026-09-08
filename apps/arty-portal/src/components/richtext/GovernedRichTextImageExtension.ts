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

function applyPresentation(
  figure: HTMLElement,
  image: HTMLImageElement,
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
    'flex'

  figure.style.width =
    '100%'

  figure.style.margin =
    '16px 0'

  figure.style.justifyContent =
    alignment ===
      'left'
      ? 'flex-start'
      : alignment ===
          'right'
        ? 'flex-end'
        : 'center'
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

        figure.style.cursor =
          'pointer'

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
                  node.attrs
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

        figure.addEventListener(
          'click',
          handleClick,
        )

        figure.addEventListener(
          'dblclick',
          openCurrentImage,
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
          image,
          node.attrs,
        )

        figure.append(
          status,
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

              figure.append(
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

            applyPresentation(
              figure,
              image,
              updatedNode.attrs,
            )

            return true
          },

          selectNode() {
            figure.style.outline =
              '2px solid currentColor'

            figure.style.outlineOffset =
              '3px'
          },

          deselectNode() {
            figure.style.outline =
              ''

            figure.style.outlineOffset =
              ''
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
