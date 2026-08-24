export interface AssessmentWorkflowGuardResult {
  allowed: boolean
  reason?: string
}

export function allowAssessmentWorkflowAction(
  reason?: string,
): AssessmentWorkflowGuardResult {
  return {
    allowed: true,
    reason,
  }
}
