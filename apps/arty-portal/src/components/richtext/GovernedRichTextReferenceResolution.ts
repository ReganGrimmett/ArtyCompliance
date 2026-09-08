import type {
  GovernedRichTextReferenceTarget,
  GovernedRichTextReferenceTargetType,
} from './GovernedRichTextReferenceExtension'

export const governedRichTextReferenceResolutionEventName =
  'arty:rich-text-reference-resolution'

export type GovernedRichTextReferenceResolutionState =
  | 'resolved'
  | 'broken'

export type GovernedRichTextReferenceResolutionDetail = {
  targetObjectType:
    GovernedRichTextReferenceTargetType

  targetObjectId: string

  targetVersionId:
    string |
    null

  targetSectionId:
    string |
    null

  state:
    GovernedRichTextReferenceResolutionState

  resolvedDisplayLabel?:
    string |
    null
}

export function governedRichTextReferenceIdentityKey(
  target:
    Pick<
      GovernedRichTextReferenceTarget,
      | 'targetObjectType'
      | 'targetObjectId'
      | 'targetVersionId'
      | 'targetSectionId'
    >,
) {
  return [
    target.targetObjectType,
    target.targetObjectId,
    target.targetVersionId ??
      '',
    target.targetSectionId ??
      '',
  ].join(
    ':',
  )
}

export function governedRichTextReferenceElementMatchesResolution(
  element:
    Element,
  detail:
    GovernedRichTextReferenceResolutionDetail,
) {
  return (
    element.getAttribute(
      'data-target-object-type',
    ) ===
      detail.targetObjectType &&
    element.getAttribute(
      'data-target-object-id',
    ) ===
      detail.targetObjectId &&
    (
      element.getAttribute(
        'data-target-version-id',
      ) ??
      ''
    ) ===
      (
        detail.targetVersionId ??
        ''
      ) &&
    (
      element.getAttribute(
        'data-target-section-id',
      ) ??
      ''
    ) ===
      (
        detail.targetSectionId ??
        ''
      )
  )
}

export function dispatchGovernedRichTextReferenceResolution(
  target:
    GovernedRichTextReferenceTarget,
  state:
    GovernedRichTextReferenceResolutionState,
  resolvedDisplayLabel?:
    string |
    null,
) {
  if (
    typeof window ===
      'undefined' ||
    typeof CustomEvent ===
      'undefined'
  ) {
    return
  }

  window.dispatchEvent(
    new CustomEvent<
      GovernedRichTextReferenceResolutionDetail
    >(
      governedRichTextReferenceResolutionEventName,
      {
        detail: {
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
          state,
          resolvedDisplayLabel:
            resolvedDisplayLabel ??
            null,
        },
      },
    ),
  )
}
