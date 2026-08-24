import {
  useEffect,
  useState,
} from "react"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

import {
  getAssessmentWorkspace,
} from "../../../../services/api/assessmentWorkspace"

import AssessmentWorkspaceLoadingState from "./AssessmentWorkspaceLoadingState"

import AssessmentWorkspaceErrorState from "./AssessmentWorkspaceErrorState"

import AssessmentWorkspaceLayout from "./AssessmentWorkspaceLayout"
import AssessmentWorkspaceContentRouter from "./AssessmentWorkspaceContentRouter"

import {
  type AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"

import {
  AssessmentWorkspaceNavigation,
} from "./AssessmentWorkspaceNavigation"

import {
  normalizeAssessmentWorkspaceSection,
} from "../../models/assessmentWorkspaceRouteState"

import AssessmentWorkspaceErrorBoundary from "./AssessmentWorkspaceErrorBoundary"


interface Props {
  organizationId: string
  assessmentId: string
  execution: AssessmentExecutionWorkspace
}


export default function AssessmentWorkspaceContainer({
  organizationId,
  assessmentId,
  execution,
}: Props) {

  const [
    workspace,
    setWorkspace,
  ] = useState<AssessmentWorkspaceReadModel | null>(null)


  const [
    error,
    setError,
  ] = useState<string | null>(null)


  const [
    section,
    setSection,
  ] = useState<AssessmentWorkspaceSection>(
    normalizeAssessmentWorkspaceSection(
      new URLSearchParams(window.location.search).get("section") ?? undefined
    )
  )


  useEffect(() => {

    let active = true

    setWorkspace(null)
    setError(null)

    getAssessmentWorkspace(
        organizationId,
        assessmentId,
      )
      .then(result => {

        if (active) {
          setWorkspace(result)
        }

      })
      .catch(() => {

        if (active) {
          setError(
            "Unable to load assessment workspace"
          )
        }

      })


    return () => {
      active = false
    }

  }, [
    assessmentId,
    organizationId,
  ])


  if (error) {
    return (
      <AssessmentWorkspaceErrorState
        message={error}
      />
    )
  }


  if (!workspace) {
    return (
      <AssessmentWorkspaceLoadingState
        section={section}
      />
    )
  }


  return (
    <AssessmentWorkspaceLayout
      workspace={workspace}
      section={section}
    >

      <AssessmentWorkspaceNavigation
        value={section}
        onChange={setSection}
      />


      <AssessmentWorkspaceErrorBoundary>

        <AssessmentWorkspaceContentRouter
          section={section}
          organizationId={organizationId}
          assessmentId={assessmentId}
          workspace={workspace}
          execution={execution}
        />

      </AssessmentWorkspaceErrorBoundary>

    </AssessmentWorkspaceLayout>
  )

}
