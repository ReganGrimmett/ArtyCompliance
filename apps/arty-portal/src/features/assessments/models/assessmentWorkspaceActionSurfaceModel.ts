import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  getAssessmentWorkspaceIntegratedActions,
} from "./assessmentWorkspaceActionIntegrationModel"


export interface AssessmentWorkspaceActionSurfaceContext {

  status?: string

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

  canViewWorkspace: boolean
  canEditWorkspace?: boolean
  canSubmitWorkspace?: boolean
  canApproveWorkspace?: boolean
  canCloseWorkspace?: boolean

}


export interface AssessmentWorkspaceActionSurface {

  canEdit: boolean
  canSubmit: boolean
  canApprove: boolean
  canClose: boolean

  actions: AssessmentWorkspaceAction[]

}


export function resolveAssessmentWorkspaceActionSurface(
  context: AssessmentWorkspaceActionSurfaceContext,
):
AssessmentWorkspaceActionSurface {

  const actions =
    getAssessmentWorkspaceIntegratedActions(
      context,
    )


  return {

    canEdit:
      actions.includes(
        "edit",
      ),

    canSubmit:
      actions.includes(
        "submit",
      ),

    canApprove:
      actions.includes(
        "approve",
      ),

    canClose:
      actions.includes(
        "close",
      ),

    actions,

  }

}
