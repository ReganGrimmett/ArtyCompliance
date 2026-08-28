import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  AssessmentConfiguration,
} from '../../../../services/api/assessmentConfiguration'

import AssessmentConfigurationPanel from './AssessmentConfigurationPanel'

import {
  mergeAssessmentAssessorOptions,
  mergeAssessmentC3PaoOptions,
} from './AssessmentConfigurationPanel.helpers'

function configuration():
  AssessmentConfiguration {
  return {
    assessmentId:
      '11111111-1111-1111-1111-111111111111',
    organizationId:
      '22222222-2222-2222-2222-222222222222',
    organizationName:
      'Target Organization',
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
      '2026-12-01T12:00:00Z',
    tenantReviewDueDate:
      '2026-10-01T12:00:00Z',
    readinessReviewDueDate:
      '2026-10-15T12:00:00Z',
    artifactDueDate:
      '2026-11-01T12:00:00Z',
    c3PaoOrganizationId:
      '33333333-3333-3333-3333-333333333333',
    c3PaoOrganizationName:
      'Current C3PAO',
    assessors: [
      {
        assignmentId:
          '44444444-4444-4444-4444-444444444444',
        userId:
          '55555555-5555-5555-5555-555555555555',
        displayName:
          'Current Assessor',
        email:
          'current@example.test',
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
      4,
    concurrencyToken:
      '77777777-7777-7777-7777-777777777777',
  }
}

describe(
  'AssessmentConfigurationPanel',
  () => {
    it(
      'exports the configuration UI component',
      () => {
        expect(
          typeof AssessmentConfigurationPanel,
        ).toBe(
          'function',
        )
      },
    )

    it(
      'preserves the current C3PAO when it is no longer returned as a selectable candidate',
      () => {
        expect(
          mergeAssessmentC3PaoOptions(
            [],
            configuration(),
          ),
        ).toEqual([
          {
            organizationId:
              '33333333-3333-3333-3333-333333333333',
            name:
              'Current C3PAO',
          },
        ])
      },
    )

    it(
      'preserves current assessor identity projections when a directory lookup does not return them',
      () => {
        expect(
          mergeAssessmentAssessorOptions(
            [],
            configuration(),
          ),
        ).toEqual([
          {
            userId:
              '55555555-5555-5555-5555-555555555555',
            displayName:
              'Current Assessor',
            email:
              'current@example.test',
            source:
              'CurrentAssignment',
            isActive:
              true,
          },
        ])
      },
    )
  },
)