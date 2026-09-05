import {
  createArtifactType,
  listArtifactTypes,
  setArtifactTypeActive,
  updateArtifactType,
} from '../../../services/api/artifactTypes'

import type {
  ArtifactTypeScope,
} from '../../../services/api/artifactTypes'

export class ArtifactTypeSettingsService {
  static async listAvailableArtifactTypes(
    organizationId: string,
  ) {
    return listArtifactTypes(
      organizationId,
      false,
    )
  }

  static async listArtifactTypes(
    organizationId: string,
    includeInactive = true,
  ) {
    return listArtifactTypes(
      organizationId,
      includeInactive,
    )
  }

  static async createArtifactType(
    organizationId: string,
    request: {
      scope: ArtifactTypeScope
      stableKey: string
      name: string
      description: string | null
    },
  ) {
    return createArtifactType(
      organizationId,
      request,
    )
  }

  static async updateArtifactType(
    organizationId: string,
    artifactTypeDefinitionId:
      string,
    request: {
      name: string
      description: string | null
      expectedConcurrencyToken:
        string
    },
  ) {
    return updateArtifactType(
      organizationId,
      artifactTypeDefinitionId,
      request,
    )
  }

  static async setArtifactTypeActive(
    organizationId: string,
    artifactTypeDefinitionId:
      string,
    request: {
      isActive: boolean
      expectedConcurrencyToken:
        string
    },
  ) {
    return setArtifactTypeActive(
      organizationId,
      artifactTypeDefinitionId,
      request,
    )
  }
}
