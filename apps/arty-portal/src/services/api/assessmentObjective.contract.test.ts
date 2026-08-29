import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource
  from './assessmentObjective.ts?raw'

describe(
  'Assessment Objective operational API contract',
  () => {
    it(
      'uses the canonical granular operational routes',
      () => {
        for (
          const route
          of [
            '/preparation-statuses',
            '/trending',
            '/implementation-statement',
            '/summary-notes',
            '/c3pao-evidence-statuses',
            '/final-determination',
            '/c3pao-assessment-notes',
            '/history',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            route,
          )
        }
      },
    )

    it(
      'preserves all concurrency domains',
      () => {
        expect(
          apiSource,
        ).toContain(
          'expectedOperationalConcurrencyToken',
        )

        expect(
          apiSource,
        ).toContain(
          'expectedAssessmentConcurrencyToken',
        )

        expect(
          apiSource,
        ).toContain(
          'expectedExecutionConcurrencyToken',
        )
      },
    )

    it(
      'uses separate Preparation and C3PAO status fields',
      () => {
        expect(
          apiSource,
        ).toContain(
          'preparationStatuses',
        )

        expect(
          apiSource,
        ).toContain(
          'c3PaoEvidenceStatuses',
        )

        expect(
          apiSource,
        ).toContain(
          'c3PaoAssessmentNotes',
        )
      },
    )
  },
)