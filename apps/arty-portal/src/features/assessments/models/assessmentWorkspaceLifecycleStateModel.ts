export type AssessmentWorkspaceLifecycleState =
  | "Preparation"
  | "QASubmission"
  | "QAReview"
  | "Returned"
  | "ReadyForExecution"
  | "Execution"
  | "Closure"


export function resolveAssessmentWorkspaceLifecycleState(
  context: {
    status?: string
  },
): AssessmentWorkspaceLifecycleState {

  switch (
    context.status
  ) {

    case "preparation":
    case "Preparation":
      return "Preparation"

    case "qa_submission":
    case "QASubmission":
      return "QASubmission"

    case "qa_review":
    case "QAReview":
      return "QAReview"

    case "returned":
    case "Returned":
      return "Returned"

    case "ready_for_execution":
    case "ReadyForExecution":
      return "ReadyForExecution"

    case "execution":
    case "Execution":
      return "Execution"

    case "closure":
    case "Closure":
      return "Closure"

    default:
      return "Preparation"
  }
}


export function isAssessmentWorkspaceLifecycleStateKnown(
  context: {
    status?: string
  },
): boolean {

  return [
    "preparation",
    "Preparation",
    "qa_submission",
    "QASubmission",
    "qa_review",
    "QAReview",
    "returned",
    "Returned",
    "ready_for_execution",
    "ReadyForExecution",
    "execution",
    "Execution",
    "closure",
    "Closure",
  ].includes(
    context.status ?? "",
  )

}
