import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  ArtifactDefinitionDraft,
} from '../../../services/api/artifactDefinitions'

import {
  artifactCreationStepError,
  artifactCreationSubmissionError,
  artifactDefinitionCreationStepsFor,
  automaticCollectionCreationBlocker,
  emptyArtifactDefinitionCreationDraft,
  mapArtifactDefinitionCreationDraft,
  mapArtifactDefinitionDraftToCreationDraft,
} from './artifactDefinitionCreationWizardModel'

function validManualDraft() {
  const draft =
    emptyArtifactDefinitionCreationDraft()

  draft.identity.name =
    'Access Control Evidence'

  draft.identity.artifactTypeKey =
    'evidence.document'

  draft.identity.artifactTypeName =
    'Evidence Document'

  draft.mappings.frameworkId =
    'framework-1'

  draft.mappings.objectiveMappings = [
    {
      objectiveNodeId:
        'objective-logical-1',
      frameworkNodeId:
        'framework-node-1',
      frameworkVersionId:
        'framework-version-1',
      code:
        '3.1.1[a]',
      title:
        'Verify authorized access',
      controlCode:
        '3.1.1',
      controlTitle:
        'Authorized access',
      domainTitle:
        'Access Control',
    },
  ]

  return draft
}

function persistedDraft():
  ArtifactDefinitionDraft {
  return {
    name:
      'Access Control Evidence',
    description:
      'Evidence description',
    artifactType:
      'evidence.document',
    requirementLevel:
      'Required',
    collectionMethod:
      'Manual',
    collectionInstructions:
      'Upload the current export.',
    expectedEvidenceMetadataJson:
      JSON.stringify({
        requiredMetadata:
          'System and date',
        reviewerGuidance:
          'Confirm scope',
      }),
    customFieldSchemaRegistryId:
      null,
    customFieldSchemaVersionNumber:
      null,
    artimationDefinitionId:
      null,
    artimationVersionId:
      null,
    effectiveFromUtc:
      null,
    effectiveToUtc:
      null,
    frameworkMappings: [
      {
        frameworkId:
          'framework-1',
        frameworkVersionId:
          'framework-version-1',
        logicalNodeId:
          'objective-logical-1',
        mappingScope:
          'Node',
      },
    ],
    relationships:
      [],
    applicability:
      null,
  }
}

describe(
  'Artifact Definition creation wizard model',
  () => {
    it(
      'uses three steps for Manual collection',
      () => {
        const draft =
          validManualDraft()

        expect(
          artifactDefinitionCreationStepsFor(
            draft,
          ),
        ).toEqual([
          'Basic Details',
          'Framework & Objective Mappings',
          'Review & Create',
        ])
      },
    )

    it(
      'inserts Automatic Collection Setup immediately before Review',
      () => {
        const draft =
          validManualDraft()

        draft.collection.mode =
          'automatic'

        expect(
          artifactDefinitionCreationStepsFor(
            draft,
          ),
        ).toEqual([
          'Basic Details',
          'Framework & Objective Mappings',
          'Automatic Collection Setup',
          'Review & Create',
        ])
      },
    )

    it(
      'serializes selected Objective mappings using stable logical identity',
      () => {
        const mapped =
          mapArtifactDefinitionCreationDraft(
            validManualDraft(),
          )

        expect(
          mapped.frameworkMappings,
        ).toEqual([
          {
            frameworkId:
              'framework-1',
            frameworkVersionId:
              'framework-version-1',
            logicalNodeId:
              'objective-logical-1',
            mappingScope:
              'Node',
          },
        ])
      },
    )

    it(
      'round trips persisted Manual draft fields into edit state',
      () => {
        const restored =
          mapArtifactDefinitionDraftToCreationDraft(
            persistedDraft(),
          )

        expect(
          restored.identity.name,
        ).toBe(
          'Access Control Evidence',
        )

        expect(
          restored.mappings
            .frameworkId,
        ).toBe(
          'framework-1',
        )

        expect(
          restored.mappings
            .objectiveMappings[0]
            ?.objectiveNodeId,
        ).toBe(
          'objective-logical-1',
        )

        expect(
          restored.collection
            .manual
            .requiredMetadata,
        ).toBe(
          'System and date',
        )
      },
    )

    it(
      'rejects persisted definitions spanning multiple Frameworks',
      () => {
        const draft =
          persistedDraft()

        draft.frameworkMappings.push({
          frameworkId:
            'framework-2',
          frameworkVersionId:
            'framework-version-2',
          logicalNodeId:
            'objective-logical-2',
          mappingScope:
            'Node',
        })

        expect(
          () =>
            mapArtifactDefinitionDraftToCreationDraft(
              draft,
            ),
        ).toThrow(
          /more than one Framework/,
        )
      },
    )

    it(
      'requires Automatic instructions on the conditional step',
      () => {
        const draft =
          validManualDraft()

        draft.collection.mode =
          'automatic'

        expect(
          artifactCreationStepError(
            draft,
            'Automatic Collection Setup',
          ),
        ).toBe(
          'Automatic collection instructions are required.',
        )
      },
    )

    it(
      'keeps new Automatic submission fail closed without exact Artimation IDs',
      () => {
        const draft =
          validManualDraft()

        draft.collection.mode =
          'automatic'

        draft.collection
          .automatic
          .playwrightInstructions =
          'Navigate to the reporting page and export the current report.'

        expect(
          artifactCreationSubmissionError(
            draft,
          ),
        ).toBe(
          automaticCollectionCreationBlocker,
        )
      },
    )

    it(
      'preserves existing published Artimation binding identities during edit mapping',
      () => {
        const draft =
          persistedDraft()

        draft.collectionMethod =
          'Automatic'

        draft.collectionInstructions =
          'Collect the published report.'

        draft.artimationDefinitionId =
          'artimation-definition-1'

        draft.artimationVersionId =
          'artimation-version-1'

        const restored =
          mapArtifactDefinitionDraftToCreationDraft(
            draft,
          )

        expect(
          restored.collection
            .automatic
            .artimationDefinitionId,
        ).toBe(
          'artimation-definition-1',
        )

        expect(
          restored.collection
            .automatic
            .artimationVersionId,
        ).toBe(
          'artimation-version-1',
        )

        expect(
          artifactCreationSubmissionError(
            restored,
          ),
        ).toBeNull()
      },
    )
  },
)