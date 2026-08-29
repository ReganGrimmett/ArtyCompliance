import {
  describe,
  expect,
  it,
} from 'vitest'

import objectiveSource from './AssessmentObjectiveWorkspace.tsx?raw'
import requirementsSource from './AssessmentRequirementsWorkspace.tsx?raw'
import executionApiSource from '../../../../services/api/assessmentExecution.ts?raw'


describe(
  'Assessment Objective canonical semantic closure',
  () => {
    it(
      'derives final determination filters from execution data instead of hardcoding framework vocabulary',
      () => {
        expect(
          requirementsSource,
        ).toContain(
          'const finalDeterminationValues =',
        )

        expect(
          requirementsSource,
        ).toContain(
          'item.finalDetermination',
        )

        expect(
          requirementsSource,
        ).toContain(
          'finalDeterminationValues.map(',
        )

        expect(
          requirementsSource,
        ).not.toMatch(
          /\[\s*'Met',\s*'NotMet',\s*'NotApplicable',/,
        )
      },
    )

    it(
      'keeps final determination governed by the separate Determine workflow',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'read-only here; governed by the Assessment determination workflow',
        )

        expect(
          objectiveSource,
        ).not.toContain(
          'updateAssessmentDetermination',
        )

        expect(
          executionApiSource,
        ).toContain(
          'updateAssessmentDetermination',
        )

        expect(
          executionApiSource,
        ).toContain(
          '/determination',
        )
      },
    )

    it(
      'uses a structured free-form method editor without inventing a method catalog',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          '<Autocomplete',
        )

        expect(
          objectiveSource,
        ).toContain(
          'multiple',
        )

        expect(
          objectiveSource,
        ).toContain(
          'freeSolo',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Up to 12 methods',
        )

        expect(
          objectiveSource,
        ).not.toContain(
          'Enter configured method names separated by commas',
        )
      },
    )

    it(
      'keeps unsupported relationship mutation in canonical workspaces and uses accurate linked-work terminology',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'Open Assessment Evidence',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Open Assessment Documents',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Open Assessment Findings',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Open Assessment Tasks',
        )

        expect(
          requirementsSource,
        ).toContain(
          'Has Linked Work',
        )

        expect(
          requirementsSource,
        ).toContain(
          'No Linked Work',
        )

        expect(
          requirementsSource,
        ).not.toContain(
          'label="Has Tasks"',
        )

        expect(
          requirementsSource,
        ).not.toContain(
          'label="No Tasks"',
        )
      },
    )
  },
)