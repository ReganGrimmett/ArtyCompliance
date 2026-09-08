import {
  searchGovernedRichTextReferences,
} from '../../services/api/governedRichTextReferences'

import type {
  GovernedRichTextReferenceContext,
  GovernedRichTextReferenceTarget,
} from './GovernedRichTextReferenceExtension'

export type GovernedRichTextReferenceContextOptions = {
  organizationId: string

  currentAssessmentId?:
    string |
    null

  onOpenTarget?: (
    target:
      GovernedRichTextReferenceTarget,
  ) => void
}

export function createGovernedRichTextReferenceContext(
  options:
    GovernedRichTextReferenceContextOptions,
): GovernedRichTextReferenceContext {
  const currentAssessmentId =
    options.currentAssessmentId ??
    null

  return {
    currentAssessmentId,

    searchTargets:
      (
        request,
        signal,
      ) =>
        searchGovernedRichTextReferences(
          options.organizationId,
          {
            ...request,
            currentAssessmentId:
              request.currentAssessmentId ??
              currentAssessmentId,
          },
          signal,
        ),

    recentTargets:
      signal =>
        searchGovernedRichTextReferences(
          options.organizationId,
          {
            query:
              '',
            currentAssessmentId,
            limit:
              30,
          },
          signal,
        ),

    onOpenTarget:
      options.onOpenTarget,
  }
}
