import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  assessmentRequirementPageCount,
  assessmentRequirementPageRange,
  clampAssessmentRequirementPage,
  createDefaultAssessmentRequirementWorkspaceState,
  loadAssessmentRequirementWorkspaceState,
  paginateAssessmentRequirementItems,
  serializeAssessmentRequirementWorkspaceState,
} from './assessmentRequirementWorkspaceState'


describe(
  'assessmentRequirementWorkspaceState',
  () => {
    it(
      'creates deterministic defaults',
      () => {
        const state =
          createDefaultAssessmentRequirementWorkspaceState()

        expect(
          state.searches,
        ).toEqual({
          domains:
            '',
          controls:
            '',
          objectives:
            '',
        })

        expect(
          state.sorts.objectives,
        ).toBe(
          'framework',
        )

        expect(
          state.pageSizes,
        ).toEqual({
          domains:
            24,
          controls:
            24,
          objectives:
            36,
        })
      },
    )

    it(
      'round trips supported view state',
      () => {
        const source =
          createDefaultAssessmentRequirementWorkspaceState()

        source.searches.controls =
          'access control'

        source.sorts.objectives =
          'progress'

        source.savedViews.objectives =
          'evidence-gaps'

        source.pageSizes.objectives =
          48

        const restored =
          loadAssessmentRequirementWorkspaceState(
            serializeAssessmentRequirementWorkspaceState(
              source,
            ),
          )

        expect(
          restored.searches.controls,
        ).toBe(
          'access control',
        )

        expect(
          restored.sorts.objectives,
        ).toBe(
          'progress',
        )

        expect(
          restored.savedViews.objectives,
        ).toBe(
          'evidence-gaps',
        )

        expect(
          restored.pageSizes.objectives,
        ).toBe(
          48,
        )
      },
    )

    it(
      'restores composable filter state',
      () => {
        const source =
          createDefaultAssessmentRequirementWorkspaceState()

        source.filters.objectives = {
          ...source.filters.objectives,

          statuses: [
            'needs-evidence',
          ],

          needsEvidence:
            true,

          finalDeterminations: [
            'Met',
          ],

          findings:
            'has',

          tasks:
            'none',

          updatedWithinDays:
            30,
        }

        const restored =
          loadAssessmentRequirementWorkspaceState(
            serializeAssessmentRequirementWorkspaceState(
              source,
            ),
          )

        expect(
          restored.filters.objectives.statuses,
        ).toEqual([
          'needs-evidence',
        ])

        expect(
          restored.filters.objectives.needsEvidence,
        ).toBe(
          true,
        )

        expect(
          restored.filters.objectives.findings,
        ).toBe(
          'has',
        )

        expect(
          restored.filters.objectives.tasks,
        ).toBe(
          'none',
        )
      },
    )

    it(
      'fails closed to safe defaults for malformed persisted state',
      () => {
        const restored =
          loadAssessmentRequirementWorkspaceState(
            JSON.stringify({
              searches: {
                domains:
                  42,
              },

              savedViews: {
                objectives:
                  'unsupported-view',
              },

              sorts: {
                controls:
                  'unsupported-sort',
              },

              pageSizes: {
                objectives:
                  99999,
              },

              filters: {
                objectives: {
                  needsEvidence:
                    'yes',
                  updatedWithinDays:
                    -10,
                },
              },
            }),
          )

        expect(
          restored.searches.domains,
        ).toBe(
          '',
        )

        expect(
          restored.savedViews.objectives,
        ).toBe(
          'all',
        )

        expect(
          restored.sorts.controls,
        ).toBe(
          'framework',
        )

        expect(
          restored.pageSizes.objectives,
        ).toBe(
          36,
        )

        expect(
          restored.filters.objectives.needsEvidence,
        ).toBeNull()

        expect(
          restored.filters.objectives.updatedWithinDays,
        ).toBeNull()
      },
    )

    it(
      'clamps pages and calculates page count',
      () => {
        expect(
          assessmentRequirementPageCount(
            101,
            24,
          ),
        ).toBe(
          5,
        )

        expect(
          clampAssessmentRequirementPage(
            99,
            101,
            24,
          ),
        ).toBe(
          5,
        )

        expect(
          clampAssessmentRequirementPage(
            -2,
            101,
            24,
          ),
        ).toBe(
          1,
        )
      },
    )

    it(
      'paginates records and reports the visible range',
      () => {
        const items =
          Array.from(
            {
              length:
                50,
            },
            (
              _,
              index,
            ) =>
              index +
              1,
          )

        expect(
          paginateAssessmentRequirementItems(
            items,
            2,
            24,
          ),
        ).toEqual(
          Array.from(
            {
              length:
                24,
            },
            (
              _,
              index,
            ) =>
              index +
              25,
          ),
        )

        expect(
          assessmentRequirementPageRange(
            50,
            3,
            24,
          ),
        ).toEqual({
          start:
            49,
          end:
            50,
        })
      },
    )
  },
)