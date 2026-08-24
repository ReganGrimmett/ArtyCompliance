import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import AssessmentWorkspaceOverview from "./AssessmentWorkspaceOverview"
import AssessmentRequirementsWorkspace from "./AssessmentRequirementsWorkspace"
import AssessmentWorkspaceSectionPanel from "./AssessmentWorkspaceSectionPanel"

import AssessmentQASubmissionWorkspace from "./AssessmentQASubmissionWorkspace"

import AssessmentQAReviewPanel from "./AssessmentQAReviewPanel"

import AssessmentQACommentPanel from "./AssessmentQACommentPanel"

import AssessmentQAReturnPanel from "./AssessmentQAReturnPanel"

import AssessmentClosureWorkflowPanel from "./AssessmentClosureWorkflowPanel"

import AssessmentClosureConfirmationPanel from "./AssessmentClosureConfirmationPanel"

import AssessmentClosureSummaryPanel from "./AssessmentClosureSummaryPanel"

import AssessmentImmutableSnapshotPanel from "./AssessmentImmutableSnapshotPanel"

import type {
  AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"


interface Props {
  section: AssessmentWorkspaceSection
  workspace: AssessmentWorkspaceReadModel
  execution: AssessmentExecutionWorkspace
}


export default function AssessmentWorkspaceContentRouter({
  section,
  workspace,
  execution,
}: Props) {

  if (section === "overview") {
    return (
      <AssessmentWorkspaceOverview
        workspace={workspace}
        execution={execution}
      />
    )
  }


  if (section === "requirements") {
    return (
      <AssessmentRequirementsWorkspace
        execution={execution}
      />
    )
  }


  if (section === "history") {
    return (
      <>
        <AssessmentQASubmissionWorkspace />

        <AssessmentQAReviewPanel />

        <AssessmentQACommentPanel />

        <AssessmentQAReturnPanel />

        <AssessmentClosureWorkflowPanel />

        <AssessmentClosureConfirmationPanel />

        <AssessmentClosureSummaryPanel />

        <AssessmentImmutableSnapshotPanel />
      </>
    )
  }


  return (
    <AssessmentWorkspaceSectionPanel
      section={section}
    />
  )
}
