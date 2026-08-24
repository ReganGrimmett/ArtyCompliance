import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import type {
  AssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleAuthorization"


export interface AssessmentWorkspaceCommandContext {
  assessmentId: string
  section: string
  lifecycleState: AssessmentWorkspaceLifecycleState
  action: AssessmentWorkspaceAction
  canView: boolean
  canEdit: boolean
}


export interface AssessmentWorkspaceCommandResult {
  executable: boolean
  reason?: string
  action: AssessmentWorkspaceAction
}


export function resolveAssessmentWorkspaceCommand(
  context: AssessmentWorkspaceCommandContext,
): AssessmentWorkspaceCommandResult {

  if (!context.canView) {
    return {
      executable: false,
      reason: "Workspace access denied",
      action: context.action,
    }
  }

  if (
    (
      context.action === "edit" ||
      context.action === "submit" ||
      context.action === "close"
    ) &&
    !context.canEdit
  ) {
    return {
      executable: false,
      reason: "Workspace edit permission required",
      action: context.action,
    }
  }

  return {
    executable: true,
    action: context.action,
  }

}
