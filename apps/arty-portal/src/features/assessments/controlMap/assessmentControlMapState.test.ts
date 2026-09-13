import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  createAssessmentControlMapPresentationState,
  focusAssessmentControlMapFamily,
  normalizeAssessmentControlMapZoom,
  resetAssessmentControlMapView,
  switchAssessmentControlMapVisualization,
} from './assessmentControlMapState'

describe(
  'Assessment Control Map shared presentation state',
  () => {
    it(
      'defaults to the Orbital Domain overview with Trending visualization',
      () => {
        const state =
          createAssessmentControlMapPresentationState(
            null,
          )

        expect(
          state,
        ).toMatchObject({
          visualization:
            'orbital',
          level:
            'families',
          displayMode:
            'trending',
          zoomPercent:
            100,
        })
      },
    )

    it(
      'retains current Control context without automatically opening a Domain',
      () => {
        const state =
          createAssessmentControlMapPresentationState({
            assessmentFrameworkNodeId:
              'objective-a',
            familyAssessmentNodeId:
              'family-ac',
            controlAssessmentNodeId:
              'control-311',
            objectiveAssessmentNodeId:
              'objective-a',
          })

        expect(
          state,
        ).toMatchObject({
          level: 'families',
          focusedFamilyAssessmentNodeId:
            null,
          focusedControlAssessmentNodeId:
            'control-311',
          hoveredControlAssessmentNodeId:
            'control-311',
        })
      },
    )
    it(
      'switches visualization without losing analytical state',
      () => {
        const state = {
          ...createAssessmentControlMapPresentationState(
            null,
          ),
          search:
            '3.1.1',
          displayMode:
            'both' as const,
          focusedFamilyAssessmentNodeId:
            'family-ac',
          filters: {
            ...createAssessmentControlMapPresentationState(
              null,
            ).filters,
            assessmentMethods: [
              'Interview',
            ],
          },
        }

        const next =
          switchAssessmentControlMapVisualization(
            state,
            'swimlane',
          )

        expect(
          next,
        ).toMatchObject({
          visualization:
            'swimlane',
          search:
            '3.1.1',
          displayMode:
            'both',
          focusedFamilyAssessmentNodeId:
            'family-ac',
        })

        expect(
          next.filters
            .assessmentMethods,
        ).toEqual([
          'Interview',
        ])
      },
    )

    it(
      'supports all three approved visualization types',
      () => {
        let state =
          createAssessmentControlMapPresentationState(
            null,
          )

        for (
          const visualization
          of [
            'orbital',
            'half-bubble',
            'swimlane',
          ] as const
        ) {
          state =
            switchAssessmentControlMapVisualization(
              state,
              visualization,
            )

          expect(
            state.visualization,
          ).toBe(
            visualization,
          )
        }
      },
    )

    it(
      'resets structural focus without destroying search filters or display mode',
      () => {
        const base = {
          ...createAssessmentControlMapPresentationState(
            null,
          ),
          search:
            'remote access',
          displayMode:
            'evidence' as const,
          zoomPercent:
            140,
          filters: {
            ...createAssessmentControlMapPresentationState(
              null,
            ).filters,
            findings:
              'has' as const,
          },
        }

        const focused =
          focusAssessmentControlMapFamily(
            base,
            'family-ac',
          )

        const reset =
          resetAssessmentControlMapView(
            focused,
          )

        expect(
          reset,
        ).toMatchObject({
          level:
            'families',
          focusedFamilyAssessmentNodeId:
            null,
          focusedControlAssessmentNodeId:
            null,
          hoveredControlAssessmentNodeId:
            null,
          zoomPercent:
            100,
          search:
            'remote access',
          displayMode:
            'evidence',
        })

        expect(
          reset.filters.findings,
        ).toBe(
          'has',
        )
      },
    )

    it(
      'bounds map-only zoom without changing Assessment state',
      () => {
        expect(
          normalizeAssessmentControlMapZoom(
            20,
          ),
        ).toBe(
          60,
        )

        expect(
          normalizeAssessmentControlMapZoom(
            300,
          ),
        ).toBe(
          160,
        )

        expect(
          normalizeAssessmentControlMapZoom(
            Number.NaN,
          ),
        ).toBe(
          100,
        )
      },
    )
  },
)
