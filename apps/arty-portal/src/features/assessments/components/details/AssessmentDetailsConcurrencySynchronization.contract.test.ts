import {
  describe,
  expect,
  it,
} from 'vitest'

import panelSource
  from './AssessmentMetadataPanel.tsx?raw'

describe(
  'Assessment Details concurrency synchronization',
  () => {
    it(
      'uses the concurrency token from the Assessment version being edited',
      () => {
        expect(
          panelSource,
        ).toMatch(
          /createAssessmentUpdateRequest\(\s*assessment\s*,/,
        )
      },
    )

    it(
      'does not silently rebase local changes onto a newer Assessment version',
      () => {
        expect(
          panelSource,
        ).not.toContain(
          'getAssessment',
        )

        expect(
          panelSource,
        ).not.toMatch(
          /createAssessmentUpdateRequest\(\s*current\s*,/,
        )
      },
    )

    it(
      'does not reset unsaved edits from projection invalidation',
      () => {
        expect(
          panelSource,
        ).not.toContain(
          'subscribeAssessmentProjectionChanged',
        )
      },
    )
  },
)