import type {
  ReactNode,
} from 'react'

import type {
  AssessmentExecutionWorkspace,
} from '../../../../services/api/assessmentExecution'

import type {
  AssessmentWorkspaceReadModel,
} from '../../../../services/api/assessmentWorkspace'

import {
  createAssessmentWorkspacePermissionContext,
} from '../../models/assessmentWorkspacePermissionContext'

import type {
  AssessmentWorkspaceSection,
} from './AssessmentWorkspaceSection'

import {
  AssessmentWorkspaceContext,
  type AssessmentWorkspaceRecordFocus,
} from './AssessmentWorkspaceContextModel'

type Props = {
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

  focus:
    AssessmentWorkspaceRecordFocus | null

  setSection:
    (
      section:
        AssessmentWorkspaceSection,
    ) => void

  openSection:
    (
      section:
        AssessmentWorkspaceSection,
      recordId?:
        string | null,
    ) => void

  refreshWorkspace:
    () => void

  children:
    ReactNode
}

export function AssessmentWorkspaceProvider({
  workspace,
  organizationId,
  assessmentId,
  execution,
  section,
  focus,
  setSection,
  openSection,
  refreshWorkspace,
  children,
}: Props) {
  const permissionContext =
    createAssessmentWorkspacePermissionContext(
      {
        canViewWorkspace:
          true,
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
        focus,
        setSection,
        openSection,
        permissionContext,
        refreshWorkspace,
      }}
    >
      {children}
    </AssessmentWorkspaceContext.Provider>
  )
}
