import type {
  GovernedRichTextReferenceSearchRequest,
  GovernedRichTextReferenceTarget,
} from '../../components/richtext/GovernedRichTextReferenceExtension'

import {
  apiClient,
} from './client'

export type GovernedRichTextReferenceApiTarget =
  GovernedRichTextReferenceTarget & {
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

function referenceBase(
  organizationId: string,
) {
  if (!organizationId.trim()) {
    throw new Error(
      'Target Organization is required for Arty reference search.',
    )
  }

  return (
    `/api/organizations/${encodeURIComponent(
      organizationId,
    )}/rich-text/references`
  )
}

function normalizedTake(
  value:
    number |
    undefined,
) {
  const requested =
    value ??
    30

  return Math.min(
    50,
    Math.max(
      1,
      Math.trunc(
        requested,
      ),
    ),
  )
}

export async function searchGovernedRichTextReferences(
  organizationId: string,
  request:
    GovernedRichTextReferenceSearchRequest,
  signal:
    AbortSignal,
): Promise<
  GovernedRichTextReferenceApiTarget[]
> {
  const query =
    request.query
      .trim()

  const targetTypes =
    request.targetTypes
      ?.length
      ? request.targetTypes.join(
          ',',
        )
      : undefined

  const response =
    await apiClient.get<
      GovernedRichTextReferenceApiTarget[]
    >(
      `${referenceBase(
        organizationId,
      )}/search`,
      {
        params: {
          search:
            query ||
            undefined,
          targetTypes,
          currentAssessmentId:
            request.currentAssessmentId ??
            undefined,
          take:
            normalizedTake(
              request.limit,
            ),
        },
        signal,
      },
    )

  return response.data
}

export async function resolveGovernedRichTextReference(
  organizationId: string,
  target:
    GovernedRichTextReferenceTarget,
  currentAssessmentId:
    string |
    null |
    undefined,
  signal?:
    AbortSignal,
): Promise<
  GovernedRichTextReferenceApiTarget
> {
  const response =
    await apiClient.post<
      GovernedRichTextReferenceApiTarget
    >(
      `${referenceBase(
        organizationId,
      )}/resolve`,
      {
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
          target.displayLabel,
        currentAssessmentId:
          currentAssessmentId ??
          null,
      },
      {
        signal,
      },
    )

  return response.data
}
