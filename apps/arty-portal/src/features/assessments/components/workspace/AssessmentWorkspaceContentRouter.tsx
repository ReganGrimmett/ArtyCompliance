import type { ReactNode } from "react"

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

import {
  useAssessmentWorkspace,
} from "./useAssessmentWorkspace"



import AssessmentQASubmissionWorkspace from "./AssessmentQASubmissionWorkspace"

import AssessmentQAReviewPanel from "./AssessmentQAReviewPanel"

import AssessmentQACommentPanel from "./AssessmentQACommentPanel"

import AssessmentQAReturnPanel from "./AssessmentQAReturnPanel"

import AssessmentClosureWorkspace from "./AssessmentClosureWorkspace"

import {
  isAssessmentWorkspaceCapabilityAvailable,
} from "../../models/assessmentWorkspaceCapabilityModel"



import {
  resolveAssessmentWorkspaceLifecyclePresentation,
} from "../../models/assessmentWorkspaceLifecyclePresentationModel"



import {
  isAssessmentWorkspaceIntegratedActionAvailable,
} from "../../models/assessmentWorkspaceActionIntegrationModel"

import type {
  AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"

import {
  isAssessmentWorkspaceSectionAvailable,
} from "../../models/assessmentWorkspaceCapabilities"


interface Props {
  organizationId: string
  assessmentId: string
  section: AssessmentWorkspaceSection
  workspace: AssessmentWorkspaceReadModel
  execution: AssessmentExecutionWorkspace
  overviewNavigation?: ReactNode
}


export default function AssessmentWorkspaceContentRouter({
  section,
  organizationId,
  assessmentId,
  workspace,
  execution,
  overviewNavigation,
}: Props) {

  const {
    permissionContext,
  } = useAssessmentWorkspace()

    const {
    focus,
  } = useAssessmentWorkspace()
const lifecyclePresentation =
    resolveAssessmentWorkspaceLifecyclePresentation(
      workspace.qaStatus,
    )

  const canEditCurrentLifecycle =
    isAssessmentWorkspaceIntegratedActionAvailable(
      {
        status: workspace.qaStatus,
        section,
        action: "edit",
        canViewWorkspace: true,
        canEditWorkspace: true,
      },
    )

  void lifecyclePresentation
  void canEditCurrentLifecycle

  if (
    !isAssessmentWorkspaceSectionAvailable(section) ||
    !isAssessmentWorkspaceCapabilityAvailable(
      {
        section,
        canView: true,
        permissionContext,
      },
    )
  ) {
    return (
      <AssessmentWorkspaceSectionPanel
        section="overview"
      />
    )
  }

  if (section === "overview") {
    return (
      <AssessmentWorkspaceOverview
        workspace={workspace}
        execution={execution}
        navigation={overviewNavigation}
      />
    )
  }



  if (section === "evidence") {
    return (
      <AssessmentEvidenceWorkspace
        organizationId={organizationId}
        assessmentId={assessmentId}
              initialArtifactId={
          focus?.section === 'evidence'
            ? focus.recordId
            : null
        }/>
    )
  }

  if (section === "requirements") {
    return (
      <AssessmentRequirementsWorkspace
        organizationId={organizationId}
        assessmentId={assessmentId}
        execution={execution}
      />
    )
  }


  if (section === "documents") {
    return (
      <AssessmentDocumentsWorkspace
        organizationId={organizationId}
        assessmentId={assessmentId}
              initialDocumentId={
          focus?.section === 'documents'
            ? focus.recordId
            : null
        }/>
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
              initialFindingId={
          focus?.section === 'findings'
            ? focus.recordId
            : null
        }/>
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
      </>
    )
  }


  if (section === "closure") {
    return (
      <AssessmentClosureWorkspace
        organizationId={organizationId}
        assessmentId={assessmentId}
      />
    )
  }


  return (
    <AssessmentWorkspaceSectionPanel
      section={section}
    />
  )
}
