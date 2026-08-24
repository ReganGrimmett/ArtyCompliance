import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  resolveAssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleStateModel"


export type AssessmentWorkspaceLifecycleState =
  | "Preparation"
  | "QASubmission"
  | "QAReview"
  | "Returned"
  | "ReadyForExecution"
  | "Execution"
  | "Closure"


export interface AssessmentWorkspaceLifecycleContext {
  state?: AssessmentWorkspaceLifecycleState
  action: AssessmentWorkspaceAction
  status?: string
}


export interface AssessmentWorkspaceLifecycleAuthorization {
  state: AssessmentWorkspaceLifecycleState
  action: AssessmentWorkspaceAction
  authorized: boolean
}


const lifecycleRules:
Record<
  AssessmentWorkspaceLifecycleState,
  AssessmentWorkspaceAction[]
> = {

  Preparation: [
    "view",
    "edit",
    "submit",
  ],

  QASubmission: [
    "view",
    "approve",
  ],

  QAReview: [
    "view",
    "edit",
    "approve",
  ],

  Returned: [
    "view",
    "edit",
    "submit",
  ],

  ReadyForExecution: [
    "view",
    "approve",
  ],

  Execution: [
    "view",
    "edit",
  ],

  Closure: [
    "view",
    "close",
  ],

}


export function authorizeAssessmentWorkspaceLifecycleAction(
  context: AssessmentWorkspaceLifecycleContext,
):
AssessmentWorkspaceLifecycleAuthorization {

  const resolvedState =
    context.state ??
    resolveAssessmentWorkspaceLifecycleState(
      {
        status: context.status,
      },
    )

  return {
    state: resolvedState,
    action: context.action,
    authorized:
      lifecycleRules[resolvedState]
        .includes(context.action),
  }

}


export function canPerformAssessmentWorkspaceLifecycleAction(
  context: AssessmentWorkspaceLifecycleContext,
): boolean {

  return authorizeAssessmentWorkspaceLifecycleAction(
    context,
  )
    .authorized

}
