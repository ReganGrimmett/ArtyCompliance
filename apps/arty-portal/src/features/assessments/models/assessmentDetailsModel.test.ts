import {
  describe,
  expect,
  test,
} from 'vitest'

import type {
  AssessmentDetail,
} from '../../../services/api/assessments'

import {
  assessmentDateForInput,
  createAssessmentUpdateRequest,
} from './assessmentDetailsModel'

function createAssessment():
  AssessmentDetail {
  return {
    id: 'assessment-1',
    name: 'Assessment',
    description: 'Original',
    frameworkId: 'framework-1',
    frameworkVersionId:
      'framework-version-1',
    framework: 'CMMC',
    level: '2',
    revision: 'Rev 2',
    assessmentType: 'Certification',
    status: 'Execution',
    outcome: 'Pending',
    determination: 'Pending',
    progressPercent: 63,
    readinessPercent: 71,
    requireArtifactQaApproval: null,
    creationMode: 'Blank',
    sourceTemplateId: null,
    sourceTemplateVersionId: null,
    sourceAssessmentId: null,
    assessmentDate:
      '2026-10-15T00:00:00Z',
    isFinalized: false,
    finalizedAtUtc: null,
    finalizedByUserId: null,
    reopenedAtUtc: null,
    reopenedByUserId: null,
    versionNumber: 7,
    concurrencyToken: 'token-7',
    createdByUserId: null,
    updatedByUserId: null,
    createdAtUtc:
      '2026-08-26T00:00:00Z',
    updatedAtUtc: null,
    teamMembers: [],
    customFields: [],
    lineage: [],
  }
}

describe(
  'assessment details model',
  () => {
    test(
      'maps editable fields and concurrency',
      () => {
        const request =
          createAssessmentUpdateRequest(
            createAssessment(),
            {
              name:
                '  2026 Assessment  ',
              description:
                ' Updated scope ',
              assessmentType:
                ' Readiness ',
              assessmentDate:
                '2026-11-01',
              requireArtifactQaApproval:
                true,
            },
          )

        expect(
          request.name,
        ).toBe(
          '2026 Assessment',
        )

        expect(
          request.description,
        ).toBe(
          'Updated scope',
        )

        expect(
          request.assessmentDate,
        ).toBe(
          '2026-11-01T00:00:00.000Z',
        )

        expect(
          request.expectedConcurrencyToken,
        ).toBe(
          'token-7',
        )
      },
    )

    test(
      'preserves workflow-owned values',
      () => {
        const current =
          createAssessment()

        const request =
          createAssessmentUpdateRequest(
            current,
            {
              name: current.name,
              description:
                current.description ?? '',
              assessmentType:
                current.assessmentType,
              assessmentDate:
                assessmentDateForInput(
                  current.assessmentDate,
                ),
              requireArtifactQaApproval:
                current
                  .requireArtifactQaApproval,
            },
          )

        expect(request.status)
          .toBe(current.status)

        expect(request.outcome)
          .toBe(current.outcome)

        expect(request.determination)
          .toBe(current.determination)

        expect(request.progressPercent)
          .toBe(
            current.progressPercent,
          )

        expect(request.readinessPercent)
          .toBe(
            current.readinessPercent,
          )
      },
    )

    test(
      'normalizes blank optional fields',
      () => {
        const request =
          createAssessmentUpdateRequest(
            createAssessment(),
            {
              name: 'Assessment',
              description: '   ',
              assessmentType:
                'Readiness',
              assessmentDate: '',
              requireArtifactQaApproval:
                null,
            },
          )

        expect(
          request.description,
        ).toBeNull()

        expect(
          request.assessmentDate,
        ).toBeNull()

        expect(
          request.teamMembers,
        ).toBeNull()

        expect(
          request.customFields,
        ).toBeNull()
      },
    )
  },
)
