import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"

export interface AssessmentWorkspacePanelMetadata {
  section: AssessmentWorkspaceSection
  title: string
  emptyMessage: string
  loadingMessage: string
}

export const assessmentWorkspacePanelMetadata:
  AssessmentWorkspacePanelMetadata[] =
[
  {
    section: "overview",
    title: "Assessment Overview",
    emptyMessage: "No assessment overview data available.",
    loadingMessage: "Loading assessment overview...",
  },
  {
    section: "requirements",
    title: "Requirements",
    emptyMessage: "No requirements available.",
    loadingMessage: "Loading requirements...",
  },
  {
    section: "documents",
    title: "Documents",
    emptyMessage: "No documents available.",
    loadingMessage: "Loading documents...",
  },
  {
    section: "ssp",
    title: "System Security Plan",
    emptyMessage: "No SSP content available.",
    loadingMessage: "Loading SSP...",
  },
  {
    section: "evidence",
    title: "Artifacts / Evidence",
    emptyMessage: "No evidence available.",
    loadingMessage: "Loading evidence...",
  },
  {
    section: "findings",
    title: "Findings / POA&M",
    emptyMessage: "No findings available.",
    loadingMessage: "Loading findings...",
  },
  {
    section: "tasks",
    title: "Tasks",
    emptyMessage: "No tasks available.",
    loadingMessage: "Loading tasks...",
  },
  {
    section: "history",
    title: "History",
    emptyMessage: "No history available.",
    loadingMessage: "Loading history...",
  },
  {
    section: "closure",
    title: "Closure",
    emptyMessage: "No closure information available.",
    loadingMessage: "Loading closure...",
  },
]

export function getAssessmentWorkspacePanelMetadata(
  section: AssessmentWorkspaceSection,
) {
  return assessmentWorkspacePanelMetadata.find(
    panel => panel.section === section,
  )
}
