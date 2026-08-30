import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  assessmentObjectiveWorkspaceTabs,
  normalizeObjectiveStatusSelection,
  objectiveFinalLabel,
  objectiveStatusSummary,
  objectiveTrendingLabel,
  toggleObjectiveStatus,
} from './assessmentObjectiveWorkspaceModel'

describe(
  'Assessment Objective workspace model',
  () => {
    it(
      'preserves the exact nine-tab order',
      () => {
        expect(
          assessmentObjectiveWorkspaceTabs.map(
            tab =>
              tab.label,
          ),
        ).toEqual([
          'Objective Content',
          'C3PAO Status',
          'Artifacts',
          'Documentation',
          'Discussion',
          'Notes',
          'Findings / POA&M',
          'Tasks',
          'History',
        ])
      },
    )

    it(
      'makes Complete mutually exclusive',
      () => {
        expect(
          normalizeObjectiveStatusSelection(
            [
              'NeedsDocumentation',
              'NeedsArtifact',
              'Complete',
            ],
            'Complete',
          ),
        ).toEqual([
          'Complete',
        ])

        expect(
          normalizeObjectiveStatusSelection(
            [
              'Complete',
              'NeedsDocumentation',
            ],
            'NeedsDocumentation',
          ),
        ).toEqual([
          'NeedsDocumentation',
        ])
      },
    )

    it(
      'keeps quick flags bound to the same status collection',
      () => {
        const complete =
          toggleObjectiveStatus(
            [
              'Complete',
            ],
            'NeedsTechnicalUpdate',
            true,
          )

        expect(
          complete,
        ).toEqual([
          'NeedsTechnicalUpdate',
        ])

        expect(
          toggleObjectiveStatus(
            complete,
            'NeedsTechnicalUpdate',
            false,
          ),
        ).toEqual(['NotSet'])
      },
    )

    it(
      'uses canonical display vocabulary',
      () => {
        expect(
          objectiveStatusSummary([
            'NeedsDocumentation',
            'NeedsArtifact',
          ]),
        ).toBe(
          'Needs Documentation + Needs Artifact',
        )

        expect(
          objectiveTrendingLabel(
            'Met',
          ),
        ).toBe(
          'Met',
        )

        expect(
          objectiveFinalLabel(
            'NotSet',
          ),
        ).toBe(
          'Not Set',
        )
      },
    )
  },
)