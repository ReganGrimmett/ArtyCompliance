import type {
  ArtifactDefinitionDraft,
} from '../../../services/api/artifactDefinitions'

export type ArtifactCollectionMode =
  | 'manual'
  | 'automatic'

export type ArtifactDefinitionCreationStep =
  | 'Basic Details'
  | 'Framework & Objective Mappings'
  | 'Automatic Collection Setup'
  | 'Review & Create'

export type ArtifactDefinitionCreationIdentity = {
  name: string
  description: string
  artifactTypeKey: string
  artifactTypeName: string
}

export type ArtifactObjectiveMapping = {
  objectiveNodeId: string
  frameworkNodeId: string
  frameworkVersionId: string
  code: string
  title: string
  controlCode: string | null
  controlTitle: string | null
  domainTitle: string | null
}

export type ArtifactDefinitionCreationMapping = {
  frameworkId: string | null
  objectiveMappings:
    ArtifactObjectiveMapping[]
}

export type ArtifactManualCollectionConfiguration = {
  instructions: string
  requiredMetadata: string
  reviewerGuidance: string
}

export type ArtifactAutomaticCollectionConfiguration = {
  target: string
  playwrightInstructions: string
  authentication: string
  validationRules: string
  artimationDefinitionId: string | null
  artimationVersionId: string | null
}

export type ArtifactDefinitionCollectionConfiguration = {
  mode: ArtifactCollectionMode
  manual:
    ArtifactManualCollectionConfiguration
  automatic:
    ArtifactAutomaticCollectionConfiguration
}

export type ArtifactDefinitionGovernanceConfiguration = {
  lifecycle: string
  reviewFrequency: string
  retention: string
}

export type ArtifactDefinitionCreationDraft = {
  identity:
    ArtifactDefinitionCreationIdentity
  mappings:
    ArtifactDefinitionCreationMapping
  collection:
    ArtifactDefinitionCollectionConfiguration
  governance:
    ArtifactDefinitionGovernanceConfiguration
}

export const artifactDefinitionCreationSteps:
  readonly ArtifactDefinitionCreationStep[] =
  [
    'Basic Details',
    'Framework & Objective Mappings',
    'Review & Create',
  ]

export const automaticCollectionCreationBlocker =
  'Automatic collection requires a published Artimation definition/version binding before the Artifact can be created.'

export function artifactDefinitionCreationStepsFor(
  draft:
    ArtifactDefinitionCreationDraft,
): readonly ArtifactDefinitionCreationStep[] {
  if (
    draft.collection.mode ===
    'automatic'
  ) {
    return [
      'Basic Details',
      'Framework & Objective Mappings',
      'Automatic Collection Setup',
      'Review & Create',
    ]
  }

  return artifactDefinitionCreationSteps
}

export function emptyArtifactDefinitionCreationDraft():
  ArtifactDefinitionCreationDraft {
  return {
    identity: {
      name:
        '',
      description:
        '',
      artifactTypeKey:
        '',
      artifactTypeName:
        '',
    },

    mappings: {
      frameworkId:
        null,
      objectiveMappings:
        [],
    },

    collection: {
      mode:
        'manual',

      manual: {
        instructions:
          '',
        requiredMetadata:
          '',
        reviewerGuidance:
          '',
      },

      automatic: {
        target:
          '',
        playwrightInstructions:
          '',
        authentication:
          '',
        validationRules:
          '',
        artimationDefinitionId:
          null,
        artimationVersionId:
          null,
      },
    },

    governance: {
      lifecycle:
        '',
      reviewFrequency:
        '',
      retention:
        '',
    },
  }
}

function basicDetailsError(
  draft:
    ArtifactDefinitionCreationDraft,
) {
  if (
    !draft.identity.name.trim()
  ) {
    return 'Artifact name is required.'
  }

  if (
    !draft.identity.artifactTypeKey
      .trim()
  ) {
    return 'Artifact type is required.'
  }

  return null
}

