import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"


export interface AssessmentWorkspaceInteractionState {
  section: AssessmentWorkspaceSection
  history: AssessmentWorkspaceSection[]
}


export function createAssessmentWorkspaceInteractionState(
  section: AssessmentWorkspaceSection = "overview",
): AssessmentWorkspaceInteractionState {

  return {
    section,
    history: [
      section,
    ],
  }
}


export function transitionAssessmentWorkspaceSection(
  state: AssessmentWorkspaceInteractionState,
  nextSection: AssessmentWorkspaceSection,
): AssessmentWorkspaceInteractionState {

  if (state.section === nextSection) {
    return state
  }

  return {
    section: nextSection,
    history: [
      ...state.history,
      nextSection,
    ],
  }
}


export function getPreviousAssessmentWorkspaceSection(
  state: AssessmentWorkspaceInteractionState,
):
AssessmentWorkspaceSection {

  if (state.history.length < 2) {
    return state.section
  }

  return state.history[
    state.history.length - 2
  ]
}
