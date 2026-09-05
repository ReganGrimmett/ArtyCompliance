import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildOrganizationArtifactCreateRequest,
  emptyOrganizationArtifactCreationDraft,
  organizationArtifactCreationStepError,
  parseExpectedFileExtensions,
  setCreationApplicabilitySelection,
} from './organizationArtifactCreationModel'

describe(
  'Organization Artifact creation model',
  () => {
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
      'maps the canonical creation transaction without Artifact Definition identity',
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

        draft.assessmentIds = [
          'assessment-2',
          'assessment-1',
        ]

        const request =
          buildOrganizationArtifactCreateRequest(
            draft,
            'operation-1',
          )

        expect(
          request.artifactDefinitionId,
        ).toBeNull()

        expect(
          request.artifactDefinitionVersionId,
        ).toBeNull()

        expect(
          request.originOperationId,
        ).toBe(
          'operation-1',
        )

        expect(
          request.objectiveMappings,
        ).toEqual([
          {
            frameworkId:
              'framework-1',
            frameworkVersionId:
              'framework-version-1',
            frameworkNodeId:
              'framework-node-1',
            logicalNodeId:
              'logical-objective-1',
            mappingRationale:
              'Demonstrates account review.',
          },
        ])

        expect(
          request.configuration
            ?.expectedFileExtensions,
        ).toEqual([
          '.pdf',
          '.xlsx',
        ])

        expect(
          request.assessmentAssociations
            ?.map(
              item =>
                item.assessmentId,
            ),
        ).toEqual([
          'assessment-1',
          'assessment-2',
        ])
      },
    )
  },
)
