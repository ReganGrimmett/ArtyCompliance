import {
  apiClient,
} from './client'

export const maximumGovernedRichTextAnchorTextLength =
  2000

export const maximumGovernedRichTextCommentBodyLength =
  12000

export type GovernedRichTextArtifactCommentFieldKey =
  | 'Description'
  | 'CollectionInstructions'
  | 'ReviewerGuidance'

export type GovernedRichTextObjectiveCommentFieldKey =
  | 'ImplementationStatement'
  | 'SummaryNotes'
  | 'C3PaoAssessmentNotes'

export type GovernedRichTextArtifactCommentContext = {
  resourceType:
    'ArtifactNarrative'
  organizationId: string
  artifactId: string
  fieldKey:
    GovernedRichTextArtifactCommentFieldKey
  canCollaborate: boolean
  canAnchor: boolean
}

export type GovernedRichTextObjectiveCommentContext = {
  resourceType:
    'AssessmentObjectiveNarrative'
  organizationId: string
  assessmentId: string
  assessmentNodeId: string
  fieldKey:
    GovernedRichTextObjectiveCommentFieldKey
  canCollaborate: boolean
  canAnchor: boolean
}

export type GovernedRichTextCommentContext =
  | GovernedRichTextArtifactCommentContext
  | GovernedRichTextObjectiveCommentContext

export type GovernedRichTextCommentThreadStatus =
  | 'Open'
  | 'Resolved'

export type GovernedRichTextCommentResult = {
  commentId: string
  threadId: string
  body: string
  createdByUserId: string
  actorOrganizationId:
    string | null
  accessPath: string
  designation:
    string | null
  accessGrantId:
    string | null
  createdAtUtc: string
}

export type GovernedRichTextCommentThreadResult = {
  threadId: string
  organizationId: string
  resourceType: string
  resourceId: string
  assessmentId:
    string | null
  fieldKey: string
  anchorTextSnapshot: string
  status:
    GovernedRichTextCommentThreadStatus
  createdByUserId: string
  actorOrganizationId:
    string | null
  accessPath: string
  designation:
    string | null
  accessGrantId:
    string | null
  createdAtUtc: string
  resolvedByUserId:
    string | null
  resolvedAtUtc:
    string | null
  concurrencyToken: string
  comments:
    GovernedRichTextCommentResult[]
}

export type CreateGovernedRichTextCommentThreadRequest = {
  threadId: string
  initialCommentId: string
  anchorTextSnapshot: string
  initialCommentBody: string
}

export type AddGovernedRichTextCommentReplyRequest = {
  commentId: string
  expectedConcurrencyToken: string
  body: string
}

export type GovernedRichTextCommentThreadConcurrencyRequest = {
  expectedConcurrencyToken: string
}

function routeSegment(
  value: string,
) {
  return encodeURIComponent(
    value,
  )
}

export function governedRichTextCommentBaseRoute(
  context:
    GovernedRichTextCommentContext,
) {
  if (
    context.resourceType ===
    'ArtifactNarrative'
  ) {
    return (
      `/api/organizations/${routeSegment(
        context.organizationId,
      )}` +
      `/artifacts/library/${routeSegment(
        context.artifactId,
      )}` +
      `/rich-text-comments/${routeSegment(
        context.fieldKey,
      )}`
    )
  }

  return (
    `/api/organizations/${routeSegment(
      context.organizationId,
    )}` +
    `/assessments/${routeSegment(
      context.assessmentId,
    )}` +
    `/execution/nodes/${routeSegment(
      context.assessmentNodeId,
    )}` +
    `/objective/rich-text-comments/${routeSegment(
      context.fieldKey,
    )}`
  )
}

export function governedRichTextCommentThreadRoute(
  context:
    GovernedRichTextCommentContext,
  threadId: string,
) {
  return (
    `${governedRichTextCommentBaseRoute(
      context,
    )}/threads/${routeSegment(
      threadId,
    )}`
  )
}

export async function listGovernedRichTextCommentThreads(
  context:
    GovernedRichTextCommentContext,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<
      GovernedRichTextCommentThreadResult[]
    >(
      `${governedRichTextCommentBaseRoute(
        context,
      )}/threads`,
      {
        signal,
      },
    )

  return response.data
}

export async function getGovernedRichTextCommentThread(
  context:
    GovernedRichTextCommentContext,
  threadId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<
      GovernedRichTextCommentThreadResult
    >(
      governedRichTextCommentThreadRoute(
        context,
        threadId,
      ),
      {
        signal,
      },
    )

  return response.data
}

export async function createGovernedRichTextCommentThread(
  context:
    GovernedRichTextCommentContext,
  request:
    CreateGovernedRichTextCommentThreadRequest,
) {
  const response =
    await apiClient.post<
      GovernedRichTextCommentThreadResult
    >(
      `${governedRichTextCommentBaseRoute(
        context,
      )}/threads`,
      request,
    )

  return response.data
}

export async function addGovernedRichTextCommentReply(
  context:
    GovernedRichTextCommentContext,
  threadId: string,
  request:
    AddGovernedRichTextCommentReplyRequest,
) {
  const response =
    await apiClient.post<
      GovernedRichTextCommentThreadResult
    >(
      `${governedRichTextCommentThreadRoute(
        context,
        threadId,
      )}/replies`,
      request,
    )

  return response.data
}

async function changeGovernedRichTextCommentThreadStatus(
  context:
    GovernedRichTextCommentContext,
  threadId: string,
  action:
    | 'resolve'
    | 'reopen',
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      GovernedRichTextCommentThreadResult
    >(
      `${governedRichTextCommentThreadRoute(
        context,
        threadId,
      )}/${action}`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function resolveGovernedRichTextCommentThread(
  context:
    GovernedRichTextCommentContext,
  threadId: string,
  expectedConcurrencyToken: string,
) {
  return changeGovernedRichTextCommentThreadStatus(
    context,
    threadId,
    'resolve',
    expectedConcurrencyToken,
  )
}

export async function reopenGovernedRichTextCommentThread(
  context:
    GovernedRichTextCommentContext,
  threadId: string,
  expectedConcurrencyToken: string,
) {
  return changeGovernedRichTextCommentThreadStatus(
    context,
    threadId,
    'reopen',
    expectedConcurrencyToken,
  )
}
