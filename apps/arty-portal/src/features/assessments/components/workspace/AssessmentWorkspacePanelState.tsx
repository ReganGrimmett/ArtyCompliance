import {
  getAssessmentWorkspacePanelMetadata,
} from "../../models/assessmentWorkspacePanelModel"

import type {
  AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"

interface Props {
  section: AssessmentWorkspaceSection
}

export default function AssessmentWorkspacePanelState({
  section,
}: Props) {

  const metadata =
    getAssessmentWorkspacePanelMetadata(section)

  return (
    <section>
      <h2>
        {metadata?.title ?? section}
      </h2>

      <p>
        {metadata?.emptyMessage ??
          "No data available."}
      </p>
    </section>
  )
}
