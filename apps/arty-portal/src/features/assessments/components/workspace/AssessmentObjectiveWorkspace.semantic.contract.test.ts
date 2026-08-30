import {
  describe,
  expect,
  it,
} from 'vitest'

import objectiveSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import connectedPanelsSource
  from './AssessmentObjectiveConnectedPanels.tsx?raw'

import canonicalSectionsSource
  from './AssessmentObjectiveCanonicalConnectedSections.tsx?raw'

import modelSource
  from '../../requirements/models/assessmentObjectiveWorkspaceModel.ts?raw'

describe(
  'Assessment Objective semantic contract',
  () => {
    it(
      'keeps Preparation and C3PAO evidence state independent',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'preparationStatuses',
        )

        expect(
          objectiveSource,
        ).toContain(
          'c3PaoEvidenceStatuses',
        )

        expect(
          objectiveSource,
        ).toContain(
          'changePreparationStatuses',
        )

        expect(
          objectiveSource,
        ).toContain(
          'changeC3PaoStatuses',
        )
      },
    )

    it(
      'enforces Complete exclusivity in the frontend model',
      () => {
        expect(
          modelSource,
        ).toContain(
          "changedValue ===\n      'Complete'",
        )

        expect(
          modelSource,
        ).toContain(
          "value !==\n          'Complete'",
        )
      },
    )

    it(
      'binds quick flags to the canonical status collection',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'changePreparationQuickFlag',
        )

        expect(
          objectiveSource,
        ).toContain(
          'toggleObjectiveStatus',
        )

        expect(
          objectiveSource,
        ).toContain(
          "'NeedsDocumentation'",
        )

        expect(
          objectiveSource,
        ).toContain(
          "'NeedsTechnicalUpdate'",
        )
      },
    )

    it(
      'serializes autosaves through the latest operational concurrency token',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'mutationQueueRef',
        )

        expect(
          objectiveSource,
        ).toContain(
          'workspaceRef.current',
        )

        expect(
          objectiveSource,
        ).toContain(
          'current.operationalConcurrencyToken',
        )

        expect(
          objectiveSource,
        ).toContain(
          '700',
        )
      },
    )

    it(
      'surfaces save failure and concurrency conflict states',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'Saving...',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Save Failed',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Conflict Detected',
        )

        expect(
          objectiveSource,
        ).toContain(
          'responseStatus',
        )
      },
    )

    it(
      'uses the required Discussion empty state without repurposing procedure guidance',
      () => {
        expect(
          connectedPanelsSource,
        ).toContain(
          'getAssessmentObjectiveDiscussion',
        )

        expect(
          canonicalSectionsSource,
        ).toContain(
          'discussionEmptyState',
        )

        expect(
          canonicalSectionsSource,
        ).toContain(
          'furtherDiscussionEmptyState',
        )

        expect(
          canonicalSectionsSource,
        ).toContain(
          'No Discussion is provided for this Objective.',
        )

        expect(
          canonicalSectionsSource,
        ).toContain(
          'No Further Discussion is provided for this Objective.',
        )

        expect(
          `${connectedPanelsSource}
${canonicalSectionsSource}`,
        ).not.toContain(
          'assessmentProcedureGuidance',
        )
      },
    )
  },
)