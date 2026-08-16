import type {
  ArtifactApplicabilityDraft,
} from '../../services/api/artifactDefinitions'

export type ArtifactApplicabilityGovernance = {
  requireTechnologyAssociations?:
    boolean
  requireServiceAgreementAssociations?:
    boolean
}

export function createDefaultArtifactApplicability():
  ArtifactApplicabilityDraft {
  return {
    technologyMode: 'Unrestricted',
    technologyDefinitionIds: [],
    serviceAgreementMode: 'Unrestricted',
    serviceAgreementDefinitionIds: [],
  }
}

export function effectiveArtifactApplicability(
  applicability:
    ArtifactApplicabilityDraft |
    null |
    undefined,
): ArtifactApplicabilityDraft {
  if (!applicability) {
    return createDefaultArtifactApplicability()
  }

  return {
    ...applicability,
    technologyDefinitionIds: [
      ...applicability
        .technologyDefinitionIds,
    ],
    serviceAgreementDefinitionIds: [
      ...applicability
        .serviceAgreementDefinitionIds,
    ],
  }
}

export function validateArtifactApplicability(
  applicability:
    ArtifactApplicabilityDraft |
    null |
    undefined,
  governance?:
    ArtifactApplicabilityGovernance,
) {
  const errors: string[] = []

  const effective =
    effectiveArtifactApplicability(
      applicability,
    )

  if (
    governance
      ?.requireTechnologyAssociations &&
    effective.technologyMode !==
      'Restricted'
  ) {
    errors.push(
      'Workspace governance requires technology associations; technology applicability must be Restricted.',
    )
  }

  if (
    governance
      ?.requireServiceAgreementAssociations &&
    effective.serviceAgreementMode !==
      'Restricted'
  ) {
    errors.push(
      'Workspace governance requires service-agreement associations; service-agreement applicability must be Restricted.',
    )
  }

  if (!applicability) {
    return errors
  }

  if (
    applicability.technologyMode ===
      'Restricted' &&
    applicability
      .technologyDefinitionIds
      .length === 0
  ) {
    errors.push(
      'Restricted technology applicability requires at least one in-scope technology.',
    )
  }

  if (
    applicability.technologyMode ===
      'Unrestricted' &&
    applicability
      .technologyDefinitionIds
      .length > 0
  ) {
    errors.push(
      'Technology associations cannot be retained when technology applicability is Unrestricted.',
    )
  }

  if (
    applicability.serviceAgreementMode ===
      'Restricted' &&
    applicability
      .serviceAgreementDefinitionIds
      .length === 0
  ) {
    errors.push(
      'Restricted service-agreement applicability requires at least one service agreement.',
    )
  }

  if (
    applicability.serviceAgreementMode ===
      'Unrestricted' &&
    applicability
      .serviceAgreementDefinitionIds
      .length > 0
  ) {
    errors.push(
      'Service-agreement associations cannot be retained when service-agreement applicability is Unrestricted.',
    )
  }

  return errors
}