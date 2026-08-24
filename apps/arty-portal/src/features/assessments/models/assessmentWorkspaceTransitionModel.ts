import type {
  AssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleAuthorization"

import {
  canPerformAssessmentWorkspaceLifecycleAction,
} from "./assessmentWorkspaceLifecycleAuthorization"

import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"


export interface AssessmentWorkspaceTransitionRequest {
  from: AssessmentWorkspaceLifecycleState
  to: AssessmentWorkspaceLifecycleState
  action: AssessmentWorkspaceAction
}


export interface AssessmentWorkspaceTransitionResult {
  from: AssessmentWorkspaceLifecycleState
  to: AssessmentWorkspaceLifecycleState
  action: AssessmentWorkspaceAction
  allowed: boolean
}


const transitionRules:
Record<
  AssessmentWorkspaceLifecycleState,
  AssessmentWorkspaceLifecycleState[]
> = {

  Preparation: [
    "QASubmission",
  ],

  QASubmission: [
    "QAReview",
    "Returned",
  ],

  QAReview: [
    "ReadyForExecution",
    "Returned",
  ],

  Returned: [
    "QASubmission",
  ],

  ReadyForExecution: [
    "Execution",
  ],

  Execution: [
    "Closure",
  ],

  Closure: [
    "Closure",
  ],

}


export function authorizeAssessmentWorkspaceTransition(
  request: AssessmentWorkspaceTransitionRequest,
):
AssessmentWorkspaceTransitionResult {

  const lifecycleAction =
    request.from === "Closure"
      ? "close"
      : request.to === "Closure"
        ? "edit"
        : request.action

  const lifecycleAllowed =
    canPerformAssessmentWorkspaceLifecycleAction(
      {
        state: request.from,
        action: lifecycleAction,
      },
    )


  const transitionAllowed =
    transitionRules[request.from]
      .includes(request.to)


  return {
    from: request.from,
    to: request.to,
    action: request.action,
    allowed:
      lifecycleAllowed &&
      transitionAllowed,
  }

}


export function canTransitionAssessmentWorkspace(
  request: AssessmentWorkspaceTransitionRequest,
): boolean {

  return authorizeAssessmentWorkspaceTransition(
    request,
  )
    .allowed

}
