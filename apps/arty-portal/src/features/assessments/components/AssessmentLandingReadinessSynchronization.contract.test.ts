import {
  describe,
  expect,
  it,
} from 'vitest'

import landingSource
  from './AssessmentLandingExperience.tsx?raw'

describe(
  'Assessment landing readiness synchronization',
  () => {
    it(
      'renders backend Domain Control and Objective readiness projections',
      () => {
        expect(
          landingSource,
        ).toContain(
          'domainReadiness',
        )

        expect(
          landingSource,
        ).toContain(
          'controlReadiness',
        )

        expect(
          landingSource,
        ).toContain(
          'objectiveReadiness',
        )
      },
    )

    it(
      'refetches landing projections after Assessment changes',
      () => {
        expect(
          landingSource,
        ).toContain(
          'subscribeAssessmentProjectionChanged',
        )

        expect(
          landingSource,
        ).toContain(
          'setRetryRevision',
        )
      },
    )

    it(
      'does not calculate readiness from final determination in the UI',
      () => {
        expect(
          landingSource,
        ).not.toContain(
          'determinedReadiness',
        )

        expect(
          landingSource,
        ).not.toContain(
          'calculateReadinessFromDetermination',
        )
      },
    )
  },
)