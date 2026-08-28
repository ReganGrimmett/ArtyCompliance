import {
  useEffect,
  useState,
} from "react"

import {
  createAssessmentWorkspaceInteractionState,
  transitionAssessmentWorkspaceSection,
} from "../../models/assessmentWorkspaceInteractionModel"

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
  AssessmentWorkspaceNavigation,
} from "./AssessmentWorkspaceNavigation"

import {
  normalizeAssessmentWorkspaceSection,
} from "../../models/assessmentWorkspaceRouteState"

import AssessmentWorkspaceErrorBoundary from "./AssessmentWorkspaceErrorBoundary"

import { AssessmentWorkspaceProvider } from "./AssessmentWorkspaceContext"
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
    workspaceRevision,
    setWorkspaceRevision,
  ] = useState(0)

  const [
    interactionState,
    setInteractionState,
  ] = useState(
    createAssessmentWorkspaceInteractionState(
      normalizeAssessmentWorkspaceSection(
        new URLSearchParams(window.location.search).get("section") ?? undefined
      ),
    ),
  )

  const section =
    interactionState.section


  useEffect(() => {

    let active = true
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
    workspaceRevision,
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
        />
    )
  }


  return (
    <AssessmentWorkspaceProvider
      workspace={workspace}
      organizationId={organizationId}
      assessmentId={assessmentId}
      execution={execution}
      section={section}
      setSection={(nextSection) =>
        setInteractionState(current =>
          transitionAssessmentWorkspaceSection(
            current,
            nextSection,
          ),
        )
      }
      refreshWorkspace={() =>
        setWorkspaceRevision(
          current =>
            current + 1,
        )
      }
    >

    <AssessmentWorkspaceLayout
      workspace={workspace}
    >

      {section === "overview" ? (
        <AssessmentWorkspaceErrorBoundary>
          <AssessmentWorkspaceContentRouter
            section={section}
            organizationId={organizationId}
            assessmentId={assessmentId}
            workspace={workspace}
            execution={execution}
            overviewNavigation={
              <AssessmentWorkspaceNavigation
                value={section}
                onChange={(nextSection) =>
                  setInteractionState(current =>
                    transitionAssessmentWorkspaceSection(
                      current,
                      nextSection,
                    ),
                  )
                }
              />
            }
          />
        </AssessmentWorkspaceErrorBoundary>
      ) : (
        <>
          <AssessmentWorkspaceNavigation
            value={section}
            onChange={(nextSection) =>
              setInteractionState(current =>
                transitionAssessmentWorkspaceSection(
                  current,
                  nextSection,
                ),
              )
            }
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
        </>
      )}

    </AssessmentWorkspaceLayout>

    </AssessmentWorkspaceProvider>
  )

}
