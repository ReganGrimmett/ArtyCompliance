import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

export interface AssessmentWorkspaceRouteState {
  assessmentId: string
  organizationId: string
  section: AssessmentWorkspaceSection
}

export function createAssessmentWorkspaceRouteState(
  assessmentId: string,
  organizationId: string,
  section: AssessmentWorkspaceSection = "overview",
): AssessmentWorkspaceRouteState {
  return {
    assessmentId,
    organizationId,
    section,
  }
}
export function normalizeAssessmentWorkspaceSection(
  section?: string,
): AssessmentWorkspaceSection {

  const sections: AssessmentWorkspaceSection[] = [
    "overview",
    "requirements",
    "documents",
    "ssp",
    "evidence",
    "findings",
    "tasks",
    "history",
    "closure",
  ]

  if (
    section &&
    sections.includes(section as AssessmentWorkspaceSection)
  ) {
    return section as AssessmentWorkspaceSection
  }

  return "overview"
}
