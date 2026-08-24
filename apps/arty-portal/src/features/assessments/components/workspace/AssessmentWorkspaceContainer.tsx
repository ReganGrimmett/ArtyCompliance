import {
  useEffect,
  useState,
} from "react"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import {
  getAssessmentWorkspace,
} from "../../../../services/api/assessmentWorkspace"

import AssessmentWorkspaceLoadingState from "./AssessmentWorkspaceLoadingState"

import AssessmentWorkspaceErrorState from "./AssessmentWorkspaceErrorState"

import AssessmentWorkspaceLayout from "./AssessmentWorkspaceLayout"
import AssessmentWorkspaceContentRouter from "./AssessmentWorkspaceContentRouter"


interface Props {
  organizationId: string
  assessmentId: string
}


export default function AssessmentWorkspaceContainer({
  organizationId,
  assessmentId,
}: Props) {

  const [
    workspace,
    setWorkspace,
  ] = useState<AssessmentWorkspaceReadModel | null>(null)


  const [
    error,
    setError,
  ] = useState<string | null>(null)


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
      <AssessmentWorkspaceLoadingState />
    )
  }


  return (
    <AssessmentWorkspaceLayout
      workspace={workspace}
    >
      <AssessmentWorkspaceContentRouter
        section="overview"
        workspace={workspace}
        execution={workspace as any}
      />
    </AssessmentWorkspaceLayout>
  )

}
