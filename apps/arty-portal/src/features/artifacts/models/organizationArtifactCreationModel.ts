import type {
  CreateOrganizationArtifactRequest,
} from '../../../services/api/organizationArtifacts'

import type {
  ArtifactObjectiveOption,
} from '../components/workspace/creation/ArtifactObjectiveSelectorModel'

export type OrganizationArtifactCollectionMethod =
  | 'Manual'
  | 'Automatic'

export type OrganizationArtifactCreationStep =
  | 'Basic Details'
  | 'Framework & Objectives'
  | 'Applicability'
  | 'Collection'
  | 'Assessments Using'
  | 'Review & Create'

export const organizationArtifactCreationSteps:
  readonly OrganizationArtifactCreationStep[] = [
    'Basic Details',
    'Framework & Objectives',
    'Applicability',
    'Collection',
    'Assessments Using',
    'Review & Create',
  ]

export type OrganizationArtifactCreationObjective =
  ArtifactObjectiveOption & {
    mappingRationale: string
  }

export type OrganizationArtifactCreationDraft = {
  name: string
  description: string

  artifactTypeKey: string
  artifactTypeName: string

  frameworkId: string | null
  frameworkName: string
  frameworkVersionId: string | null
  frameworkVersionLabel: string

  objectives:
    OrganizationArtifactCreationObjective[]

  applicability:
    Record<string, string[]>

  collectionMethod:
    OrganizationArtifactCollectionMethod

  sourceSystem: string
  expectedFileNamePattern: string
  expectedFileExtensions: string
  collectionInstructions: string
  reviewerGuidance: string
  scheduleExpression: string

  assessmentIds: string[]
  assessmentLinkReason: string
}

export function emptyOrganizationArtifactCreationDraft():
  OrganizationArtifactCreationDraft {
  return {
    name:
      '',
    description:
      '',

    artifactTypeKey:
      '',
    artifactTypeName:
      '',

    frameworkId:
      null,
    frameworkName:
      '',
    frameworkVersionId:
      null,
    frameworkVersionLabel:
      '',

    objectives:
      [],

    applicability:
      {},

    collectionMethod:
      'Manual',

    sourceSystem:
      '',
    expectedFileNamePattern:
      '',
    expectedFileExtensions:
      '',
    collectionInstructions:
      '',
    reviewerGuidance:
      '',
    scheduleExpression:
      '',

    assessmentIds:
      [],
    assessmentLinkReason:
      '',
  }
}

export function parseExpectedFileExtensions(
  value: string,
) {
  return Array.from(
    new Set(
      value
        .split(
          /[,;\n]+/,
        )
        .map(
          item =>
            item
              .trim()
              .toLowerCase(),
        )
        .filter(Boolean)
        .map(
          item =>
            item.startsWith(
              '.',
            )
              ? item
              : `.${item}`,
        ),
    ),
  )
    .sort()
}

export function setCreationApplicabilitySelection(
  current:
    Record<string, string[]>,
  definitionId: string,
  valueIds:
    readonly string[],
) {
  const next = {
    ...current,
  }

  const normalized =
    Array.from(
      new Set(
        valueIds
          .map(
            value =>
              value.trim(),
          )
          .filter(Boolean),
      ),
    )
      .sort()

  if (
    normalized.length ===
    0
  ) {
    delete next[
      definitionId
    ]

    return next
  }

  next[
    definitionId
  ] =
    normalized

  return next
}

function basicDetailsError(
  draft:
    OrganizationArtifactCreationDraft,
) {
  if (
    !draft.name.trim()
  ) {
    return 'Artifact name is required.'
  }

  if (
    !draft.artifactTypeKey
      .trim()
  ) {
    return 'Artifact Type is required.'
  }

  return null
}

function mappingError(
  draft:
    OrganizationArtifactCreationDraft,
) {
  if (
    !draft.frameworkId ||
    !draft.frameworkVersionId
  ) {
    return 'Select a Framework with an available published version.'
  }

  if (
    draft.objectives.length ===
    0
  ) {
    return 'Select at least one assessment Objective.'
  }

  if (
    draft.objectives.some(
      objective =>
        !objective.id.trim() ||
        !objective.frameworkNodeId
          .trim() ||
        !objective.frameworkVersionId
          .trim(),
    )
  ) {
    return 'Every mapped Objective requires canonical Framework identities.'
  }

  if (
    draft.objectives.some(
      objective =>
        objective.frameworkVersionId !==
        draft.frameworkVersionId,
    )
  ) {
    return 'All mapped Objectives must come from the selected Framework Version.'
  }

  return null
}

