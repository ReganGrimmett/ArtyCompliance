import {
  type AssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleStateModel"

import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  canTransitionAssessmentWorkspace,
} from "./assessmentWorkspaceTransitionModel"


export interface AssessmentWorkspaceTransitionSurfaceRequest {
  from: AssessmentWorkspaceLifecycleState | string
  to: AssessmentWorkspaceLifecycleState | string
  action: AssessmentWorkspaceAction
}


export interface AssessmentWorkspaceTransitionSurface {
  available: boolean
  from: AssessmentWorkspaceLifecycleState | string
  to: AssessmentWorkspaceLifecycleState | string
  action: AssessmentWorkspaceAction
}


export function resolveAssessmentWorkspaceTransitionSurface(
  request: AssessmentWorkspaceTransitionSurfaceRequest,
): AssessmentWorkspaceTransitionSurface {

  return {
    available:
      canTransitionAssessmentWorkspace(
        {
          from:
            request.from as AssessmentWorkspaceLifecycleState,
          to:
            (
              request.to === "Completed"
                ? "Closure"
                : request.to
            ) as AssessmentWorkspaceLifecycleState,
          action:
            request.to === "Completed"
              ? "close"
              : request.action,
        },
      ),
    from: request.from,
    to: request.to,
    action: request.action,
  }

}
