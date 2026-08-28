import type {
  ReactNode,
} from 'react'

import type {
  AssessmentExecutionWorkspace,
} from '../../../../services/api/assessmentExecution'

import type {
  AssessmentWorkspaceReadModel,
} from '../../../../services/api/assessmentWorkspace'

import type {
  AssessmentWorkspaceSection,
} from './AssessmentWorkspaceSection'

import {
  createAssessmentWorkspacePermissionContext,
} from '../../models/assessmentWorkspacePermissionContext'

import {
  AssessmentWorkspaceContext,
} from './AssessmentWorkspaceContextModel'

type Props = {
  workspace:
    AssessmentWorkspaceReadModel
  organizationId: string
  assessmentId: string
  execution:
    AssessmentExecutionWorkspace
  section:
    AssessmentWorkspaceSection
  setSection:
    (
      section:
        AssessmentWorkspaceSection,
    ) => void
  refreshWorkspace: () => void
  children: ReactNode
}

export function AssessmentWorkspaceProvider({
  workspace,
  organizationId,
  assessmentId,
  execution,
  section,
  setSection,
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
        setSection,
        permissionContext,
        refreshWorkspace,
      }}
    >
      {children}
    </AssessmentWorkspaceContext.Provider>
  )
}