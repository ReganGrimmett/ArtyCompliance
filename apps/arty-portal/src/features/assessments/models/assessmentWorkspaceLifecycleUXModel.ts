import type {
  AssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleAuthorization"


export interface AssessmentWorkspaceLifecycleUX {

  state:
    AssessmentWorkspaceLifecycleState

  label:
    string

  description:
    string

}


const lifecyclePresentation:
Record<
  AssessmentWorkspaceLifecycleState,
  AssessmentWorkspaceLifecycleUX
> = {

  Preparation: {
    state: "Preparation",
    label: "Preparation",
    description:
      "Assessment preparation and evidence collection",
  },

  QASubmission: {
    state: "QASubmission",
    label: "QA Submission",
    description:
      "Assessment package submitted for quality review",
  },

  QAReview: {
    state: "QAReview",
    label: "QA Review",
    description:
      "Quality review is in progress",
  },

  Returned: {
    state: "Returned",
    label: "Returned",
    description:
      "Updates are required before resubmission",
  },

  ReadyForExecution: {
    state: "ReadyForExecution",
    label: "Ready for Execution",
    description:
      "Assessment is approved and ready to begin",
  },

  Execution: {
    state: "Execution",
    label: "Execution",
    description:
      "Assessment execution is active",
  },

  Closure: {
    state: "Closure",
    label: "Closure",
    description:
      "Assessment closure and finalization",
  },

}


export function getAssessmentWorkspaceLifecycleUX(
  state:
    AssessmentWorkspaceLifecycleState,
):
AssessmentWorkspaceLifecycleUX {

  return lifecyclePresentation[state]

}
