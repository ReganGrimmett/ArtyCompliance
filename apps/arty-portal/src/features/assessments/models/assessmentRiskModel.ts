export interface AssessmentRiskIndicator {
  assessmentId: string
  level: "Low" | "Medium" | "High"
  reasons: string[]
}

export function resolveAssessmentRisk(
  input: AssessmentRiskIndicator,
) {
  return input
}
