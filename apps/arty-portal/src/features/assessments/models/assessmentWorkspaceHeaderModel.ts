import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

export interface AssessmentWorkspaceHeaderContext {
  assessmentName: string
  organizationName: string
  status: string
  currentSection: AssessmentWorkspaceSection
  completionPercentage: number
}

export function createAssessmentWorkspaceHeaderContext(
  currentSection: AssessmentWorkspaceSection,
): AssessmentWorkspaceHeaderContext {
  return {
    assessmentName: "",
    organizationName: "",
    status: "Preparation",
    currentSection,
    completionPercentage: 0,
  }
}
