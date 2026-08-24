import type {
  AssessmentWorkspaceSection,
} from "../components/workspace/AssessmentWorkspaceSection"


export interface AssessmentWorkspacePermissionContext {
  userId?: string
  organizationId?: string
  assessmentId?: string

  canViewWorkspace: boolean
  canEditWorkspace: boolean

  allowedSections?: AssessmentWorkspaceSection[]
}


export function createAssessmentWorkspacePermissionContext(
  overrides?: Partial<AssessmentWorkspacePermissionContext>,
): AssessmentWorkspacePermissionContext {

  return {
    canViewWorkspace: false,
    canEditWorkspace: false,
    allowedSections: [],
    ...overrides,
  }
}


export function canAccessAssessmentWorkspaceSection(
  context: AssessmentWorkspacePermissionContext,
  section: AssessmentWorkspaceSection,
): boolean {

  if (!context.canViewWorkspace) {
    return false
  }

  if (
    !context.allowedSections ||
    context.allowedSections.length === 0
  ) {
    return true
  }

  return context.allowedSections.includes(section)
}
