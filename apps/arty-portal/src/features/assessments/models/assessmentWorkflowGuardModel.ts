export interface AssessmentWorkflowGuardResult {
  allowed:boolean
  reason?:string
}

export function checkAssessmentWorkflowGuard(
  allowed:boolean,
  reason?:string,
):AssessmentWorkflowGuardResult {

  return {
    allowed,
    reason,
  }
}
