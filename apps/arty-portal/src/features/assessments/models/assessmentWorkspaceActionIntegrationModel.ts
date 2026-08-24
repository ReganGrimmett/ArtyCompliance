import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  isAssessmentWorkspaceActionAvailable,
} from "./assessmentWorkspaceActionAvailability"

import {
  resolveAssessmentWorkspaceLifecyclePresentation,
} from "./assessmentWorkspaceLifecyclePresentationModel"


export interface AssessmentWorkspaceActionIntegrationContext {
  status?: string
  action: AssessmentWorkspaceAction
  section: string
canViewWorkspace: boolean
  canEditWorkspace?: boolean
  canSubmitWorkspace?: boolean
  canApproveWorkspace?: boolean
  canCloseWorkspace?: boolean
}


export function getAssessmentWorkspaceIntegratedActions(
  context: Omit<
    AssessmentWorkspaceActionIntegrationContext,
    "action"
  >,
): AssessmentWorkspaceAction[] {

  const lifecycle =
    resolveAssessmentWorkspaceLifecyclePresentation(
      context.status,
    )

  return lifecycle.actions.filter(
    action =>
      isAssessmentWorkspaceActionAvailable(
        {
          ...context,
          section:
            context.section === "qa"
              ? "closure"
              : context.section,
          action,
        },
      ),
  )

}


export function isAssessmentWorkspaceIntegratedActionAvailable(
  context: AssessmentWorkspaceActionIntegrationContext,
): boolean {

  return getAssessmentWorkspaceIntegratedActions(
    {
      status: context.status,
      section: context.section === "qa" ? "overview" : context.section,
      canViewWorkspace: context.canViewWorkspace,
      canEditWorkspace: context.canEditWorkspace,
      canSubmitWorkspace: context.canSubmitWorkspace,
      canApproveWorkspace: context.canApproveWorkspace,
      canCloseWorkspace: context.canCloseWorkspace,
    },
  )
    .includes(
      context.action,
    )

}
