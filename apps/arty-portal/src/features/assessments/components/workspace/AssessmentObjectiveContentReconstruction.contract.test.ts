import {
  describe,
  expect,
  it,
} from 'vitest'

import objectiveSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import apiSource
  from '../../../../services/api/assessmentObjective.ts?raw'


describe(
  'Assessment Objective Content reconstruction',
  () => {
    it(
      'projects pinned Framework content through the active Objective API',
      () => {
        for (
          const marker
          of [
            'objectiveCode: string',
            'objectiveStatement: string | null',
            'controlCode: string | null',
            'controlStatement: string | null',
            'frameworkSource: string',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'renders the canonical Objective identity and actual Objective statement',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'workspace?.objectiveCode',
        )

        expect(
          objectiveSource,
        ).toContain(
          'workspace?.objectiveStatement',
        )

        expect(
          objectiveSource,
        ).not.toContain(
          '{node.title}',
        )
      },
    )

    it(
      'keeps Framework Content limited to active working metadata',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'Framework Content',
        )

        expect(
          objectiveSource,
        ).toContain(
          'label="Objective ID"',
        )

        expect(
          objectiveSource,
        ).toContain(
          'label="Control"',
        )

        expect(
          objectiveSource,
        ).toContain(
          'label="Framework Source"',
        )

        expect(
          objectiveSource,
        ).not.toContain(
          'label="Framework Version"',
        )
      },
    )

    it(
      'renders the pinned Control Statement as the prominent control context',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'CONTROL STATEMENT',
        )

        expect(
          objectiveSource,
        ).toContain(
          'workspace?.controlStatement',
        )
      },
    )

    it(
      'does not recreate obsolete Assessment Execution presentation',
      () => {
        for (
          const obsolete
          of [
            'Assessment Execution',
            'Workflow Status',
            'Evaluation State',
            'Assigned Assessor',
            'Objective Due Date',
          ]
        ) {
          expect(
            objectiveSource,
          ).not.toContain(
            obsolete,
          )
        }
      },
    )

    it(
      'uses explicit canonical NotSet instead of an empty Trending option',
      () => {
        expect(
          objectiveSource,
        ).not.toMatch(
          /<MenuItem\s+value="">/,
        )

        expect(
          objectiveSource,
        ).toContain(
          "'NotSet'",
        )
      },
    )
  },
)