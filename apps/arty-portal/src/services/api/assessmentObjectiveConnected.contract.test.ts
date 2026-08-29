import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './assessmentObjectiveConnected.ts?raw'

describe(
  'Assessment Objective connected API',
  () => {
    it(
      'uses the canonical connected routes',
      () => {
        for (
          const route
          of [
            '/connected',
            '/capabilities',
            '/discussion',
            '/poam/plans',
            '/poam',
            '/history/aggregate',
            '/findings',
            '/tasks',
          ]
        ) {
          expect(
            source,
          ).toContain(
            route,
          )
        }
      },
    )

    it(
      'keeps POA&M creation on plan concurrency',
      () => {
        expect(
          source,
        ).toContain(
          'expectedPlanConcurrencyToken',
        )

        expect(
          source,
        ).toContain(
          'AssessmentObjectivePoamPlanOption',
        )

        expect(
          source,
        ).toContain(
          'concurrencyToken',
        )
      },
    )

    it(
      'models connected objects as projections',
      () => {
        for (
          const contract
          of [
            'AssessmentObjectiveArtifactProjection',
            'AssessmentObjectiveDocumentProjection',
            'AssessmentObjectiveFindingProjection',
            'AssessmentObjectivePoamProjection',
            'AssessmentObjectiveTaskProjection',
            'AssessmentObjectiveAggregateHistoryItem',
          ]
        ) {
          expect(
            source,
          ).toContain(
            contract,
          )
        }
      },
    )
  },
)