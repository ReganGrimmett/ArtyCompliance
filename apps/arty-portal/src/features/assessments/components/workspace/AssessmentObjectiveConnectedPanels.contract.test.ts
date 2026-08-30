import __artyRawSource0 from './assessmentObjectiveHistoryPresentation.ts?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

import panelSource
  from './AssessmentObjectiveConnectedPanels.tsx?raw'

import canonicalSectionsSource
  from './AssessmentObjectiveCanonicalConnectedSections.tsx?raw'

const source =
  `${panelSource}
${canonicalSectionsSource}`

describe(
  'Assessment Objective connected panels',
  () => {
    it(
      'permission-gates connected actions',
      () => {
        for (
          const capability of [
            'canCreateFinding',
            'canCreatePoam',
            'canCreateTask',
            'canViewPoam',
            'canViewHistory',
          ]
        ) {
          expect(
            source,
          ).toContain(
            capability,
          )
        }

        expect(
          canonicalSectionsSource,
        ).toContain(
          'section.canView',
        )

        for (
          const connectedSection of [
            /nextConnected\s*\.\s*artifacts/,
            /nextConnected\s*\.\s*documentation/,
            /nextConnected\s*\.\s*findings/,
            /nextConnected\s*\.\s*tasks/,
          ]
        ) {
          expect(
            panelSource,
          ).toMatch(
            connectedSection,
          )
        }
      },
    )
    it(
      'creates canonical Finding POA&M and Task records',
      () => {
        expect(
          source,
        ).toContain(
          'createAssessmentObjectiveFinding',
        )

        expect(
          source,
        ).toContain(
          'createAssessmentObjectivePoamItem',
        )

        expect(
          source,
        ).toContain(
          'createAssessmentObjectiveTask',
        )

        expect(
          source,
        ).toContain(
          '+ Create Finding',
        )

        expect(
          source,
        ).toContain(
          '+ Create POA&M',
        )

        expect(
          source,
        ).toContain(
          '+ Create Task',
        )
      },
    )

    it(
      'uses the authoritative Discussion empty state',
      () => {
        expect(
          source,
        ).toContain(
          'No Further Discussion is provided for this Objective.',
        )

        expect(
          source,
        ).toMatch(/discussion\s*\?\.\s*emptyState/)
      },
    )

    it(
      'uses canonical connected counts',
      () => {
        expect(
          source,
        ).toMatch(/nextConnected\s*\.counts\s*\.artifactCount/)

        expect(
          source,
        ).toMatch(/nextConnected\s*\.counts\s*\.documentCount/)

        expect(
          source,
        ).toMatch(/nextConnected\s*\.counts\s*\.findingCount/)

        expect(
          source,
        ).toMatch(/nextConnected\s*\.counts\s*\.taskCount/)

        expect(
          source,
        ).toContain(
          'poamCount:',
        )
      },
    )

    it(
      'renders aggregate provenance in History',
      () => {
        const historyPresentationSource =
          __artyRawSource0

        for (
          const helper
          of [
            'objectiveHistoryActionLabel',
            'objectiveHistoryActorLabel',
            'objectiveHistoryOrganizationLabel',
            'objectiveHistoryChangeRows',
            'objectiveHistoryRawPayload',
          ]
        ) {
          expect(
            source,
          ).toContain(
            helper,
          )
        }

        expect(
          source,
        ).toContain(
          'Audit provenance',
        )

        expect(
          source,
        ).not.toContain(
          "Actor: {item.actorUserId ?? '—'}",
        )

        for (
          const field
          of [
            'actorUserId',
            'actorOrganizationId',
            'targetOrganizationId',
            'accessPath',
            'designation',
            'accessGrantId',
            'beforeJson',
            'afterJson',
            'detailJson',
          ]
        ) {
          expect(
            historyPresentationSource,
          ).toContain(
            field,
          )
        }
      },
    )
  },
)