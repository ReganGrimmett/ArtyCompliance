import {
  describe,
  expect,
  it,
} from 'vitest'

import objectiveSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import requirementsSource
  from './AssessmentRequirementsWorkspace.tsx?raw'

describe(
  'Assessment Objective navigation contract',
  () => {
    it(
      'preserves sibling Objective navigation',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'Previous Objective',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Next Objective',
        )

        expect(
          objectiveSource,
        ).toContain(
          'onSelectObjective',
        )
      },
    )

    it(
      'uses accessible scrolling tabs at constrained widths',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'variant="scrollable"',
        )

        expect(
          objectiveSource,
        ).toContain(
          'scrollButtons="auto"',
        )

        expect(
          objectiveSource,
        ).toContain(
          'allowScrollButtonsMobile',
        )
      },
    )

    it(
      'passes the authoritative framework source from Assessment execution',
      () => {
        expect(
          requirementsSource,
        ).toContain(
          'frameworkSource',
        )

        expect(
          requirementsSource,
        ).toContain(
          'execution.framework',
        )
      },
    )
  },
)