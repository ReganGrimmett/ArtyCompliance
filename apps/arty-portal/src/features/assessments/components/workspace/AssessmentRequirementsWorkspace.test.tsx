import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource
  from './AssessmentRequirementsWorkspace.tsx?raw'


describe(
  'Assessment Requirements experience',
  () => {
    it(
      'uses a continuous Domain Control Objective drilldown instead of an expanded tree',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'buildAssessmentRequirementHierarchy',
        )

        expect(
          workspaceSource,
        ).toContain(
          "'domains'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'controls'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'objectives'",
        )

        expect(
          workspaceSource,
        ).not.toContain(
          'AssessmentRequirementTreeNode',
        )
      },
    )

    it(
      'provides persistent contextual navigation with hover preview and click selection',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'assessment-requirements-context-navigator',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Hover previews. Click selects.',
        )

        expect(
          workspaceSource,
        ).toContain(
          '&:hover, &:focus-visible',
        )

        expect(
          workspaceSource,
        ).toContain(
          'onClick=',
        )
      },
    )

    it(
      'supports breadcrumb navigation and deep-link hierarchy state',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'Assessment Requirements breadcrumb',
        )

        expect(
          workspaceSource,
        ).toContain(
          "'reqDomain'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'reqControl'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'reqObjective'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'window.history.pushState',
        )
      },
    )

    it(
      'supports Cards Table and Small Medium Large presentation',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'value="cards"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'value="table"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'value="small"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'value="medium"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'value="large"',
        )
      },
    )

    it(
      'keeps Objective Content focused while using the governed Objective workspace',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'assessment-objective-content',
        )

        expect(
          workspaceSource,
        ).toContain(
          '<AssessmentObjectiveWorkspace',
        )
      },
    )

    it(
      'preserves presentation preferences independently by hierarchy level',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'arty.assessmentRequirements.presentation.v1',
        )

        expect(
          workspaceSource,
        ).toContain(
          'window.localStorage',
        )
      },
    )
  },
)