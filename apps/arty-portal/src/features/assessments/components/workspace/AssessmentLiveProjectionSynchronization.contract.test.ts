import {
  describe,
  expect,
  it,
} from 'vitest'

import containerSource
  from './AssessmentWorkspaceContainer.tsx?raw'

import objectiveSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import overviewSource
  from './AssessmentWorkspaceOverview.tsx?raw'

import landingSource
  from '../AssessmentLandingExperience.tsx?raw'

import invalidationSource
  from '../../models/assessmentProjectionInvalidation.ts?raw'

describe(
  'Assessment live projection synchronization',
  () => {
    it(
      'refreshes both workspace and execution projections',
      () => {
        expect(
          containerSource,
        ).toContain(
          'getAssessmentExecution',
        )

        expect(
          containerSource,
        ).toContain(
          'liveExecution',
        )

        expect(
          containerSource,
        ).toContain(
          'workspaceRevision',
        )

        expect(
          containerSource,
        ).toContain(
          'execution={liveExecution}',
        )

        expect(
          containerSource,
        ).not.toMatch(
          /useEffect\([\s\S]*?setLiveExecution\(\s*execution,\s*\)[\s\S]*?\[\s*execution,\s*\]/,
        )
      },
    )

    it(
      'publishes invalidation after Objective mutation',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'publishAssessmentProjectionChanged',
        )

        expect(
          objectiveSource,
        ).toContain(
          'void refreshWorkspace()',
        )

        expect(
          objectiveSource,
        ).toContain(
          'organizationId',
        )

        expect(
          objectiveSource,
        ).toContain(
          'assessmentId',
        )
      },
    )

    it(
      'refreshes Assessment landing without a page reload',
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
      'uses one application projection invalidation channel',
      () => {
        expect(
          invalidationSource,
        ).toContain(
          'arty:assessment-projection-changed',
        )

        expect(
          invalidationSource,
        ).toContain(
          'publishAssessmentProjectionChanged',
        )

        expect(
          invalidationSource,
        ).toContain(
          'subscribeAssessmentProjectionChanged',
        )
      },
    )

    it(
      'labels Assessment Home Requirements as preparation completion',
      () => {
        expect(
          overviewSource,
        ).toContain(
          'Prepared assessment objectives',
        )

        expect(
          overviewSource,
        ).toContain(
          'workspace.requirements.completedObjectives',
        )

        expect(
          overviewSource,
        ).toContain(
          'workspace.requirements.totalObjectives',
        )

        expect(
          overviewSource,
        ).not.toContain(
          'Determined assessable objectives',
        )
      },
    )
  },
)