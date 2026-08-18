import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  AssessmentSummary,
} from '../../services/api/assessments'

import type {
  ArtySecurityContext,
  ArtyWorkspace,
} from '../../auth/ArtySessionContext'

import {
  providerClientWorkspaces,
  recentAssessments,
  summarizeAssessments,
} from './dashboardModel'

function assessment(
  overrides:
    Partial<AssessmentSummary> = {},
): AssessmentSummary {
  return {
    id: 'assessment-1',
    name: 'Assessment',
    frameworkId: 'framework-1',
    frameworkVersionId:
      'framework-version-1',
    framework: 'CMMC',
    level: '2',
    revision: '2',
    assessmentType: 'CMMC',
    status: 'In Progress',
    outcome: null,
    progressPercent: 50,
    readinessPercent: 60,
    isFinalized: false,
    versionNumber: 1,
    concurrencyToken: 'token',
    createdAtUtc:
      '2026-08-01T00:00:00Z',
    updatedAtUtc: null,
    ...overrides,
  }
}

function context():
  ArtySecurityContext {
  return {
    organizationId: 'client-a',
    organizationName: 'Client A',
    targetOrganizationId:
      'client-a',
    targetOrganizationName:
      'Client A',
    actorOrganizationId:
      'provider-1',
    actorOrganizationName:
      'Provider One',
    role: 'Provider Admin',
    accessPath:
      'ProviderDelegated',
    designation: null,
    accessGrantId: 'grant-1',
    token: 'token',
    permissions: [],
  }
}

function workspace(
  targetOrganizationId: string,
  targetOrganizationName: string,
  actorOrganizationId:
    string | null = 'provider-1',
): ArtyWorkspace {
  return {
    targetOrganizationId,
    targetOrganizationName,
    targetOrganizationSlug:
      targetOrganizationId,
    actorOrganizationId,
    actorOrganizationName:
      actorOrganizationId
        ? 'Provider One'
        : null,
    role:
      'Provider Assessment Manager',
    accessPath:
      actorOrganizationId
        ? 'ProviderDelegated'
        : 'DirectMember',
    designation: null,
    accessGrantId:
      actorOrganizationId
        ? `grant-${targetOrganizationId}`
        : null,
  }
}

describe(
  'dashboardModel',
  () => {
    it(
      'returns empty metrics safely',
      () => {
        expect(
          summarizeAssessments([]),
        ).toEqual({
          total: 0,
          active: 0,
          finalized: 0,
          averageProgressPercent: null,
          averageReadinessPercent: null,
        })
      },
    )

    it(
      'summarizes assessment progress and readiness',
      () => {
        expect(
          summarizeAssessments([
            assessment({
              progressPercent: 40,
              readinessPercent: 50,
            }),
            assessment({
              id: 'assessment-2',
              progressPercent: 80,
              readinessPercent: 70,
              isFinalized: true,
            }),
          ]),
        ).toEqual({
          total: 2,
          active: 1,
          finalized: 1,
          averageProgressPercent: 60,
          averageReadinessPercent: 60,
        })
      },
    )

    it(
      'ignores unavailable readiness values',
      () => {
        expect(
          summarizeAssessments([
            assessment({
              readinessPercent: null,
            }),
            assessment({
              id: 'assessment-2',
              readinessPercent: 80,
            }),
          ])
            .averageReadinessPercent,
        ).toBe(80)
      },
    )

    it(
      'orders recently updated assessments first',
      () => {
        const result =
          recentAssessments([
            assessment({
              id: 'older',
              updatedAtUtc:
                '2026-08-01T00:00:00Z',
            }),
            assessment({
              id: 'newer',
              updatedAtUtc:
                '2026-08-10T00:00:00Z',
            }),
          ])

        expect(
          result.map(
            item => item.id,
          ),
        ).toEqual([
          'newer',
          'older',
        ])
      },
    )

    it(
      'returns only clients delegated by the active provider actor',
      () => {
        const result =
          providerClientWorkspaces(
            [
              workspace(
                'client-b',
                'Beta Client',
              ),
              workspace(
                'client-a',
                'Alpha Client',
              ),
              workspace(
                'other-client',
                'Other Client',
                'provider-2',
              ),
              workspace(
                'provider-1',
                'Provider One',
                null,
              ),
            ],
            context(),
          )

        expect(
          result.map(
            item =>
              item.targetOrganizationName,
          ),
        ).toEqual([
          'Alpha Client',
          'Beta Client',
        ])
      },
    )
  },
)
