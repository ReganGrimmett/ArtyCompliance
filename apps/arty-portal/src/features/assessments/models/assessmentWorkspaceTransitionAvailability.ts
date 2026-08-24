import type {
  AssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleAuthorization"

import type {
  AssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"

import {
  canTransitionAssessmentWorkspace,
} from "./assessmentWorkspaceTransitionModel"


export interface AssessmentWorkspaceTransitionAvailabilityContext {
  currentState: AssessmentWorkspaceLifecycleState
  targetState: AssessmentWorkspaceLifecycleState
  action: AssessmentWorkspaceAction
}


export interface AssessmentWorkspaceTransitionAvailability {
  currentState: AssessmentWorkspaceLifecycleState
  targetState: AssessmentWorkspaceLifecycleState
  action: AssessmentWorkspaceAction
  available: boolean
}


export function resolveAssessmentWorkspaceTransitionAvailability(
  context: AssessmentWorkspaceTransitionAvailabilityContext,
):
AssessmentWorkspaceTransitionAvailability {

  return {
    currentState: context.currentState,
    targetState: context.targetState,
    action: context.action,
    available:
      canTransitionAssessmentWorkspace(
        {
          from: context.currentState,
          to: context.targetState,
          action: context.action,
        },
      ),
  }

}


export function isAssessmentWorkspaceTransitionAvailable(
  context: AssessmentWorkspaceTransitionAvailabilityContext,
): boolean {

  return resolveAssessmentWorkspaceTransitionAvailability(
    context,
  )
    .available

}
