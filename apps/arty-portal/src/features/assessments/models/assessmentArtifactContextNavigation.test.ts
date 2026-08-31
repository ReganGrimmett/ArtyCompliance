import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  createAssessmentArtifactNavigation,
  createObjectiveAssessmentArtifactNavigation,
  focusAssessmentArtifact,
  focusAssessmentEvidenceRequest,
} from './assessmentArtifactContextNavigation'

describe(
  'Assessment Artifact contextual navigation',
  () => {
    const objectiveContext = {
      organizationId:
        'organization-1',
      assessmentId:
        'assessment-1',
      requirementNodeId:
        'requirement-1',
      objectiveNodeId:
        'objective-1',
      requirementCode:
        'AC.L2-3.1.1',
      objectiveCode:
        'AC.L2-3.1.1[a]',
    }

    it(
      'opens Objective Artifacts through the existing Assessment evidence section',
      () => {
        expect(
          createObjectiveAssessmentArtifactNavigation(
            objectiveContext,
          ),
        ).toEqual({
          section:
            'evidence',
          source:
            'objective',
          assessmentId:
            'assessment-1',
          filters: {
            requirementNodeId:
              'requirement-1',
            objectiveNodeId:
              'objective-1',
            artifactId:
              null,
            evidenceRequestId:
              null,
          },
        })
      },
    )

    it(
      'preserves Objective context while focusing an exact canonical Artifact',
      () => {
        const navigation =
          focusAssessmentArtifact(
            createObjectiveAssessmentArtifactNavigation(
              objectiveContext,
            ),
            'artifact-1',
          )

        expect(
          navigation.section,
        ).toBe(
          'evidence',
        )

        expect(
          navigation.filters,
        ).toEqual({
          requirementNodeId:
            'requirement-1',
          objectiveNodeId:
            'objective-1',
          artifactId:
            'artifact-1',
          evidenceRequestId:
            null,
        })
      },
    )

    it(
      'preserves Objective context while focusing a canonical Evidence Request',
      () => {
        const navigation =
          focusAssessmentEvidenceRequest(
            createObjectiveAssessmentArtifactNavigation(
              objectiveContext,
            ),
            'request-1',
          )

        expect(
          navigation.source,
        ).toBe(
          'evidenceRequest',
        )

        expect(
          navigation.filters
            .evidenceRequestId,
        ).toBe(
          'request-1',
        )

        expect(
          navigation.filters
            .objectiveNodeId,
        ).toBe(
          'objective-1',
        )
      },
    )

    it(
      'supports Assessment-level Artifact navigation without manufacturing Objective scope',
      () => {
        expect(
          createAssessmentArtifactNavigation(
            'assessment-1',
          ),
        ).toEqual({
          section:
            'evidence',
          source:
            'assessment',
          assessmentId:
            'assessment-1',
          filters: {
            requirementNodeId:
              null,
            objectiveNodeId:
              null,
            artifactId:
              null,
            evidenceRequestId:
              null,
          },
        })
      },
    )

    it(
      'fails closed when required Assessment or Objective identity is absent',
      () => {
        expect(
          () =>
            createAssessmentArtifactNavigation(
              '   ',
            ),
        ).toThrow(
          'Assessment identifier is required.',
        )

        expect(
          () =>
            createObjectiveAssessmentArtifactNavigation({
              ...objectiveContext,
              objectiveNodeId:
                '   ',
            }),
        ).toThrow(
          'Objective identifier is required.',
        )
      },
    )

    it(
      'fails closed when exact Artifact focus identity is absent',
      () => {
        const navigation =
          createObjectiveAssessmentArtifactNavigation(
            objectiveContext,
          )

        expect(
          () =>
            focusAssessmentArtifact(
              navigation,
              '   ',
            ),
        ).toThrow(
          'Artifact identifier is required.',
        )
      },
    )
  },
)