import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import type {
  AssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleStateModel"

import {
  resolveAssessmentWorkspaceActionCommand,
} from "./assessmentWorkspaceActionCommandIntegrationModel"


export interface AssessmentWorkspaceActionExecutionContext {
  assessmentId: string
  section:
    | "overview"
    | "requirements"
    | "documents"
    | "ssp"
    | "artifacts"
    | "evidence"
    | "findings"
    | "qa"
    | "closure"
  lifecycleState: AssessmentWorkspaceLifecycleState
  action: AssessmentWorkspaceAction
  canView: boolean
  canEdit: boolean
}


export interface AssessmentWorkspaceActionExecutionResult {
  executable: boolean
  executed: boolean
  reason: string
}


export function executeAssessmentWorkspaceAction(
  context: AssessmentWorkspaceActionExecutionContext,
):
AssessmentWorkspaceActionExecutionResult {

  const command =
    resolveAssessmentWorkspaceActionCommand(
      {
        ...context,
      },
    )

  if (!command.executable) {
    return {
      executable: false,
      executed: false,
      reason: "Action command rejected by workspace policy",
    }
  }


  return {
    executable: true,
    executed: false,
    reason: "Command authorized but execution adapter is pending API binding",
  }

}
