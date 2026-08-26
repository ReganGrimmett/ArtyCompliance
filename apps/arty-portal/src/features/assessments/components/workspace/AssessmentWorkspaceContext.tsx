import {
  useState,
} from 'react'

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

import {
  normalizeAssessmentWorkspaceSection,
} from '../../models/assessmentWorkspaceRouteState'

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
  refreshWorkspace: () => void
  children: ReactNode
}

export function AssessmentWorkspaceProvider({
  workspace,
  organizationId,
  assessmentId,
  execution,
  refreshWorkspace,
  children,
}: Props) {
  const [
    section,
    setSection,
  ] =
    useState(
      normalizeAssessmentWorkspaceSection(
        new URLSearchParams(
          window.location.search,
        ).get(
          'section',
        ) ?? undefined,
      ),
    )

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
