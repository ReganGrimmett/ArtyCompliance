import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import apiSource
  from '../../../../services/api/assessmentObjective.ts?raw'

describe(
  'Assessment Objective Narrative edit lease',
  () => {
    it(
      'uses one canonical Objective Narrative lease per Objective',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "'AssessmentObjectiveNarrative'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'node.assessmentFrameworkNodeId',
        )

        expect(
          workspaceSource,
        ).toContain(
          'useGovernedRichTextEditLease',
        )
      },
    )

    it(
      'leases only the three governed narrative mutation contracts',
      () => {
        expect(
          apiSource.match(
            /ObjectiveNarrativeEditLeaseRequest/g,
          )?.length,
        ).toBe(
          4,
        )

        for (
          const typeName
          of [
            'UpdateAssessmentObjectiveImplementationStatementRequest',
            'UpdateAssessmentObjectiveSummaryNotesRequest',
            'UpdateAssessmentObjectiveC3PaoAssessmentNotesRequest',
          ]
        ) {
          const index =
            apiSource.indexOf(
              typeName,
            )

          expect(
            index,
          ).toBeGreaterThan(
            -1,
          )

          expect(
            apiSource.slice(
              index,
              index + 240,
            ),
          ).toContain(
            'ObjectiveNarrativeEditLeaseRequest',
          )
        }
      },
    )

    it(
      'submits lease credentials on all three narrative autosaves',
      () => {
        expect(
          workspaceSource.match(
            /editLeaseToken:\s*narrativeLeaseToken/g,
          ),
        ).toHaveLength(
          3,
        )

        expect(
          workspaceSource.match(
            /editLeaseClientInstanceId:\s*narrativeLeaseClientInstanceId/g,
          ),
        ).toHaveLength(
          3,
        )
      },
    )

    it(
      'retains the existing serialized Objective mutation queue',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'mutationQueueRef.current =',
        )

        expect(
          workspaceSource,
        ).toContain(
          'mutationQueueRef.current.then(',
        )

        expect(
          workspaceSource,
        ).toContain(
          'pendingMutationsRef.current',
        )
      },
    )

    it(
      'blocks server autosave without an owned online lease',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          '!narrativeLeaseCanEdit',
        )

        expect(
          workspaceSource,
        ).toContain(
          "narrativeLeaseState ===\n          'offline'",
        )

        expect(
          workspaceSource,
        ).toContain(
          '!narrativeLeaseToken',
        )
      },
    )

    it(
      'forces all governed Objective Narrative editors view only without the lease',
      () => {
        expect(
          workspaceSource.match(
            /!narrativeLeaseCanEdit/g,
          )?.length,
        ).toBeGreaterThanOrEqual(
          7,
        )

        expect(
          workspaceSource,
        ).toContain(
          'label="Implementation Statement"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'label="Summary Notes"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'label="C3PAO Assessment Notes"',
        )
      },
    )

    it(
      'exposes held expired offline and error recovery UX',
      () => {
        for (
          const marker
          of [
            "'held'",
            "'expired'",
            "'offline'",
            "'error'",
            'Retry Lease',
            'Reacquire',
          ]
        ) {
          expect(
            workspaceSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'does not put provider-private notes under the shared narrative lease',
      () => {
        const providerIndex =
          workspaceSource.indexOf(
            'updateAssessmentObjectiveProviderInternalNotes(',
          )

        expect(
          providerIndex,
        ).toBeGreaterThan(
          -1,
        )

        const providerRegion =
          workspaceSource.slice(
            providerIndex,
            providerIndex + 900,
          )

        expect(
          providerRegion,
        ).not.toContain(
          'editLeaseToken:',
        )

        expect(
          providerRegion,
        ).not.toContain(
          'editLeaseClientInstanceId:',
        )
      },
    )
  },
)
