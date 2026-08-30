import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  normalizeObjectiveStatusSelection,
  objectiveStatusOptions,
  objectiveStatusSummary,
  objectiveTrendingLabel,
  objectiveTrendingOptions,
  toggleObjectiveStatus,
} from './assessmentObjectiveWorkspaceModel'


describe(
  'Assessment Objective canonical NotSet state',
  () => {
    it(
      'exposes the exact Preparation and C3PAO status vocabulary',
      () => {
        expect(
          objectiveStatusOptions,
        ).toEqual([
          {
            value: 'NotSet',
            label: 'Not Set',
          },
          {
            value: 'Complete',
            label: 'Complete',
          },
          {
            value: 'NeedsDocumentation',
            label: 'Needs Documentation',
          },
          {
            value: 'NeedsTechnicalUpdate',
            label: 'Needs Technical Update',
          },
          {
            value: 'NeedsArtifact',
            label: 'Needs Artifact',
          },
          {
            value: 'NeedMoreInformation',
            label: 'Need More Information',
          },
        ])
      },
    )

    it(
      'exposes the exact Trending vocabulary',
      () => {
        expect(
          objectiveTrendingOptions,
        ).toEqual([
          {
            value: 'NotSet',
            label: 'Not Set',
          },
          {
            value: 'Met',
            label: 'Met',
          },
          {
            value: 'NotMet',
            label: 'Not Met',
          },
          {
            value: 'NotApplicable',
            label: 'Not Applicable',
          },
        ])
      },
    )

    it(
      'normalizes an empty status selection to NotSet',
      () => {
        expect(
          normalizeObjectiveStatusSelection(
            [],
          ),
        ).toEqual([
          'NotSet',
        ])

        expect(
          objectiveStatusSummary(
            [],
          ),
        ).toBe(
          'Not Set',
        )

        expect(
          objectiveTrendingLabel(
            'NotSet',
          ),
        ).toBe(
          'Not Set',
        )
      },
    )

    it(
      'keeps NotSet mutually exclusive',
      () => {
        expect(
          normalizeObjectiveStatusSelection(
            [
              'NotSet',
              'NeedsArtifact',
            ],
            'NeedsArtifact',
          ),
        ).toEqual([
          'NeedsArtifact',
        ])

        expect(
          normalizeObjectiveStatusSelection(
            [
              'NeedsArtifact',
              'NotSet',
            ],
            'NotSet',
          ),
        ).toEqual([
          'NotSet',
        ])
      },
    )

    it(
      'keeps Complete mutually exclusive',
      () => {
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

        expect(
          normalizeObjectiveStatusSelection(
            [
              'NeedsDocumentation',
              'Complete',
            ],
            'Complete',
          ),
        ).toEqual([
          'Complete',
        ])
      },
    )

    it(
      'supports multiple outstanding preparation states',
      () => {
        expect(
          normalizeObjectiveStatusSelection(
            [
              'NeedsDocumentation',
              'NeedsArtifact',
            ],
            'NeedsArtifact',
          ),
        ).toEqual([
          'NeedsDocumentation',
          'NeedsArtifact',
        ])
      },
    )

    it(
      'returns to NotSet after the final explicit status is removed',
      () => {
        expect(
          toggleObjectiveStatus(
            [
              'NeedsTechnicalUpdate',
            ],
            'NeedsTechnicalUpdate',
            false,
          ),
        ).toEqual([
          'NotSet',
        ])
      },
    )
  },
)