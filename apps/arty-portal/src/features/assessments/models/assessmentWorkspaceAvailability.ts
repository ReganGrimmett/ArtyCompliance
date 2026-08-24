import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

import {
  assessmentWorkspaceCapabilities,
} from "./assessmentWorkspaceCapabilities"

export function getAvailableAssessmentWorkspaceSections() {
  return assessmentWorkspaceCapabilities
    .filter(capability => capability.enabled)
    .map(capability => capability.section)
}

export function canRenderAssessmentWorkspaceSection(
  section: AssessmentWorkspaceSection,
) {
  return getAvailableAssessmentWorkspaceSections()
    .includes(section)
}
