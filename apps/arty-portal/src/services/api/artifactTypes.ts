import {
  apiClient,
} from './client'

export const artifactTypeScopes = [
  'Organization',
  'Provider',
] as const

export type ArtifactTypeScope =
  (typeof artifactTypeScopes)[number]

export type ArtifactTypeDefinition = {
  id: string
  targetOrganizationId: string
  ownerOrganizationId: string
  scope: ArtifactTypeScope
  stableKey: string
  name: string
  description: string | null
  isActive: boolean
  createdByUserId: string
  createdAtUtc: string
  updatedByUserId: string | null
  updatedAtUtc: string | null
  concurrencyToken: string
}

export type CreateArtifactTypeRequest = {
  scope: ArtifactTypeScope
  stableKey: string
  name: string
  description: string | null
}

export type UpdateArtifactTypeRequest = {
  name: string
  description: string | null
  expectedConcurrencyToken: string
}

export type SetArtifactTypeActiveRequest = {
  isActive: boolean
  expectedConcurrencyToken: string
}

export function artifactTypeBase(
  organizationId: string,
) {
  return (
    `/api/organizations/${organizationId}` +
    '/artifacts/settings/types'
  )
}

export function artifactTypeItemPath(
  organizationId: string,
  artifactTypeDefinitionId: string,
) {
  return (
    `${artifactTypeBase(
      organizationId,
    )}/${artifactTypeDefinitionId}`
  )
}

export async function listArtifactTypes(
  organizationId: string,
  includeInactive = false,
) {
  const response =
    await apiClient.get<
      ArtifactTypeDefinition[]
    >(
      artifactTypeBase(
        organizationId,
      ),
      {
        params: {
          includeInactive,
        },
      },
    )

  return response.data
}

export async function getArtifactType(
  organizationId: string,
  artifactTypeDefinitionId: string,
) {
  const response =
    await apiClient.get<
      ArtifactTypeDefinition
    >(
      artifactTypeItemPath(
        organizationId,
        artifactTypeDefinitionId,
      ),
    )

  return response.data
}

export async function createArtifactType(
  organizationId: string,
  request: CreateArtifactTypeRequest,
) {
  const response =
    await apiClient.post<
      ArtifactTypeDefinition
    >(
      artifactTypeBase(
        organizationId,
      ),
      request,
    )

  return response.data
}

export async function updateArtifactType(
  organizationId: string,
  artifactTypeDefinitionId: string,
  request: UpdateArtifactTypeRequest,
) {
  const response =
    await apiClient.put<
      ArtifactTypeDefinition
    >(
      artifactTypeItemPath(
        organizationId,
        artifactTypeDefinitionId,
      ),
      request,
    )

  return response.data
}

export async function setArtifactTypeActive(
  organizationId: string,
  artifactTypeDefinitionId: string,
  request: SetArtifactTypeActiveRequest,
) {
  const response =
    await apiClient.put<
      ArtifactTypeDefinition
    >(
      `${artifactTypeItemPath(
        organizationId,
        artifactTypeDefinitionId,
      )}/active`,
      request,
    )

  return response.data
}
