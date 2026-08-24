import type {
  AssessmentWorkspaceCommandContext,
} from "./assessmentWorkspaceCommandModel"

import {
  resolveAssessmentWorkspaceCommand,
} from "./assessmentWorkspaceCommandModel"

import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"


export interface AssessmentWorkspaceActionCommandContext
  extends AssessmentWorkspaceCommandContext {
  action: AssessmentWorkspaceAction
}


export function resolveAssessmentWorkspaceActionCommand(
  context: AssessmentWorkspaceActionCommandContext,
) {

  return resolveAssessmentWorkspaceCommand(
    {
      assessmentId: context.assessmentId,
      section: context.section,
      lifecycleState: context.lifecycleState,
      action: context.action,
      canView: context.canView,
      canEdit: context.canEdit,
    },
  )

}
