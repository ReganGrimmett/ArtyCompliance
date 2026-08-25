import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  canPerformAssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  canPerformLifecycleControlledWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"


export interface AssessmentWorkspaceActionAvailabilityContext {
  section: string
  action: AssessmentWorkspaceAction
  canViewWorkspace: boolean
  canEditWorkspace?: boolean
  canSubmitWorkspace?: boolean
  canApproveWorkspace?: boolean
  canCloseWorkspace?: boolean
  status?: string
}


export interface AssessmentWorkspaceActionAvailabilityResult {
  action: AssessmentWorkspaceAction
  available: boolean
}


export function resolveAssessmentWorkspaceActionAvailability(
  context: AssessmentWorkspaceActionAvailabilityContext,
):
AssessmentWorkspaceActionAvailabilityResult {

  const permissionAllowed =
    canPerformAssessmentWorkspaceAction(
      {
        section: context.section as import('../components/workspace/AssessmentWorkspaceSection').AssessmentWorkspaceSection,
        action: context.action,
        canViewWorkspace: context.canViewWorkspace,
        canEditWorkspace: context.canEditWorkspace ?? false,
        canSubmitWorkspace: context.canSubmitWorkspace ?? false,
        canApproveWorkspace: context.canApproveWorkspace ?? false,
        canCloseWorkspace: context.canCloseWorkspace ?? false,
      },
    )

  const lifecycleAllowed =
    canPerformLifecycleControlledWorkspaceAction(
      {
        action: context.action,
        status: context.status,
      },
    )

  return {
    action: context.action,
    available:
      permissionAllowed &&
      lifecycleAllowed,
  }

}


export function isAssessmentWorkspaceActionAvailable(
  context: AssessmentWorkspaceActionAvailabilityContext,
): boolean {

  return resolveAssessmentWorkspaceActionAvailability(
    context,
  )
    .available

}
