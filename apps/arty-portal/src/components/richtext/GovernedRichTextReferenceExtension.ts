import {
  Extension,
  Mark,
  Node,
  mergeAttributes,
} from '@tiptap/core'

import {
  Plugin,
} from '@tiptap/pm/state'

import {
  governedRichTextReferenceElementMatchesResolution,
  governedRichTextReferenceResolutionEventName,
} from './GovernedRichTextReferenceResolution'

import type {
  GovernedRichTextReferenceResolutionDetail,
} from './GovernedRichTextReferenceResolution'

export type GovernedRichTextReferenceTargetType =
  | 'Document'
  | 'DocumentSection'
  | 'Artifact'
  | 'ArtifactVersion'
  | 'Evidence'
  | 'FrameworkRequirement'
  | 'Objective'
  | 'Assessment'
  | 'Finding'
  | 'Poam'
  | 'Task'

export type GovernedRichTextReferenceTarget = {
  targetObjectType:
    GovernedRichTextReferenceTargetType

  targetObjectId:
    string

  targetVersionId?:
    string |
    null

  targetSectionId?:
    string |
    null

  displayLabel:
    string

  secondaryLabel?:
    string |
    null

  assessmentId?:
    string |
    null

  status?:
    string |
    null

  updatedAtUtc?:
    string |
    null
}

export type GovernedRichTextReferenceSearchRequest = {
  query: string

  targetTypes?:
    readonly GovernedRichTextReferenceTargetType[]

  currentAssessmentId?:
    string |
    null

  limit?:
    number
}

export type GovernedRichTextReferenceContext = {
  interactionMode?:
    | 'edit'
    | 'view'

  currentAssessmentId?:
    string |
    null

  searchTargets: (
    request:
      GovernedRichTextReferenceSearchRequest,
    signal:
      AbortSignal,
  ) =>
    Promise<
      GovernedRichTextReferenceTarget[]
    >

  recentTargets?: (
    signal:
      AbortSignal,
  ) =>
    Promise<
      GovernedRichTextReferenceTarget[]
    >

  onOpenTarget?: (
    target:
      GovernedRichTextReferenceTarget,
  ) => void
}

function stripControlCharacters(
  value: string,
) {
  return Array.from(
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
          codePoint <
            32 ||
          codePoint ===
            127
        )
          ? ' '
          : character
      },
    )
    .join('')
}

function cleanLabel(
  value: unknown,
) {
  return typeof value ===
      'string'
    ? stripControlCharacters(
        value,
      )
        .trim()
        .slice(
          0,
          300,
        )
    : ''
}

function cleanOptional(
  value: unknown,
) {
  return typeof value ===
      'string' &&
    value.trim()
    ? value.trim()
    : null
}

function attrsFromTarget(
  target:
    GovernedRichTextReferenceTarget,
) {
  return {
    targetObjectType:
      target.targetObjectType,

    targetObjectId:
      target.targetObjectId,

    targetVersionId:
      target.targetVersionId ??
      null,

    targetSectionId:
      target.targetSectionId ??
      null,

    displayLabel:
      cleanLabel(
        target.displayLabel,
      ),
  }
}

function targetFromElement(
  element:
    Element |
    null,
): GovernedRichTextReferenceTarget | null {
  if (!element) {
    return null
  }

  const targetObjectType =
    element.getAttribute(
      'data-target-object-type',
    ) as
      | GovernedRichTextReferenceTargetType
      | null

  const targetObjectId =
    element.getAttribute(
      'data-target-object-id',
    )

  const displayLabel =
    cleanLabel(
      element.getAttribute(
        'data-display-label',
      ),
    )

  if (
    !targetObjectType ||
    !targetObjectId ||
    !displayLabel
  ) {
    return null
  }

  return {
    targetObjectType,
    targetObjectId,
    targetVersionId:
      cleanOptional(
        element.getAttribute(
          'data-target-version-id',
        ),
      ),
    targetSectionId:
      cleanOptional(
        element.getAttribute(
          'data-target-section-id',
        ),
      ),
    displayLabel,
  }
}

