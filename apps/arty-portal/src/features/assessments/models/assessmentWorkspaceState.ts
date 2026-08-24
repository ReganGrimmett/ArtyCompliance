import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

export interface AssessmentWorkspaceState {
  activeSection: AssessmentWorkspaceSection
  selectedRequirementId?: string
  selectedDocumentId?: string
  selectedEvidenceId?: string
  selectedFindingId?: string
}

export function createAssessmentWorkspaceState(
  section: AssessmentWorkspaceSection = "overview",
):
AssessmentWorkspaceState
{
  return {
    activeSection: section,
  }
}
