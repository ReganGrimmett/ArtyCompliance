import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

import {
  resolveAssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleStateModel"

import {
  canPerformAssessmentWorkspaceLifecycleAction,
  type AssessmentWorkspaceLifecycleContext,
} from "./assessmentWorkspaceLifecycleAuthorization"

import {
  canTransitionAssessmentWorkspace,
  type AssessmentWorkspaceTransitionRequest,
} from "./assessmentWorkspaceTransitionModel"


export type AssessmentWorkspaceAction =
  | "view"
  | "edit"
  | "submit"
  | "approve"
  | "close"


export interface AssessmentWorkspaceActionContext {
  section: AssessmentWorkspaceSection
  action: AssessmentWorkspaceAction

  canViewWorkspace: boolean
  canEditWorkspace: boolean
  canSubmitWorkspace: boolean
  canApproveWorkspace: boolean
  canCloseWorkspace: boolean
}


export interface AssessmentWorkspaceActionAuthorization {
  section: AssessmentWorkspaceSection
  action: AssessmentWorkspaceAction
  authorized: boolean
}


export function authorizeAssessmentWorkspaceAction(
  context: AssessmentWorkspaceActionContext,
): AssessmentWorkspaceActionAuthorization {

  let authorized = false

  switch (context.action) {

    case "view":
      authorized = context.canViewWorkspace
      break

    case "edit":
      authorized = context.canEditWorkspace
      break

    case "submit":
      authorized = context.canSubmitWorkspace
      break

    case "approve":
      authorized = context.canApproveWorkspace
      break

    case "close":
      authorized = context.canCloseWorkspace
      break

  }


  return {
    section: context.section,
    action: context.action,
    authorized,
  }
}


export function canPerformAssessmentWorkspaceAction(
  context: AssessmentWorkspaceActionContext,
): boolean {

  return authorizeAssessmentWorkspaceAction(context)
    .authorized

}

export function canPerformLifecycleControlledWorkspaceAction(
  context: AssessmentWorkspaceLifecycleContext & {
    status?: string
  },
): boolean {

  return canPerformAssessmentWorkspaceLifecycleAction(
    {
      state:
        resolveAssessmentWorkspaceLifecycleState(
          {
            status: context.status,
          },
        ),
      action: context.action,
    },
  )

}

export function canPerformWorkspaceTransitionAction(
  request: AssessmentWorkspaceTransitionRequest,
): boolean {

  return canTransitionAssessmentWorkspace(
    request,
  )

}
