import {
  describe,
  expect,
  it,
} from 'vitest'

import objectiveSource from './AssessmentObjectiveWorkspace.tsx?raw'
import requirementsSource from './AssessmentRequirementsWorkspace.tsx?raw'


describe(
  'Assessment Objective hierarchy navigation contract',
  () => {
    it(
      'projects Domain Control and sibling Objective hierarchy context into the governed Objective surface',
      () => {
        expect(
          requirementsSource,
        ).toContain(
          'controlByObjectiveId',
        )

        expect(
          requirementsSource,
        ).toContain(
          'domainByControlId',
        )

        expect(
          requirementsSource,
        ).toContain(
          'siblingObjectives={',
        )

        expect(
          requirementsSource,
        ).toContain(
          'onSelectObjective={',
        )

        expect(
          objectiveSource,
        ).toContain(
          'previousSibling',
        )

        expect(
          objectiveSource,
        ).toContain(
          'nextSibling',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Objective {siblingPosition}',
        )
      },
    )

    it(
      'uses configured assessor names and accurate workflow terminology while preserving hierarchy navigation',
      () => {
        expect(
          requirementsSource,
        ).toContain(
          'getAssessmentConfiguration',
        )

        expect(
          requirementsSource,
        ).toContain(
          'assessorLabelsByUserId',
        )

        expect(
          requirementsSource,
        ).toContain(
          'assessor.displayName',
        )

        expect(
          requirementsSource,
        ).toContain(
          'Workflow State',
        )

        expect(
          requirementsSource,
        ).not.toContain(
          'Framework State',
        )

        expect(
          requirementsSource,
        ).toContain(
          'RequirementContextNavigator',
        )

        expect(
          requirementsSource,
        ).toContain(
          'Hover previews. Click selects.',
        )
      },
    )
  },
)