import {
  apiClient,
} from './client'

export const artifactApplicabilitySelectionModes = [
  'Single',
  'Multiple',
] as const

export type ArtifactApplicabilitySelectionMode =
  (typeof artifactApplicabilitySelectionModes)[number]

export type ArtifactApplicabilityValue = {
  id: string
  targetOrganizationId: string
  definitionId: string
  stableKey: string
  name: string
  description: string | null
  displayOrder: number
  isActive: boolean
  isArchived: boolean
  createdAtUtc: string
  updatedAtUtc: string
  concurrencyToken: string
}

export type ArtifactApplicabilityDefinition = {
  id: string
  targetOrganizationId: string
  stableKey: string
  name: string
  description: string | null
  selectionMode:
    ArtifactApplicabilitySelectionMode
  displayOrder: number
  isActive: boolean
  isArchived: boolean
  createdAtUtc: string
  updatedAtUtc: string
  concurrencyToken: string
  values: ArtifactApplicabilityValue[]
}

export type CreateArtifactApplicabilityDefinitionRequest = {
  name: string
  description: string | null
  selectionMode:
    ArtifactApplicabilitySelectionMode
  displayOrder: number
}

export type UpdateArtifactApplicabilityDefinitionRequest = {
  name: string
  description: string | null
  selectionMode:
    ArtifactApplicabilitySelectionMode
  displayOrder: number
  isActive: boolean
  isArchived: boolean
  expectedConcurrencyToken: string
}

export type CreateArtifactApplicabilityValueRequest = {
  name: string
  description: string | null
  displayOrder: number
}

export type UpdateArtifactApplicabilityValueRequest = {
  name: string
  description: string | null
  displayOrder: number
  isActive: boolean
  isArchived: boolean
  expectedConcurrencyToken: string
}

export function artifactApplicabilityConfigurationBase(
  organizationId: string,
) {
  return (
    `/api/organizations/${organizationId}` +
    '/artifacts/settings/applicability'
  )
}

export function artifactApplicabilityDefinitionPath(
  organizationId: string,
  definitionId: string,
) {
  return (
    `${artifactApplicabilityConfigurationBase(
      organizationId,
    )}/${definitionId}`
  )
}

export function artifactApplicabilityValuePath(
  organizationId: string,
  definitionId: string,
  valueId: string,
) {
  return (
    `${artifactApplicabilityDefinitionPath(
      organizationId,
      definitionId,
    )}/values/${valueId}`
  )
}

export async function listArtifactApplicabilityDefinitions(
  organizationId: string,
  includeInactive = false,
  includeArchived = false,
) {
  const response =
    await apiClient.get<
      ArtifactApplicabilityDefinition[]
    >(
      artifactApplicabilityConfigurationBase(
        organizationId,
      ),
      {
        params: {
          includeInactive,
          includeArchived,
        },
      },
    )

  return response.data
}

export async function createArtifactApplicabilityDefinition(
  organizationId: string,
  request:
    CreateArtifactApplicabilityDefinitionRequest,
) {
  const response =
    await apiClient.post<
      ArtifactApplicabilityDefinition
    >(
      artifactApplicabilityConfigurationBase(
        organizationId,
      ),
      request,
    )

  return response.data
}

export async function updateArtifactApplicabilityDefinition(
  organizationId: string,
  definitionId: string,
  request:
    UpdateArtifactApplicabilityDefinitionRequest,
) {
  const response =
    await apiClient.put<
      ArtifactApplicabilityDefinition
    >(
      artifactApplicabilityDefinitionPath(
        organizationId,
        definitionId,
      ),
      request,
    )

  return response.data
}

export async function createArtifactApplicabilityValue(
  organizationId: string,
  definitionId: string,
  request:
    CreateArtifactApplicabilityValueRequest,
) {
  const response =
    await apiClient.post<
      ArtifactApplicabilityValue
    >(
      `${artifactApplicabilityDefinitionPath(
        organizationId,
        definitionId,
      )}/values`,
      request,
    )

  return response.data
}

export async function updateArtifactApplicabilityValue(
  organizationId: string,
  definitionId: string,
  valueId: string,
  request:
    UpdateArtifactApplicabilityValueRequest,
) {
  const response =
    await apiClient.put<
      ArtifactApplicabilityValue
    >(
      artifactApplicabilityValuePath(
        organizationId,
        definitionId,
        valueId,
      ),
      request,
    )

  return response.data
}