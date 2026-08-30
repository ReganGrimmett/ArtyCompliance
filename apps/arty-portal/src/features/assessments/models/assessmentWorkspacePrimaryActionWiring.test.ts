import {
  describe,
  expect,
  it,
} from 'vitest'

import toolbarSource
  from '../components/workspace/AssessmentWorkspaceActionToolbar.tsx?raw'

import contextSource
  from '../components/workspace/AssessmentWorkspaceContext.tsx?raw'

import containerSource
  from '../components/workspace/AssessmentWorkspaceContainer.tsx?raw'

describe(
  'assessment workspace primary action wiring',
  () => {
    it(
      'wires Start Assessment to the canonical assessment mutation',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'startAssessment(',
        )

        expect(
          toolbarSource,
        ).toContain(
          '.canStartAssessment',
        )
      },
    )

    it(
      'wires Send to QA through the governed workflow transition',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'transitionAssessmentWorkflow(',
        )

        expect(
          toolbarSource,
        ).toContain(
          "'UnderReview'",
        )
      },
    )

    it(
      'opens governed Closure instead of finalizing from the header',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          "setSection(",
        )

        expect(
          toolbarSource,
        ).toContain(
          "'closure'",
        )

        expect(
          toolbarSource,
        ).not.toContain(
          'finalizeAssessment',
        )
      },
    )

    it(
      'uses the container section as the single workspace section state',
      () => {
        expect(
          contextSource,
        ).not.toContain(
          'useState(',
        )

        expect(
          containerSource,
        ).toContain(
          'section={section}',
        )
        expect(
          containerSource,
        ).toContain(
          'interactionState.section',
        )

        expect(
          containerSource,
        ).toMatch(
          /section=\{\s*section\s*\}/s,
        )

        expect(
          containerSource,
        ).toMatch(
          /focus=\{\s*recordFocus\s*\}/s,
        )

        expect(
          containerSource,
        ).toMatch(
          /openSection=\{\s*openSection\s*\}/s,
        )

        expect(
          containerSource,
        ).toMatch(
          /setSection=\{\s*changeSection\s*\}/s,
        )
      },
    )
  },
)