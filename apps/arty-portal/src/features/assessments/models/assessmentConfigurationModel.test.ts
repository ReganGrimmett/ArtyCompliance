import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  AssessmentConfiguration,
} from '../../../services/api/assessmentConfiguration'

import {
  buildReplaceAssessmentAssessorsRequest,
  buildUpdateAssessmentConfigurationRequest,
  createAssessmentAssessorDrafts,
  createAssessmentConfigurationForm,
  validateAssessmentAssessorDrafts,
  validateAssessmentConfigurationForm,
} from './assessmentConfigurationModel'

function configuration():
  AssessmentConfiguration {
  return {
    assessmentId:
      '11111111-1111-1111-1111-111111111111',
    organizationId:
      '22222222-2222-2222-2222-222222222222',
    organizationName:
      'Example Organization',
    assessmentName:
      'CMMC Level 2',
    description:
      null,
    framework:
      'CMMC',
    level:
      '2',
    revision:
      '2.0',
    assessmentType:
      'Official',
    status:
      'Scheduled',
    assessmentDate:
      '2026-11-20T12:00:00Z',
    tenantReviewDueDate:
      '2026-10-01T12:00:00Z',
    readinessReviewDueDate:
      '2026-10-15T12:00:00Z',
    artifactDueDate:
      '2026-11-01T12:00:00Z',
    c3PaoOrganizationId:
      '33333333-3333-3333-3333-333333333333',
    c3PaoOrganizationName:
      'Example C3PAO',
    assessors: [
      {
        assignmentId:
          '44444444-4444-4444-4444-444444444444',
        userId:
          '55555555-5555-5555-5555-555555555555',
        displayName:
          'Lead Assessor',
        email:
          'assessor@example.test',
        isLead:
          true,
        assignedAtUtc:
          '2026-08-28T01:00:00Z',
        concurrencyToken:
          '66666666-6666-6666-6666-666666666666',
      },
    ],
    resources: [],
    versionNumber:
      7,
    concurrencyToken:
      '77777777-7777-7777-7777-777777777777',
  }
}

describe(
  'assessment configuration model',
  () => {
    it(
      'projects configuration into date input values',
      () => {
        expect(
          createAssessmentConfigurationForm(
            configuration(),
          ),
        ).toEqual({
          tenantReviewDueDate:
            '2026-10-01',
          readinessReviewDueDate:
            '2026-10-15',
          artifactDueDate:
            '2026-11-01',
          assessmentDate:
            '2026-11-20',
          c3PaoOrganizationId:
            '33333333-3333-3333-3333-333333333333',
        })
      },
    )

    it(
      'builds deterministic UTC configuration requests',
      () => {
        const current =
          configuration()

        const form =
          createAssessmentConfigurationForm(
            current,
          )

        form.c3PaoOrganizationId =
          ' '

        expect(
          buildUpdateAssessmentConfigurationRequest(
            current,
            form,
          ),
        ).toEqual({
          expectedConcurrencyToken:
            '77777777-7777-7777-7777-777777777777',
          assessmentDate:
            '2026-11-20T12:00:00.000Z',
          tenantReviewDueDate:
            '2026-10-01T12:00:00.000Z',
          readinessReviewDueDate:
            '2026-10-15T12:00:00.000Z',
          artifactDueDate:
            '2026-11-01T12:00:00.000Z',
          c3PaoOrganizationId:
            null,
        })
      },
    )

    it(
      'rejects out of order milestone dates',
      () => {
        const form =
          createAssessmentConfigurationForm(
            configuration(),
          )

        form.artifactDueDate =
          '2026-09-30'

        expect(
          validateAssessmentConfigurationForm(
            form,
          ),
        ).toBe(
          'Assessment due dates must follow Tenant Review, Readiness Review, Artifact, then Assessment date order.',
        )
      },
    )

    it(
      'allows omitted milestone dates while preserving order',
      () => {
        const form =
          createAssessmentConfigurationForm(
            configuration(),
          )

        form.readinessReviewDueDate =
          ''

        expect(
          validateAssessmentConfigurationForm(
            form,
          ),
        ).toBeNull()
      },
    )

    it(
      'projects current assessor assignments',
      () => {
        expect(
          createAssessmentAssessorDrafts(
            configuration(),
          ),
        ).toEqual([
          {
            userId:
              '55555555-5555-5555-5555-555555555555',
            displayName:
              'Lead Assessor',
            email:
              'assessor@example.test',
            isLead:
              true,
          },
        ])
      },
    )

    it(
      'rejects duplicate assessors and multiple leads',
      () => {
        const duplicate = [
          {
            userId:
              '55555555-5555-5555-5555-555555555555',
            displayName:
              'Assessor One',
            email:
              null,
            isLead:
              false,
          },
          {
            userId:
              '55555555-5555-5555-5555-555555555555',
            displayName:
              'Assessor One',
            email:
              null,
            isLead:
              false,
          },
        ]

        expect(
          validateAssessmentAssessorDrafts(
            duplicate,
          ),
        ).toBe(
          'The same assessor cannot be assigned more than once.',
        )

        const multipleLeads = [
          {
            userId:
              '55555555-5555-5555-5555-555555555555',
            displayName:
              'Assessor One',
            email:
              null,
            isLead:
              true,
          },
          {
            userId:
              '66666666-6666-6666-6666-666666666666',
            displayName:
              'Assessor Two',
            email:
              null,
            isLead:
              true,
          },
        ]

        expect(
          validateAssessmentAssessorDrafts(
            multipleLeads,
          ),
        ).toBe(
          'Only one active assessor can be designated Lead.',
        )
      },
    )

    it(
      'uses the latest assessment concurrency token for assessor replacement',
      () => {
        expect(
          buildReplaceAssessmentAssessorsRequest(
            configuration(),
            [
              {
                userId:
                  ' 55555555-5555-5555-5555-555555555555 ',
                displayName:
                  'Lead Assessor',
                email:
                  null,
                isLead:
                  true,
              },
            ],
          ),
        ).toEqual({
          expectedConcurrencyToken:
            '77777777-7777-7777-7777-777777777777',
          assessors: [
            {
              userId:
                '55555555-5555-5555-5555-555555555555',
              isLead:
                true,
            },
          ],
        })
      },
    )
  },
)