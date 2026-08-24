import {
  createContext,
  useContext,
  useState,
} from "react"

import type {
  ReactNode,
} from "react"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

import {
  createAssessmentWorkspacePermissionContext,
} from "../../models/assessmentWorkspacePermissionContext"


import {
  normalizeAssessmentWorkspaceSection,
} from "../../models/assessmentWorkspaceRouteState"

import type {
  AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"


interface AssessmentWorkspaceContextValue {

  workspace:
    AssessmentWorkspaceReadModel

  organizationId:
    string

  assessmentId:
    string

  execution:
    AssessmentExecutionWorkspace

  section:
    AssessmentWorkspaceSection

  setSection:
    (
      section: AssessmentWorkspaceSection,
    ) => void

  permissionContext:
    ReturnType<
      typeof createAssessmentWorkspacePermissionContext
    >
}


const AssessmentWorkspaceContext =
  createContext<
    AssessmentWorkspaceContextValue | undefined
  >(undefined)


interface Props {

  workspace:
    AssessmentWorkspaceReadModel

  organizationId:
    string

  assessmentId:
    string

  execution:
    AssessmentExecutionWorkspace

  children:
    ReactNode

}


export function AssessmentWorkspaceProvider({
  workspace,
  organizationId,
  assessmentId,
  execution,
  children,
}: Props) {

  const [
    section,
    setSection,
  ] = useState(
    normalizeAssessmentWorkspaceSection(
      new URLSearchParams(window.location.search)
        .get("section") ?? undefined,
    ),
  )


  const permissionContext =
    createAssessmentWorkspacePermissionContext(
      {
        canViewWorkspace: true,
      },
    )


  return (
    <AssessmentWorkspaceContext.Provider
      value={{
        workspace,
        organizationId,
        assessmentId,
        execution,
        section,
        setSection,
        permissionContext,
      }}
    >
      {children}
    </AssessmentWorkspaceContext.Provider>
  )

}


export function useAssessmentWorkspace() {

  const context =
    useContext(
      AssessmentWorkspaceContext,
    )

  if (!context) {
    throw new Error(
      "useAssessmentWorkspace must be used inside AssessmentWorkspaceProvider",
    )
  }

  return context

}