function renderReferenceAttributes(
  attributes:
    Record<string, unknown>,
) {
  return {
    'data-target-object-type':
      attributes.targetObjectType,

    'data-target-object-id':
      attributes.targetObjectId,

    'data-target-version-id':
      attributes.targetVersionId ??
      '',

    'data-target-section-id':
      attributes.targetSectionId ??
      '',

    'data-display-label':
      cleanLabel(
        attributes.displayLabel,
      ),
  }
}

function addReferenceAttributes() {
  return {
    targetObjectType: {
      default:
        null,
    },

    targetObjectId: {
      default:
        null,
    },

    targetVersionId: {
      default:
        null,
    },

    targetSectionId: {
      default:
        null,
    },

    displayLabel: {
      default:
        '',
    },
  }
}

export function createGovernedRichTextReferenceExtensions(
  context:
    GovernedRichTextReferenceContext,
) {
  const ArtyReference =
    Node.create({
      name:
        'artyReference',

      group:
        'inline',

      inline:
        true,

      atom:
        true,

      selectable:
        true,

      addAttributes:
        addReferenceAttributes,

      parseHTML() {
        return [
          {
            tag:
              'span[data-arty-reference="true"]',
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
              'data-arty-reference':
                'true',
            },
            renderReferenceAttributes(
              HTMLAttributes,
            ),
          ),
        ]
      },

      addNodeView() {
        return ({
          node,
          editor,
          getPos,
        }) => {
          const chip =
            document.createElement(
              'button',
            )

          chip.type =
            'button'

          chip.setAttribute(
            'data-arty-reference-runtime',
            'true',
          )

          chip.setAttribute(
            'contenteditable',
            'false',
          )

          const apply =
            () => {
              const attrs =
                node.attrs

              chip.textContent =
                `@${cleanLabel(
                  attrs.displayLabel,
                )}`

              chip.title =
                cleanLabel(
                  attrs.displayLabel,
                )

              chip.setAttribute(
                'data-target-object-type',
                String(
                  attrs.targetObjectType ??
                  '',
                ),
              )

              chip.setAttribute(
                'data-target-object-id',
                String(
                  attrs.targetObjectId ??
                  '',
                ),
              )

              chip.setAttribute(
                'data-target-version-id',
                String(
                  attrs.targetVersionId ??
                  '',
                ),
              )

              chip.setAttribute(
                'data-target-section-id',
                String(
                  attrs.targetSectionId ??
                  '',
                ),
              )

              chip.setAttribute(
                'data-display-label',
                cleanLabel(
                  attrs.displayLabel,
                ),
              )
            }

          apply()

          const click =
            () => {
              const target =
                targetFromElement(
                  chip,
                )

              if (
                context.interactionMode ===
                  'view' &&
                target &&
                context.onOpenTarget
              ) {
                context.onOpenTarget(
                  target,
                )

                return
              }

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

          chip.addEventListener(
            'click',
            click,
          )

          return {
            dom:
              chip,

            update(
              updatedNode,
            ) {
              if (
                updatedNode.type.name !==
                  'artyReference'
              ) {
                return false
              }

              node =
                updatedNode

              apply()

              return true
            },

            destroy() {
              chip.removeEventListener(
                'click',
                click,
              )
            },
          }
        }
      },
    })

  const ArtyInternalLink =
    Mark.create({
      name:
        'artyInternalLink',

      inclusive:
        false,

      addAttributes:
        addReferenceAttributes,

      parseHTML() {
        return [
          {
            tag:
              'span[data-arty-internal-link="true"]',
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
              'data-arty-internal-link':
                'true',
              role:
                'link',
              tabIndex:
                0,
            },
            renderReferenceAttributes(
              HTMLAttributes,
            ),
          ),
          0,
        ]
      },

      addProseMirrorPlugins() {
        return [
          new Plugin({
            props: {
              handleClick:
                (
                  _view,
                  _position,
                  event,
                ) => {
                  if (
                    context.interactionMode !==
                      'view' ||
                    !context.onOpenTarget
                  ) {
                    return false
                  }

                  const raw =
                    event.target

                  if (
                    !(raw instanceof
                      Element)
                  ) {
                    return false
                  }

                  const element =
                    raw.closest(
                      '[data-arty-internal-link="true"]',
                    )

                  const target =
                    targetFromElement(
                      element,
                    )

                  if (!target) {
                    return false
                  }

                  context.onOpenTarget(
                    target,
                  )

                  return true
                },
            },
          }),
        ]
      },
    })

  const ArtyReferenceResolutionState =
    Extension.create({
      name:
        'artyReferenceResolutionState',

      addProseMirrorPlugins() {
        return [
          new Plugin({
            view:
              editorView => {
                const handleResolution =
                  (
                    rawEvent:
                      Event,
                  ) => {
                    const event =
                      rawEvent as
                        CustomEvent<
                          GovernedRichTextReferenceResolutionDetail
                        >

                    const detail =
                      event.detail

                    if (!detail) {
                      return
                    }

                    const elements =
                      editorView.dom
                        .querySelectorAll<
                          HTMLElement
                        >(
                          '[data-arty-reference="true"], [data-arty-internal-link="true"], [data-arty-reference-runtime="true"]',
                        )

                    for (
                      const element
                      of elements
                    ) {
                      if (
                        !governedRichTextReferenceElementMatchesResolution(
                          element,
                          detail,
                        )
                      ) {
                        continue
                      }

                      if (
                        detail.state ===
                          'broken'
                      ) {
                        element.setAttribute(
                          'data-arty-reference-state',
                          'broken',
                        )

                        element.setAttribute(
                          'aria-invalid',
                          'true',
                        )

                        element.setAttribute(
                          'title',
                          'This Arty reference is unavailable in the current access context.',
                        )

                        /*
                         * Runtime-only broken-reference presentation.
                         * These styles are applied to the rendered DOM
                         * and never become rich-text attributes.
                         */
                        element.style.cursor =
                          'help'

                        element.style.opacity =
                          '0.68'

                        element.style.textDecorationLine =
                          'line-through'

                        element.style.textDecorationStyle =
                          'dashed'

                        if (
                          element.tagName ===
                            'BUTTON'
                        ) {
                          element.style.borderStyle =
                            'dashed'
                        }

                        continue
                      }

                      element.removeAttribute(
                        'data-arty-reference-state',
                      )

                      element.removeAttribute(
                        'aria-invalid',
                      )

                      element.style.removeProperty(
                        'cursor',
                      )

                      element.style.removeProperty(
                        'opacity',
                      )

                      element.style.removeProperty(
                        'text-decoration-line',
                      )

                      element.style.removeProperty(
                        'text-decoration-style',
                      )

                      element.style.removeProperty(
                        'border-style',
                      )

                      if (
                        detail
                          .resolvedDisplayLabel
                      ) {
                        element.setAttribute(
                          'title',
                          detail
                            .resolvedDisplayLabel,
                        )
                      }
                    }
                  }

                window.addEventListener(
                  governedRichTextReferenceResolutionEventName,
                  handleResolution,
                )

                return {
                  destroy() {
                    window.removeEventListener(
                      governedRichTextReferenceResolutionEventName,
                      handleResolution,
                    )
                  },
                }
              },
          }),
        ]
      },
    })

  return [
    ArtyReference,
    ArtyInternalLink,
    ArtyReferenceResolutionState,
  ]
}

export function governedReferenceAttrs(
  target:
    GovernedRichTextReferenceTarget,
) {
  return attrsFromTarget(
    target,
  )
}
