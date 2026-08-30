import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  AssessmentExecutionNode,
} from '../../../../services/api/assessmentExecution'

import {
  isRequirementPreparationComplete,
  requirementPreparationProgress,
  resolveRequirementStatus,
} from './assessmentRequirementsExperienceModel'

function node(
  overrides:
    Partial<
      AssessmentExecutionNode
    > = {},
): AssessmentExecutionNode {
  return {
    preparationStatuses: [],
    trendingDetermination:
      null,
    determination:
      null,
    evaluationState:
      'NotStarted',
    workflowState:
      'NotStarted',
    ...overrides,
  } as unknown as
    AssessmentExecutionNode
}

describe(
  'assessment requirement preparation projection',
  () => {
    it(
      'counts only Complete objectives as prepared',
      () => {
        expect(
          requirementPreparationProgress([
            node({
              preparationStatuses: [
                'Complete',
              ],
            }),
            node({
              preparationStatuses: [
                'NeedsDocumentation',
              ],
            }),
            node(),
            node(),
          ]),
        ).toBe(25)

        expect(
          requirementPreparationProgress([
            node({
              preparationStatuses: [
                'Complete',
              ],
            }),
            node({
              preparationStatuses: [
                'Complete',
              ],
            }),
            node(),
            node(),
          ]),
        ).toBe(50)
      },
    )

    it(
      'treats only canonical Complete as preparation complete',
      () => {
        expect(
          isRequirementPreparationComplete(
            node({
              preparationStatuses: [
                'Complete',
              ],
            }),
          ),
        ).toBe(true)

        expect(
          isRequirementPreparationComplete(
            node({
              preparationStatuses: [
                'NeedsArtifact',
              ],
            }),
          ),
        ).toBe(false)

        expect(
          isRequirementPreparationComplete(
            node({
              preparationStatuses: [
                'NotSet',
              ],
            }),
          ),
        ).toBe(false)
      },
    )

    it(
      'projects canonical Trending before legacy execution state',
      () => {
        expect(
          resolveRequirementStatus(
            node({
              trendingDetermination:
                'Met',
            }),
          ),
        ).toBe(
          'trending-met',
        )

        expect(
          resolveRequirementStatus(
            node({
              trendingDetermination:
                'NotMet',
            }),
          ),
        ).toBe(
          'trending-not-met',
        )

        expect(
          resolveRequirementStatus(
            node({
              trendingDetermination:
                'NotApplicable',
            }),
          ),
        ).toBe(
          'not-applicable',
        )
      },
    )

    it(
      'keeps formal determination authoritative over Trending',
      () => {
        expect(
          resolveRequirementStatus(
            node({
              determination:
                'NotMet',
              trendingDetermination:
                'Met',
            }),
          ),
        ).toBe(
          'not-met',
        )

        expect(
          resolveRequirementStatus(
            node({
              determination:
                'Met',
              trendingDetermination:
                'NotMet',
            }),
          ),
        ).toBe(
          'met',
        )
      },
    )

    it(
      'does not manufacture preparation progress from Trending',
      () => {
        expect(
          requirementPreparationProgress([
            node({
              trendingDetermination:
                'Met',
            }),
          ]),
        ).toBe(0)

        expect(
          requirementPreparationProgress([
            node({
              trendingDetermination:
                'NotMet',
            }),
          ]),
        ).toBe(0)
      },
    )
  },
)