function mappingError(
  draft:
    ArtifactDefinitionCreationDraft,
) {
  if (
    !draft.mappings.frameworkId
  ) {
    return 'Framework selection is required.'
  }

  if (
    draft.mappings
      .objectiveMappings.length ===
    0
  ) {
    return 'Select at least one mapped Objective.'
  }

  if (
    draft.mappings
      .objectiveMappings.some(
        mapping =>
          !mapping.objectiveNodeId
            .trim() ||
          !mapping.frameworkVersionId
            .trim(),
      )
  ) {
    return 'Every mapped Objective requires a stable Objective identity and Framework version.'
  }

  const frameworkVersions =
    new Set(
      draft.mappings
        .objectiveMappings.map(
          mapping =>
            mapping.frameworkVersionId,
        ),
    )

  if (
    frameworkVersions.size !==
    1
  ) {
    return 'Mapped Objectives must come from one Framework version.'
  }

  return null
}

function automaticConfigurationError(
  draft:
    ArtifactDefinitionCreationDraft,
) {
  if (
    draft.collection.mode !==
    'automatic'
  ) {
    return null
  }

  if (
    !draft.collection
      .automatic
      .playwrightInstructions
      .trim()
  ) {
    return 'Automatic collection instructions are required.'
  }

  return null
}

function automaticBindingError(
  draft:
    ArtifactDefinitionCreationDraft,
) {
  if (
    draft.collection.mode !==
    'automatic'
  ) {
    return null
  }

  if (
    !draft.collection
      .automatic
      .artimationDefinitionId ||
    !draft.collection
      .automatic
      .artimationVersionId
  ) {
    return automaticCollectionCreationBlocker
  }

  return null
}

export function artifactCreationStepError(
  draft:
    ArtifactDefinitionCreationDraft,
  step:
    ArtifactDefinitionCreationStep,
) {
  if (
    step ===
    'Basic Details'
  ) {
    return basicDetailsError(
      draft,
    )
  }

  if (
    step ===
    'Framework & Objective Mappings'
  ) {
    return mappingError(
      draft,
    )
  }

  if (
    step ===
    'Automatic Collection Setup'
  ) {
    return automaticConfigurationError(
      draft,
    )
  }

  return (
    basicDetailsError(
      draft,
    ) ??
    mappingError(
      draft,
    ) ??
    automaticConfigurationError(
      draft,
    ) ??
    automaticBindingError(
      draft,
    )
  )
}

export function artifactCreationSubmissionError(
  draft:
    ArtifactDefinitionCreationDraft,
) {
  return artifactCreationStepError(
    draft,
    'Review & Create',
  )
}

function readJsonString(
  value: unknown,
  propertyName: string,
) {
  if (
    !value ||
    typeof value !==
      'object'
  ) {
    return ''
  }

  const property =
    (
      value as
        Record<string, unknown>
    )[propertyName]

  return typeof property ===
    'string'
      ? property
      : ''
}

function parseEvidenceMetadata(
  json: string,
) {
  try {
    return JSON.parse(
      json,
    ) as unknown
  } catch {
    return null
  }
}

