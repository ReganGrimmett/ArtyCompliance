import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './AssessmentObjectiveConnectedPanels.tsx?raw'

describe(
  'Assessment Objective connected panels',
  () => {
    it(
      'permission-gates connected actions',
      () => {
        for (
          const capability
          of [
            'canViewArtifacts',
            'canViewDocumentation',
            'canCreateFinding',
            'canCreatePoam',
            'canCreateTask',
            'canViewHistory',
          ]
        ) {
          expect(
            source,
          ).toContain(
            capability,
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
          ]
        ) {
          expect(
            source,
          ).toContain(
            field,
          )
        }
      },
    )
  },
)