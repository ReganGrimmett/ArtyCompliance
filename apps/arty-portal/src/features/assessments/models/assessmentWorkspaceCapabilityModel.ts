import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

import {
  canAccessAssessmentWorkspaceSection,
  type AssessmentWorkspacePermissionContext,
} from "./assessmentWorkspacePermissionContext"

import type {
  AssessmentWorkspaceActionContext,
} from "./assessmentWorkspaceActionAuthorization"


export interface AssessmentWorkspaceCapabilityContext {
  section: AssessmentWorkspaceSection
  assessmentStatus?: string
  canView?: boolean
  canEdit?: boolean
  permissionContext?: AssessmentWorkspacePermissionContext
}


export interface AssessmentWorkspaceCapabilityResult {
  section: AssessmentWorkspaceSection
  available: boolean
  editable: boolean
}


export function resolveAssessmentWorkspaceCapability(
  context: AssessmentWorkspaceCapabilityContext,
): AssessmentWorkspaceCapabilityResult {

  return {
    section: context.section,
    available:
      context.canView !== false &&
      (
        !context.permissionContext ||
        canAccessAssessmentWorkspaceSection(
          context.permissionContext,
          context.section,
        )
      ),
    editable: context.canEdit === true,
  }
}


export function isAssessmentWorkspaceCapabilityAvailable(
  context: AssessmentWorkspaceCapabilityContext,
): boolean {

  return resolveAssessmentWorkspaceCapability(context)
    .available
}

export function canAuthorizeAssessmentWorkspaceAction(
  context: AssessmentWorkspaceActionContext,
): boolean {

  return (
    context.canViewWorkspace ||
    context.canEditWorkspace ||
    context.canSubmitWorkspace ||
    context.canApproveWorkspace ||
    context.canCloseWorkspace
  )
}
