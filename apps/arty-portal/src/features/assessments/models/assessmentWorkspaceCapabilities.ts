import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

import {
  assessmentWorkspaceSectionMetadata,
} from "./assessmentWorkspaceModel"

export interface AssessmentWorkspaceCapability {
  section: AssessmentWorkspaceSection
  enabled: boolean
  label: string
}

export const assessmentWorkspaceCapabilities:
  AssessmentWorkspaceCapability[] =
assessmentWorkspaceSectionMetadata.map(
  section => ({
    section: section.id,
    enabled: section.operational,
    label: section.label,
  }),
)

export function isAssessmentWorkspaceSectionAvailable(
  section: AssessmentWorkspaceSection,
) {
  return assessmentWorkspaceCapabilities.some(
    capability =>
      capability.section === section &&
      capability.enabled,
  )
}
