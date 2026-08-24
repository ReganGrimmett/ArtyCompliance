import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  resolveAssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleStateModel"


export interface AssessmentWorkspaceLifecyclePresentation {
  status: string
  state: string
  actions: AssessmentWorkspaceAction[]
}


const lifecycleActions: Record<string, AssessmentWorkspaceAction[]> = {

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


export function resolveAssessmentWorkspaceLifecyclePresentation(
  status?: string,
):
AssessmentWorkspaceLifecyclePresentation {

  const state =
    resolveAssessmentWorkspaceLifecycleState(
      {
        status,
      },
    )

  return {
    status:
      status ?? "",
    state,
    actions:
      lifecycleActions[state],
  }

}
