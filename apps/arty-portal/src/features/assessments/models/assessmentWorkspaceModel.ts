import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

export interface AssessmentWorkspaceSectionMetadata {
  id: AssessmentWorkspaceSection
  label: string
  description: string
  operational: boolean
}

export const assessmentWorkspaceSectionMetadata:
  AssessmentWorkspaceSectionMetadata[] =
[
  {
    id: "overview",
    label: "Overview",
    description: "Assessment summary and readiness indicators",
    operational: true,
  },
  {
    id: "requirements",
    label: "Requirements",
    description: "Requirement hierarchy and objective evaluation",
    operational: true,
  },
  {
    id: "documents",
    label: "Documents",
    description: "Governed assessment documents and versions",
    operational: true,
  },
  {
    id: "ssp",
    label: "SSP",
    description: "System Security Plan workspace",
    operational: true,
  },
  {
    id: "evidence",
    label: "Artifacts / Evidence",
    description: "Evidence collection and artifact relationships",
    operational: true,
  },
  {
    id: "findings",
    label: "Findings / POA&M",
    description: "Assessment findings and remediation tracking",
    operational: true,
  },
  {
    id: "tasks",
    label: "Tasks",
    description: "Assessment work assignments",
    operational: true,
  },
  {
    id: "history",
    label: "History",
    description: "Assessment activity history",
    operational: true,
  },
  {
    id: "closure",
    label: "Closure",
    description: "Assessment closure workflow and snapshot",
    operational: true,
  },
]

export function getAssessmentWorkspaceSectionMetadata(
  section: AssessmentWorkspaceSection,
)
{
  return assessmentWorkspaceSectionMetadata.find(
    item => item.id === section,
  )
}
