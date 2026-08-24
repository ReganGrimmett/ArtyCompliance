import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../services/api/assessmentWorkspace"


export interface AssessmentWorkspaceHeaderContext {
  assessmentName: string
  organizationName: string
  status: string
  currentSection: AssessmentWorkspaceSection
  completionPercentage: number
}


export function createAssessmentWorkspaceHeaderContext(
  workspaceOrSection:
    | AssessmentWorkspaceReadModel
    | AssessmentWorkspaceSection,
  currentSection?: AssessmentWorkspaceSection,
): AssessmentWorkspaceHeaderContext {

  const hasWorkspace =
    typeof workspaceOrSection !== "string"


  const workspace = hasWorkspace
    ? workspaceOrSection
    : undefined


  const section =
    hasWorkspace
      ? currentSection ?? "overview"
      : workspaceOrSection


  return {
    assessmentName:
      "Assessment Workspace",

    organizationName:
      "Organization",

    status:
      "Preparation",

    currentSection:
      section,

    completionPercentage:
      workspace?.progress ?? 0,
  }
}
