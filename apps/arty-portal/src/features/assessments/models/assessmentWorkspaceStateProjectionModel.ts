import type {
  AssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleStateModel"

import {
  resolveAssessmentWorkspaceLifecyclePresentation,
} from "./assessmentWorkspaceLifecyclePresentationModel"

import {
  resolveAssessmentWorkspaceCapability,
} from "./assessmentWorkspaceCapabilityModel"

import {
  getAssessmentWorkspaceIntegratedActions,
} from "./assessmentWorkspaceActionIntegrationModel"


export interface AssessmentWorkspaceStateProjectionContext {
  assessmentId: string
  lifecycleState: AssessmentWorkspaceLifecycleState
  canViewWorkspace: boolean
  canEditWorkspace: boolean
  canSubmitWorkspace: boolean
}


export interface AssessmentWorkspaceStateProjection {
  assessmentId: string
  lifecycle: ReturnType<
    typeof resolveAssessmentWorkspaceLifecyclePresentation
  >
  capability: ReturnType<
    typeof resolveAssessmentWorkspaceCapability
  >
  actions: ReturnType<
    typeof getAssessmentWorkspaceIntegratedActions
  >
}


export function projectAssessmentWorkspaceState(
  context: AssessmentWorkspaceStateProjectionContext,
):
AssessmentWorkspaceStateProjection {

  return {
    assessmentId:
      context.assessmentId,

    lifecycle:
      resolveAssessmentWorkspaceLifecyclePresentation(
        context.lifecycleState,
      ),

    capability:
      resolveAssessmentWorkspaceCapability(
        {
          section: "overview",

          canView:
            context.canViewWorkspace,

          canEdit:
            context.canEditWorkspace,
        },
      ),

    actions:
      getAssessmentWorkspaceIntegratedActions(
        {
          section: "overview",
          canViewWorkspace:
            context.canViewWorkspace,
          canEditWorkspace:
            context.canEditWorkspace,
          canSubmitWorkspace:
            context.canSubmitWorkspace,
        },
      ),
  }

}
