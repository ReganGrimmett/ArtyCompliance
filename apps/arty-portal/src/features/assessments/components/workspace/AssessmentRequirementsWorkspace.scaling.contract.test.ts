import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource from './AssessmentRequirementsWorkspace.tsx?raw'
import stateSource from '../../requirements/models/assessmentRequirementWorkspaceState.ts?raw'


describe(
  'Assessment Requirements persistence and scaling contract',
  () => {
    it(
      'persists search filter saved-view sort and page-size state',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'assessmentRequirementWorkspaceStatePreferenceKey',
        )

        expect(
          workspaceSource,
        ).toContain(
          'serializeAssessmentRequirementWorkspaceState',
        )

        expect(
          workspaceSource,
        ).toContain(
          'initialWorkspaceState.searches',
        )

        expect(
          workspaceSource,
        ).toContain(
          'initialWorkspaceState.filters',
        )

        expect(
          workspaceSource,
        ).toContain(
          'initialWorkspaceState.savedViews',
        )

        expect(
          workspaceSource,
        ).toContain(
          'initialWorkspaceState.sorts',
        )

        expect(
          workspaceSource,
        ).toContain(
          'initialWorkspaceState.pageSizes',
        )
      },
    )

    it(
      'paginates filtered results without changing summary scope',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'paginateAssessmentRequirementItems',
        )

        expect(
          workspaceSource,
        ).toContain(
          'pagedItems',
        )

        expect(
          workspaceSource,
        ).toContain(
          '<RequirementSummaryStrip',
        )

        expect(
          workspaceSource,
        ).toMatch(
          /<RequirementSummaryStrip[\s\S]*?items=\{\s*visibleItems\s*\}/,
        )

        expect(
          workspaceSource,
        ).toContain(
          '<Pagination',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Items per page',
        )
      },
    )

    it(
      'validates persisted values before use',
      () => {
        expect(
          stateSource,
        ).toContain(
          'assessmentRequirementPageSizeOptions',
        )

        expect(
          stateSource,
        ).toContain(
          'loadAssessmentRequirementWorkspaceState',
        )

        expect(
          stateSource,
        ).toContain(
          'savedViewValues',
        )

        expect(
          stateSource,
        ).toContain(
          'sortValues',
        )

        expect(
          stateSource,
        ).toContain(
          'catch {',
        )
      },
    )
  },
)