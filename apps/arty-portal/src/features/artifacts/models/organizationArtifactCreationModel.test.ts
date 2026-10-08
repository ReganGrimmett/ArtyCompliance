import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildOrganizationArtifactCreateRequest,
  emptyOrganizationArtifactCreationDraft,
  organizationArtifactCreationStepError,
  organizationArtifactCreationSteps,
  parseExpectedFileExtensions,
  setCreationApplicabilitySelection,
} from './organizationArtifactCreationModel'

describe(
  'Organization Artifact creation model',
  () => {
    it(
      'contains only creation-owned workflow steps',
      () => {
        expect(
          organizationArtifactCreationSteps,
        ).toEqual([
          'Basic Details',
          'Framework & Objectives',
          'Applicability',
          'Collection',
          'Review & Create',
        ])

        expect(
          organizationArtifactCreationSteps,
        ).not.toContain(
          'Assessments Using',
        )
      },
    )

    it(
      'normalizes expected extensions deterministically',
      () => {
        expect(
          parseExpectedFileExtensions(
            'PDF, .json; pdf\nXLSX',
          ),
        ).toEqual([
          '.json',
          '.pdf',
          '.xlsx',
        ])
      },
    )

    it(
      'adds and removes dynamic applicability selections',
      () => {
        const selected =
          setCreationApplicabilitySelection(
            {},
            'definition-1',
            [
              'value-2',
              'value-1',
              'value-1',
            ],
          )

        expect(
          selected,
        ).toEqual({
          'definition-1': [
            'value-1',
            'value-2',
          ],
        })

        expect(
          setCreationApplicabilitySelection(
            selected,
            'definition-1',
            [],
          ),
        ).toEqual({})
      },
    )

    it(
      'requires canonical basic identity',
      () => {
        expect(
          organizationArtifactCreationStepError(
            emptyOrganizationArtifactCreationDraft(),
            'Basic Details',
          ),
        ).toBe(
          'Artifact name is required.',
        )
      },
    )

    it(
      'requires one exact Framework Version and at least one Objective',
      () => {
        const draft =
          emptyOrganizationArtifactCreationDraft()

        draft.name =
          'Artifact'

        draft.artifactTypeKey =
          'report'

        draft.frameworkId =
          'framework-1'

        draft.frameworkVersionId =
          'version-1'

        expect(
          organizationArtifactCreationStepError(
            draft,
            'Framework & Objectives',
          ),
        ).toBe(
          'Select at least one assessment Objective.',
        )
      },
    )

    it(
      'rejects path-like expected filename patterns',
      () => {
        const draft =
          emptyOrganizationArtifactCreationDraft()

        draft.expectedFileNamePattern =
          '../report.pdf'

        expect(
          organizationArtifactCreationStepError(
            draft,
            'Collection',
          ),
        ).toBe(
          'Expected filename pattern cannot contain paths or control characters.',
        )
      },
    )

    it(
      'maps only creation-owned canonical state',
      () => {
        const draft =
          emptyOrganizationArtifactCreationDraft()

        draft.name =
          'Access Review'

        draft.description =
          'Quarterly access review'

        draft.artifactTypeKey =
          'access-review'

        draft.artifactTypeName =
          'Access Review'

        draft.frameworkId =
          'framework-1'

        draft.frameworkName =
          'CMMC'

        draft.frameworkVersionId =
          'framework-version-1'

        draft.frameworkVersionLabel =
          '2.0'

        draft.collectionMethod =
          'Automatic'

        draft.authenticationSourceId =
          'authentication-source-1'

        draft.authenticationSourceName =
          'Microsoft administrator sign-in'

        draft.objectives = [
          {
            id:
              'logical-objective-1',

            frameworkNodeId:
              'framework-node-1',

            frameworkVersionId:
              'framework-version-1',

            code:
              '3.1.1[a]',

            title:
              'Objective',

            controlCode:
              '3.1.1',

            controlTitle:
              'Control',

            domainTitle:
              'Access Control',

            mappingRationale:
              'Demonstrates account review.',
          },
        ]

        draft.applicability = {
          'definition-1': [
            'value-1',
          ],
        }

        draft.expectedFileExtensions =
          'pdf, .xlsx'

        const request =
          buildOrganizationArtifactCreateRequest(
            draft,
            'operation-1',
          )

        expect(
          request.collectionMethod,
        ).toBe(
          'Automatic',
        )

        expect(
          request.sourceType,
        ).toBe(
          'Automatic',
        )

        expect(
          request.authenticationSourceId,
        ).toBe(
          'authentication-source-1',
        )

        expect(
          request.artifactDefinitionId,
        ).toBeNull()

        expect(
          request.artifactDefinitionVersionId,
        ).toBeNull()

        expect(
          request.objectiveMappings,
        ).toHaveLength(
          1,
        )

        expect(
          request.configuration
            ?.expectedFileExtensions,
        ).toEqual([
          '.pdf',
          '.xlsx',
        ])

        expect(
          request,
        ).not.toHaveProperty(
          'assessmentAssociations',
        )

        expect(
          request.configuration,
        ).not.toHaveProperty(
          'scheduleExpression',
        )

        expect(
          request.configuration,
        ).not.toHaveProperty(
          'artimationVersionId',
        )

        expect(
          request.configuration,
        ).not.toHaveProperty(
          'integrationConnectionId',
        )
      },
    )
  },
)
