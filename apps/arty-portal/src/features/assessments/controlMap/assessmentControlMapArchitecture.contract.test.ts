import {
  describe,
  expect,
  it,
} from 'vitest'

import modelSource
  from './assessmentControlMapModel.ts?raw'

import stateSource
  from './assessmentControlMapState.ts?raw'

describe(
  'Assessment Control Map architecture',
  () => {
    it(
      'binds projection identity to the current Assessment execution',
      () => {
        for (
          const marker
          of [
            'execution.assessmentId',
            'execution.frameworkId',
            'execution.frameworkVersionId',
            "frameworkSelectionMode:",
            "'assessment-pinned'",
          ]
        ) {
          expect(
            modelSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'never loads an arbitrary Framework from the Framework Library',
      () => {
        for (
          const forbidden
          of [
            "services/api/frameworks",
            'listFrameworks(',
            'getFramework(',
            'getFrameworkVersion(',
            'currentPublishedVersionId',
          ]
        ) {
          expect(
            modelSource,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )

    it(
      'reuses canonical Requirements hierarchy status and rollup logic',
      () => {
        for (
          const marker
          of [
            'buildAssessmentRequirementHierarchy',
            'getAssessmentRequirementRollup',
            'requirementPreparationProgress',
            'resolveRequirementStatus',
          ]
        ) {
          expect(
            modelSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'rejects cross-Assessment projection and Evidence Request data',
      () => {
        expect(
          modelSource,
        ).toContain(
          'execution.assessmentId !==',
        )

        expect(
          modelSource,
        ).toContain(
          'request.assessmentId !==',
        )

        expect(
          modelSource,
        ).toContain(
          'outside the current Assessment',
        )
      },
    )

    it(
      'keeps Orbital Half Bubble and Swimlane on one shared state contract',
      () => {
        for (
          const visualization
          of [
            "'orbital'",
            "'half-bubble'",
            "'swimlane'",
          ]
        ) {
          expect(
            stateSource,
          ).toContain(
            visualization,
          )
        }

        expect(
          stateSource,
        ).toContain(
          'switchAssessmentControlMapVisualization',
        )
      },
    )

    it(
      'keeps map filters zoom hover and focus as presentation state only',
      () => {
        for (
          const marker
          of [
            'focusedFamilyAssessmentNodeId',
            'focusedControlAssessmentNodeId',
            'hoveredControlAssessmentNodeId',
            'search:',
            'filters:',
            'zoomPercent:',
          ]
        ) {
          expect(
            stateSource,
          ).toContain(
            marker,
          )
        }

        expect(
          stateSource,
        ).not.toContain(
          'apiClient',
        )
      },
    )
  },
)