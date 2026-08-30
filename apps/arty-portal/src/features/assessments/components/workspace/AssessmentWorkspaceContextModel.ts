import {
  createContext,
} from 'react'

import type {
  AssessmentWorkspaceReadModel,
} from '../../../../services/api/assessmentWorkspace'

import type {
  AssessmentExecutionWorkspace,
} from '../../../../services/api/assessmentExecution'

import type {
  AssessmentWorkspaceSection,
} from './AssessmentWorkspaceSection'

import {
  createAssessmentWorkspacePermissionContext,
} from '../../models/assessmentWorkspacePermissionContext'

export type AssessmentWorkspaceRecordSection =
  | 'evidence'
  | 'documents'
  | 'findings'

export type AssessmentWorkspaceRecordFocus = {
  section: AssessmentWorkspaceRecordSection
  recordId: string
}

export interface AssessmentWorkspaceContextValue {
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

  permissionContext:
    ReturnType<
      typeof createAssessmentWorkspacePermissionContext
    >

  refreshWorkspace:
    () => void
}

export const AssessmentWorkspaceContext =
  createContext<
    AssessmentWorkspaceContextValue | undefined
  >(
    undefined,
  )
