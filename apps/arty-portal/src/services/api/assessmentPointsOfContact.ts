import { apiClient } from './client'

export type AssessmentPointOfContactSource =
  | 'ArtyUser'
  | 'StoredContact'

export type AssessmentPointOfContactUserOption = {
  userId: string
  displayName: string
  email: string | null
}

export type OrganizationContactResult = {
  id: string
  organizationId: string
  displayName: string
  email: string | null
  phone: string | null
  title: string | null
  isActive: boolean
  concurrencyToken: string
}

export type AssessmentPointOfContactResult = {
  assignmentId: string
  source: AssessmentPointOfContactSource
  artyUserId: string | null
  organizationContactId: string | null
  displayName: string
  email: string | null
  phone: string | null
  title: string | null
  isPrimary: boolean
  assignedAtUtc: string
  concurrencyToken: string
}

export type AssessmentPointOfContactWorkspaceResult = {
  assessmentId: string
  pointsOfContact: AssessmentPointOfContactResult[]
  versionNumber: number
  concurrencyToken: string
}

export type CreateOrganizationContactRequest = {
  displayName: string
  email: string | null
  phone: string | null
  title: string | null
}

export type AssessmentPointOfContactSelection = {
  artyUserId: string | null
  organizationContactId: string | null
  isPrimary: boolean
}

export type ReplaceAssessmentPointsOfContactRequest = {
  expectedConcurrencyToken: string
  pointsOfContact: AssessmentPointOfContactSelection[]
}

export function assessmentPointOfContactBasePath(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/points-of-contact`
}

export async function getAssessmentPointsOfContact(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentPointOfContactWorkspaceResult>(
      assessmentPointOfContactBasePath(
        organizationId,
        assessmentId,
      ),
    )

  return response.data
}

export async function listAssessmentPointOfContactUsers(
  organizationId: string,
  assessmentId: string,
  search = '',
) {
  const response =
    await apiClient.get<AssessmentPointOfContactUserOption[]>(
      `${assessmentPointOfContactBasePath(
        organizationId,
        assessmentId,
      )}/directory/users`,
      {
        params: {
          search:
            search.trim() ||
            undefined,
        },
      },
    )

  return response.data
}

export async function listOrganizationContacts(
  organizationId: string,
  assessmentId: string,
  search = '',
) {
  const response =
    await apiClient.get<OrganizationContactResult[]>(
      `${assessmentPointOfContactBasePath(
        organizationId,
        assessmentId,
      )}/directory/contacts`,
      {
        params: {
          search:
            search.trim() ||
            undefined,
        },
      },
    )

  return response.data
}

export async function createOrganizationContact(
  organizationId: string,
  assessmentId: string,
  request: CreateOrganizationContactRequest,
) {
  const response =
    await apiClient.post<OrganizationContactResult>(
      `${assessmentPointOfContactBasePath(
        organizationId,
        assessmentId,
      )}/directory/contacts`,
      request,
    )

  return response.data
}

export async function replaceAssessmentPointsOfContact(
  organizationId: string,
  assessmentId: string,
  request: ReplaceAssessmentPointsOfContactRequest,
) {
  const response =
    await apiClient.put<AssessmentPointOfContactWorkspaceResult>(
      assessmentPointOfContactBasePath(
        organizationId,
        assessmentId,
      ),
      request,
    )

  return response.data
}