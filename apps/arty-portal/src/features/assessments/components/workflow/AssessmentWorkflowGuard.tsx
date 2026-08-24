export interface AssessmentWorkflowGuardResult {
  allowed:boolean
  reason?:string
}

export function evaluateAssessmentWorkflowGuard(
  allowed:boolean,
  reason?:string,
):AssessmentWorkflowGuardResult {

  return {
    allowed,
    reason,
  }
}
