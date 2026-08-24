import type {
  AssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleAuthorization"

import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  canTransitionAssessmentWorkspace,
} from "./assessmentWorkspaceTransitionModel"


export interface AssessmentWorkspaceTransitionPresentation {

  action: AssessmentWorkspaceAction

  label: string

  available: boolean

}


export interface AssessmentWorkspaceTransitionPresentationContext {

  currentState: AssessmentWorkspaceLifecycleState

  targetState: AssessmentWorkspaceLifecycleState

  action: AssessmentWorkspaceAction

}


const transitionLabels:
Record<AssessmentWorkspaceAction,string> = {

  view:
    "View",

  edit:
    "Edit",

  submit:
    "Submit",

  approve:
    "Approve",

  close:
    "Close",

}


export function getAssessmentWorkspaceTransitionPresentation(
  context:
    AssessmentWorkspaceTransitionPresentationContext,
):
AssessmentWorkspaceTransitionPresentation {

  return {

    action:
      context.action,

    label:
      transitionLabels[context.action],

    available:
      canTransitionAssessmentWorkspace(
        {
          from:
            context.currentState,

          to:
            context.targetState,

          action:
            context.action,
        },
      ),

  }

}


export function isAssessmentWorkspaceTransitionVisible(
  context:
    AssessmentWorkspaceTransitionPresentationContext,
): boolean {

  return getAssessmentWorkspaceTransitionPresentation(
    context,
  )
    .available

}
