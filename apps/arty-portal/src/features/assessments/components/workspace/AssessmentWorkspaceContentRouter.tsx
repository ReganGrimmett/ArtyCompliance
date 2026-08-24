import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import AssessmentWorkspaceOverview from "./AssessmentWorkspaceOverview"
import AssessmentFindingsWorkspace from "./AssessmentFindingsWorkspace"
import AssessmentEvidenceWorkspace from "./AssessmentEvidenceWorkspace"
import AssessmentRequirementsWorkspace from "./AssessmentRequirementsWorkspace"
import AssessmentWorkspaceSectionPanel from "./AssessmentWorkspaceSectionPanel"

import AssessmentDocumentsWorkspace from "./AssessmentDocumentsWorkspace"

import AssessmentSSPWorkspace from "./AssessmentSSPWorkspace"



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
  organizationId: string
  assessmentId: string
  section: AssessmentWorkspaceSection
  workspace: AssessmentWorkspaceReadModel
  execution: AssessmentExecutionWorkspace
}


export default function AssessmentWorkspaceContentRouter({
  section,
  organizationId,
  assessmentId,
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



  if (section === "evidence") {
    return (
      <AssessmentEvidenceWorkspace
        organizationId={organizationId}
        assessmentId={assessmentId}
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


  if (section === "documents") {
    return (
      <AssessmentDocumentsWorkspace
        organizationId={organizationId}
        assessmentId={assessmentId}
      />
    )
  }


  if (section === "ssp") {
    return (
      <AssessmentSSPWorkspace
        organizationId={organizationId}
        assessmentId={assessmentId}
      />
    )
  }



  if (section === "findings") {
    return (
      <AssessmentFindingsWorkspace
        organizationId={organizationId}
        assessmentId={assessmentId}
      />
    )
  }


  if (section === "tasks") {
    return (
      <AssessmentWorkspaceSectionPanel
        section={section}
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