function collectionError(
  draft:
    OrganizationArtifactCreationDraft,
) {
  const pattern =
    draft.expectedFileNamePattern
      .trim()

  const containsNullCharacter =
    Array.from(
      pattern,
    ).some(
      character =>
        character.charCodeAt(
          0,
        ) ===
        0,
    )

  if (
    pattern &&
    (
      pattern.includes(
        '\\',
      ) ||
      pattern.includes(
        '/',
      ) ||
      pattern.includes(
        '\r',
      ) ||
      pattern.includes(
        '\n',
      ) ||
      containsNullCharacter
    )
  ) {
    return 'Expected filename pattern cannot contain paths or control characters.'
  }

  const extensions =
    parseExpectedFileExtensions(
      draft.expectedFileExtensions,
    )

  if (
    extensions.length >
    25
  ) {
    return 'No more than 25 expected file extensions may be configured.'
  }

  if (
    extensions.some(
      extension =>
        !/^\.[a-z0-9][a-z0-9._+-]{0,30}$/i
          .test(
            extension,
          ),
    )
  ) {
    return 'Expected file extensions contain an invalid value.'
  }

  return null
}
export function organizationArtifactCreationStepError(
  draft:
    OrganizationArtifactCreationDraft,
  step:
    OrganizationArtifactCreationStep,
) {
  switch (step) {
    case 'Basic Details':
      return basicDetailsError(
        draft,
      )

    case 'Framework & Objectives':
      return mappingError(
        draft,
      )

    case 'Collection':
      return collectionError(
        draft,
      )

    case 'Review & Create':
      return (
        basicDetailsError(
          draft,
        ) ??
        mappingError(
          draft,
        ) ??
        collectionError(
          draft,
        )
      )

    default:
      return null
  }
}

export function buildOrganizationArtifactCreateRequest(
  draft:
    OrganizationArtifactCreationDraft,
  originOperationId: string,
): CreateOrganizationArtifactRequest {
  const applicabilitySelections =
    Object
      .entries(
        draft.applicability,
      )
      .filter(
        (
          [
            definitionId,
            valueIds,
          ],
        ) =>
          Boolean(
            definitionId.trim(),
          ) &&
          valueIds.length >
            0,
      )
      .sort(
        (
          [left],
          [right],
        ) =>
          left.localeCompare(
            right,
          ),
      )
      .map(
        (
          [
            definitionId,
            valueIds,
          ],
        ) => ({
          definitionId,
          valueIds:
            valueIds
              .slice()
              .sort(),
        }),
      )

  const assessmentAssociations =
    Array.from(
      new Set(
        draft.assessmentIds,
      ),
    )
      .sort()
      .map(
        assessmentId => ({
          assessmentId,
          linkReason:
            draft.assessmentLinkReason
              .trim() ||
            null,
        }),
      )

  return {
    name:
      draft.name.trim(),

    description:
      draft.description
        .trim() ||
      null,

    artifactType:
      draft.artifactTypeKey
        .trim(),

    collectionMethod:
      draft.collectionMethod,

    sourceType:
      draft.collectionMethod ===
      'Automatic'
        ? 'Artimation'
        : 'Manual',

    sourceSystem:
      draft.sourceSystem
        .trim() ||
      null,

    artifactDefinitionId:
      null,

    artifactDefinitionVersionId:
      null,

    originOperationId,

    metadataJson:
      JSON.stringify({
        creationSurface:
          'OrganizationArtifactCreationWizard',
      }),

    provenanceJson:
      JSON.stringify({
        source:
          'ArtyPortal',
        workflow:
          'OrganizationArtifactCreationWizard',
      }),

    applicabilitySelections,

    objectiveMappings:
      draft.objectives.map(
        objective => ({
          frameworkId:
            draft.frameworkId!,
          frameworkVersionId:
            objective.frameworkVersionId,
          frameworkNodeId:
            objective.frameworkNodeId,
          logicalNodeId:
            objective.id,
          mappingRationale:
            objective.mappingRationale
              .trim() ||
            null,
        }),
      ),

    configuration: {
      expectedFileNamePattern:
        draft.expectedFileNamePattern
          .trim() ||
        null,

      expectedFileExtensions:
        parseExpectedFileExtensions(
          draft.expectedFileExtensions,
        ),

      collectionInstructions:
        draft.collectionInstructions
          .trim() ||
        null,

      reviewerGuidance:
        draft.reviewerGuidance
          .trim() ||
        null,

      /*
       * Recipe and integration binding are configured through
       * the Artifact Automation workspace. Step 236J owns that
       * richer lifecycle. Creation stores the collection intent
       * without manufacturing an automation identity.
       */
      artimationDefinitionId:
        null,

      artimationVersionId:
        null,

      integrationConnectionId:
        null,

      scheduleExpression:
        draft.collectionMethod ===
          'Automatic'
          ? (
              draft.scheduleExpression
                .trim() ||
              null
            )
          : null,

      automationConfigurationJson:
        '{}',
    },

    assessmentAssociations,
  }
}
