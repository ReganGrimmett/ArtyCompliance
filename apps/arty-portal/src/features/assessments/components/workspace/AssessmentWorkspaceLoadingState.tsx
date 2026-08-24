import {
  getAssessmentWorkspacePanelMetadata,
} from "../../models/assessmentWorkspacePanelModel"

import type {
  AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"

interface Props {
  section?: AssessmentWorkspaceSection
}

export default function AssessmentWorkspaceLoadingState({
  section = "overview",
}: Props) {

  const metadata =
    getAssessmentWorkspacePanelMetadata(section)

  return (
    <p>
      {metadata?.loadingMessage ??
        "Loading workspace..."}
    </p>
  )
}
