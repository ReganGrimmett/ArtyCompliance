import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  artifactEvidenceRequestBase,
  artifactEvidenceRequestRoute,
  buildArtifactEvidenceRequestQuery,
} from './artifactEvidenceRequests'

describe(
  'canonical Artifact Evidence Request API',
  () => {
    it(
      'uses the Assessment-scoped canonical C.C1 route',
      () => {
        expect(
          artifactEvidenceRequestBase(
            'org-1',
            'assessment-1',
          ),
        ).toBe(
          '/api/organizations/org-1/assessments/assessment-1/artifacts/evidence-requests',
        )

        expect(
          artifactEvidenceRequestRoute(
            'org-1',
            'assessment-1',
            'request-1',
          ),
        ).toBe(
          '/api/organizations/org-1/assessments/assessment-1/artifacts/evidence-requests/request-1',
        )
      },
    )

    it(
      'serializes composable server-side request filters',
      () => {
        const params =
          buildArtifactEvidenceRequestQuery({
            search:
              'MFA evidence',
            statuses: [
              'Open',
              'Under Review',
            ],
            priorities: [
              'High',
              'Normal',
            ],
            assignedToUserId:
              'user-1',
            dueFromUtc:
              '2026-09-01T00:00:00Z',
            dueToUtc:
              '2026-09-30T23:59:59Z',
            page:
              2,
            pageSize:
              50,
          })

        expect(
          params.get(
            'statuses',
          ),
        ).toBe(
          'Open,Under Review',
        )

        expect(
          params.get(
            'priorities',
          ),
        ).toBe(
          'High,Normal',
        )

        expect(
          params.get(
            'assignedToUserId',
          ),
        ).toBe(
          'user-1',
        )

        expect(
          params.get(
            'page',
          ),
        ).toBe(
          '2',
        )

        expect(
          params.get(
            'pageSize',
          ),
        ).toBe(
          '50',
        )
      },
    )

    it(
      'does not emit empty optional filters',
      () => {
        const params =
          buildArtifactEvidenceRequestQuery({
            search:
              '   ',
            statuses: [],
            priorities: [],
          })

        expect(
          Array.from(
            params.keys(),
          ),
        ).toEqual([])
      },
    )
  },
)