import {
  createArtifactApplicabilityDefinition,
  createArtifactApplicabilityValue,
  listArtifactApplicabilityDefinitions,
  updateArtifactApplicabilityDefinition,
  updateArtifactApplicabilityValue,
} from '../../../services/api/artifactApplicabilityConfiguration'

import type {
  CreateArtifactApplicabilityDefinitionRequest,
  CreateArtifactApplicabilityValueRequest,
  UpdateArtifactApplicabilityDefinitionRequest,
  UpdateArtifactApplicabilityValueRequest,
} from '../../../services/api/artifactApplicabilityConfiguration'

export class ArtifactApplicabilitySettingsService {
  static listDefinitions(
    organizationId: string,
    includeInactive = true,
    includeArchived = true,
  ) {
    return listArtifactApplicabilityDefinitions(
      organizationId,
      includeInactive,
      includeArchived,
    )
  }

  static createDefinition(
    organizationId: string,
    request:
      CreateArtifactApplicabilityDefinitionRequest,
  ) {
    return createArtifactApplicabilityDefinition(
      organizationId,
      request,
    )
  }

  static updateDefinition(
    organizationId: string,
    definitionId: string,
    request:
      UpdateArtifactApplicabilityDefinitionRequest,
  ) {
    return updateArtifactApplicabilityDefinition(
      organizationId,
      definitionId,
      request,
    )
  }

  static createValue(
    organizationId: string,
    definitionId: string,
    request:
      CreateArtifactApplicabilityValueRequest,
  ) {
    return createArtifactApplicabilityValue(
      organizationId,
      definitionId,
      request,
    )
  }

  static updateValue(
    organizationId: string,
    definitionId: string,
    valueId: string,
    request:
      UpdateArtifactApplicabilityValueRequest,
  ) {
    return updateArtifactApplicabilityValue(
      organizationId,
      definitionId,
      valueId,
      request,
    )
  }
}