export function mapArtifactDefinitionDraftToCreationDraft(
  draft:
    ArtifactDefinitionDraft,
): ArtifactDefinitionCreationDraft {
  const mappings =
    draft.frameworkMappings ??
    []

  const frameworkIds =
    new Set(
      mappings.map(
        mapping =>
          mapping.frameworkId,
      ),
    )

  if (
    frameworkIds.size >
    1
  ) {
    throw new Error(
      'This Artifact Definition contains mappings from more than one Framework. The Organization Artifact editor supports one Framework per Artifact.',
    )
  }

  const frameworkVersionIds =
    new Set(
      mappings.map(
        mapping =>
          mapping.frameworkVersionId,
      ),
    )

  if (
    frameworkVersionIds.size >
    1
  ) {
    throw new Error(
      'This Artifact Definition contains mappings from more than one Framework version and cannot be edited through the single-Framework workflow.',
    )
  }

  if (
    mappings.some(
      mapping =>
        !mapping.logicalNodeId
          ?.trim(),
    )
  ) {
    throw new Error(
      'This Artifact Definition contains a non-node Framework mapping. Remap it to individual Objectives before editing it through this workflow.',
    )
  }

  const metadata =
    parseEvidenceMetadata(
      draft
        .expectedEvidenceMetadataJson,
    )

  const automatic =
    draft.collectionMethod
      .trim()
      .toLowerCase() ===
    'automatic'

  const frameworkId =
    mappings[0]
      ?.frameworkId ??
    null

  return {
    identity: {
      name:
        draft.name,
      description:
        draft.description ??
        '',
      artifactTypeKey:
        draft.artifactType,
      artifactTypeName:
        draft.artifactType,
    },

    mappings: {
      frameworkId,

      objectiveMappings:
        mappings.map(
          mapping => ({
            objectiveNodeId:
              mapping.logicalNodeId!,
            frameworkNodeId:
              '',
            frameworkVersionId:
              mapping.frameworkVersionId,
            code:
              mapping.logicalNodeId!,
            title:
              mapping.logicalNodeId!,
            controlCode:
              null,
            controlTitle:
              null,
            domainTitle:
              null,
          }),
        ),
    },

    collection: {
      mode:
        automatic
          ? 'automatic'
          : 'manual',

      manual: {
        instructions:
          automatic
            ? ''
            : (
                draft
                  .collectionInstructions ??
                ''
              ),
        requiredMetadata:
          readJsonString(
            metadata,
            'requiredMetadata',
          ),
        reviewerGuidance:
          readJsonString(
            metadata,
            'reviewerGuidance',
          ),
      },

      automatic: {
        target:
          '',
        playwrightInstructions:
          automatic
            ? (
                draft
                  .collectionInstructions ??
                ''
              )
            : '',
        authentication:
          '',
        validationRules:
          '',
        artimationDefinitionId:
          draft
            .artimationDefinitionId,
        artimationVersionId:
          draft
            .artimationVersionId,
      },
    },

    governance: {
      lifecycle:
        '',
      reviewFrequency:
        '',
      retention:
        '',
    },
  }
}

export function mapArtifactDefinitionCreationDraft(
  draft:
    ArtifactDefinitionCreationDraft,
): ArtifactDefinitionDraft {
  const manualMetadata =
    draft.collection.mode ===
    'manual'
      ? {
          requiredMetadata:
            draft.collection.manual
              .requiredMetadata
              .trim(),
          reviewerGuidance:
            draft.collection.manual
              .reviewerGuidance
              .trim(),
        }
      : {
          requiredMetadata:
            '',
          reviewerGuidance:
            '',
        }

  const frameworkId =
    draft.mappings
      .frameworkId

  return {
    name:
      draft.identity.name.trim(),

    description:
      draft.identity.description
        .trim() ||
      null,

    artifactType:
      draft.identity.artifactTypeKey
        .trim(),

    requirementLevel:
      'Required',

    collectionMethod:
      draft.collection.mode ===
      'automatic'
        ? 'Automatic'
        : 'Manual',

    collectionInstructions:
      (
        draft.collection.mode ===
        'automatic'
          ? draft.collection
              .automatic
              .playwrightInstructions
          : draft.collection
              .manual
              .instructions
      )
        .trim() ||
      null,

    expectedEvidenceMetadataJson:
      JSON.stringify(
        manualMetadata,
      ),

    customFieldSchemaRegistryId:
      null,

    customFieldSchemaVersionNumber:
      null,

    artimationDefinitionId:
      draft.collection.mode ===
      'automatic'
        ? draft.collection
            .automatic
            .artimationDefinitionId
        : null,

    artimationVersionId:
      draft.collection.mode ===
      'automatic'
        ? draft.collection
            .automatic
            .artimationVersionId
        : null,

    effectiveFromUtc:
      null,

    effectiveToUtc:
      null,

    frameworkMappings:
      frameworkId
        ? draft.mappings
            .objectiveMappings.map(
              mapping => ({
                frameworkId,
                frameworkVersionId:
                  mapping
                    .frameworkVersionId,
                logicalNodeId:
                  mapping
                    .objectiveNodeId,
                mappingScope:
                  'Node',
              }),
            )
        : [],

    relationships:
      [],

    applicability:
      null,
  }
}