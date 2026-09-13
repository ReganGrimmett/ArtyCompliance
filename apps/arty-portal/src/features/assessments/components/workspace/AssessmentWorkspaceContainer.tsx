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
  getAssessmentExecution,
} from "../../../../services/api/assessmentExecution"

import {
  getAssessmentWorkspace,
} from "../../../../services/api/assessmentWorkspace"

import AssessmentWorkspaceLoadingState from "./AssessmentWorkspaceLoadingState"

import AssessmentWorkspaceErrorState from "./AssessmentWorkspaceErrorState"

import AssessmentControlMapWorkspaceBoundary from "../../controlMap/AssessmentControlMapWorkspaceBoundary"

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

import type {
  AssessmentWorkspaceRecordFocus,
} from "./AssessmentWorkspaceContextModel"

import type {
  AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"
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
    liveExecution,
    setLiveExecution,
  ] =
    useState<
      AssessmentExecutionWorkspace
    >(
      execution,
    )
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



  useEffect(
    () => {
      let active =
        true

      getAssessmentExecution(
        organizationId,
        assessmentId,
      )
        .then(
          result => {
            if (active) {
              setLiveExecution(
                result,
              )
            }
          },
        )
        .catch(
          () => {
            if (active) {
              setError(
                'Unable to refresh assessment execution',
              )
            }
          },
        )

      return () => {
        active =
          false
      }
    },
    [
      assessmentId,
      organizationId,
      workspaceRevision,
    ],
  )

  const [
    recordFocus,
    setRecordFocus,
  ] =
    useState<
      AssessmentWorkspaceRecordFocus | null
    >(
      null,
    )

  function changeSection(
    nextSection:
      AssessmentWorkspaceSection,
  ) {
    setRecordFocus(
      null,
    )

    setInteractionState(
      current =>
        transitionAssessmentWorkspaceSection(
          current,
          nextSection,
        ),
    )
  }

  function openSection(
    nextSection:
      AssessmentWorkspaceSection,
    recordId?:
      string | null,
  ) {
    if (
      recordId &&
      (
        nextSection ===
          "evidence" ||
        nextSection ===
          "documents" ||
        nextSection ===
          "findings"
      )
    ) {
      setRecordFocus({
        section:
          nextSection,
        recordId,
      })
    } else {
      setRecordFocus(
        null,
      )
    }

    setInteractionState(
      current =>
        transitionAssessmentWorkspaceSection(
          current,
          nextSection,
        ),
    )
  }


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
      execution={liveExecution}
      section={section}
      focus={recordFocus}
      setSection={changeSection}
      openSection={openSection}
      refreshWorkspace={() =>
        setWorkspaceRevision(
          current =>
            current + 1,
        )
      }
    >

    <AssessmentControlMapWorkspaceBoundary>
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
            execution={liveExecution}
            overviewNavigation={
              <AssessmentWorkspaceNavigation
                value={section}
                onChange={changeSection}
              />
            }
          />
        </AssessmentWorkspaceErrorBoundary>
      ) : (
        <>
          <AssessmentWorkspaceNavigation
            value={section}
            onChange={changeSection}
          />

          <AssessmentWorkspaceErrorBoundary>
            <AssessmentWorkspaceContentRouter
              section={section}
              organizationId={organizationId}
              assessmentId={assessmentId}
              workspace={workspace}
              execution={liveExecution}
            />
          </AssessmentWorkspaceErrorBoundary>
        </>
      )}

    </AssessmentWorkspaceLayout>
    </AssessmentControlMapWorkspaceBoundary>

    </AssessmentWorkspaceProvider>
  )

}
