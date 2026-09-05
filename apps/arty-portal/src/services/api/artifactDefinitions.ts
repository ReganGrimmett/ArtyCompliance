import {
  isAxiosError,
} from 'axios'

import {
  apiClient,
} from './client'

export const artifactRequirementLevels =
  ["Required","Optional"] as const

export const artifactCollectionMethods =
  ["Manual","Automatic"] as const

export const artifactMappingScopes =
  ["Node"] as const

export type ArtifactApplicabilityMode =
  | 'Unrestricted'
  | 'Restricted'

export type ArtifactApplicabilityDraft = {
  technologyMode:
    ArtifactApplicabilityMode
  technologyDefinitionIds:
    string[]
  serviceAgreementMode:
    ArtifactApplicabilityMode
  serviceAgreementDefinitionIds:
    string[]
}
export type ArtifactDefinitionFrameworkMapping = {
  frameworkId: string
  frameworkVersionId: string
  logicalNodeId: string | null
  mappingScope: string
}

export type ArtifactDefinitionRelationship = {
  relationshipType: string
  targetId: string
  referenceMode: string
  targetVersionId: string | null
  logicalNodeId: string | null
}

export type ArtifactDefinitionDraft = {
  name: string
  description: string | null
  artifactType: string
  requirementLevel: string
  collectionMethod: string
  collectionInstructions: string | null
  expectedEvidenceMetadataJson: string
  customFieldSchemaRegistryId: string | null
  customFieldSchemaVersionNumber: number | null
  artimationDefinitionId: string | null
  artimationVersionId: string | null
  effectiveFromUtc: string | null
  effectiveToUtc: string | null
  frameworkMappings:
    ArtifactDefinitionFrameworkMapping[]
  relationships:
    ArtifactDefinitionRelationship[]
  applicability?:
    ArtifactApplicabilityDraft | null
}

export type ArtifactDefinitionRegistryState = {
  id: string
  key: string
  sourceType: string
  sourceOrganizationId: string | null
  status: string
  currentPublishedVersionNumber: number | null
  draftBaseVersionNumber: number | null
  concurrencyToken: string
}

export type ArtifactDefinitionDraftEnvelope = {
  id: string
  draftBaseVersionNumber: number | null
  concurrencyToken: string
  draft: ArtifactDefinitionDraft
}

export type ArtifactDefinitionVersionSummary = {
  id: string
  versionNumber: number
  name: string
  artifactType: string
  requirementLevel: string
  collectionMethod: string
  fingerprint: string
  effectiveFromUtc: string | null
  effectiveToUtc: string | null
  publishedByUserId: string | null
  publishedAtUtc: string
}

export type ArtifactDefinitionVersionEnvelope = {
  id: string
  artifactDefinitionId: string
  versionNumber: number
  fingerprint: string
  publishedByUserId: string | null
  publishedAtUtc: string
  draft: ArtifactDefinitionDraft
}

export type ArtifactDefinitionPublicationResult = {
  artifactDefinitionId: string
  versionId: string
  versionNumber: number
  fingerprint: string
  concurrencyToken: string
}

export function artifactDefinitionBase(
  organizationId: string,
) {
  return `/api/organizations/${organizationId}/artifact-definitions`
}

export function artifactDefinitionVersionPath(
  organizationId: string,
  definitionId: string,
  versionId: string,
) {
  return `${artifactDefinitionBase(
    organizationId,
  )}/${definitionId}/versions/${versionId}`
}

export async function listArtifactDefinitions(
  organizationId: string,
) {
  const response =
    await apiClient.get<
      ArtifactDefinitionRegistryState[]
    >(
      artifactDefinitionBase(
        organizationId,
      ),
    )

  return response.data
}

export async function tryGetArtifactDefinitionDraft(
  organizationId: string,
  definitionId: string,
) {
  try {
    const response =
      await apiClient.get<
        ArtifactDefinitionDraftEnvelope
      >(
        `${artifactDefinitionBase(
          organizationId,
        )}/${definitionId}/draft`,
      )

    return response.data
  } catch (caught) {
    if (
      isAxiosError(caught) &&
      caught.response?.status === 404
    ) {
      return null
    }

    throw caught
  }
}

export async function listArtifactDefinitionVersions(
  organizationId: string,
  definitionId: string,
) {
  const response =
    await apiClient.get<
      ArtifactDefinitionVersionSummary[]
    >(
      `${artifactDefinitionBase(
        organizationId,
      )}/${definitionId}/versions`,
    )

  return response.data
}

export async function getArtifactDefinitionVersion(
  organizationId: string,
  definitionId: string,
  versionId: string,
) {
  const response =
    await apiClient.get<
      ArtifactDefinitionVersionEnvelope
    >(
      artifactDefinitionVersionPath(
        organizationId,
        definitionId,
        versionId,
      ),
    )

  return response.data
}

export async function createArtifactDefinition(
  organizationId: string,
  request: {
    key: string
    sourceType: string
    sourceOrganizationId: string | null
  },
) {
  try {
    const response =
      await apiClient.post<
        ArtifactDefinitionRegistryState
      >(
        artifactDefinitionBase(
          organizationId,
        ),
        request,
      )

    return response.data
  } catch (error: unknown) {
    const diagnostic =
      isAxiosError(error)
        ? error.response?.data ??
          error.message
        : error

    console.error(
      'CREATE ARTIFACT DEFINITION API ERROR',
      diagnostic,
    )

    throw error
  }
}

export async function saveArtifactDefinitionDraft(
  organizationId: string,
  definitionId: string,
  expectedConcurrencyToken: string,
  draft: ArtifactDefinitionDraft,
) {
  const response =
    await apiClient.put<
      ArtifactDefinitionRegistryState
    >(
      `${artifactDefinitionBase(
        organizationId,
      )}/${definitionId}/draft`,
      {
        expectedConcurrencyToken,
        draft,
      },
    )

  return response.data
}

export async function publishArtifactDefinition(
  organizationId: string,
  definitionId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      ArtifactDefinitionPublicationResult
    >(
      `${artifactDefinitionBase(
        organizationId,
      )}/${definitionId}/publish`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function retireArtifactDefinition(
  organizationId: string,
  definitionId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      ArtifactDefinitionRegistryState
    >(
      `${artifactDefinitionBase(
        organizationId,
      )}/${definitionId}/retire`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export type ArtifactDefinitionRemovalAction =
  | "Delete"
  | "Retire"
  | "None"


export type ArtifactDefinitionRemovalPlan = {
  artifactDefinitionId:string
  action:ArtifactDefinitionRemovalAction
  reason:string
}


export type ArtifactDefinitionDeletionResult = {
  artifactDefinitionId:string
  key:string
  deletedAtUtc:string
}


export async function getArtifactDefinitionRemovalPlan(
  organizationId:string,
  definitionId:string,
){
  const response =
    await apiClient.get<
      ArtifactDefinitionRemovalPlan
    >(
      `${artifactDefinitionBase(
        organizationId,
      )}/${definitionId}/removal-plan`,
    )

  return response.data
}


export async function deleteArtifactDefinition(
  organizationId:string,
  definitionId:string,
  expectedConcurrencyToken:string,
){
  const response =
    await apiClient.delete<
      ArtifactDefinitionDeletionResult
    >(
      `${artifactDefinitionBase(
        organizationId,
      )}/${definitionId}`,
      {
        params:{
          expectedConcurrencyToken,
        },
      },
    )

  return response.data
}