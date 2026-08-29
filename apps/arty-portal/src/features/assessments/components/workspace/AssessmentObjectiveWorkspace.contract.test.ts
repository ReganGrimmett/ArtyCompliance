import {
  describe,
  expect,
  it,
} from 'vitest'

import objectiveSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import modelSource
  from '../../requirements/models/assessmentObjectiveWorkspaceModel.ts?raw'

import apiSource
  from '../../../../services/api/assessmentObjective.ts?raw'

describe(
  'Assessment Objective redesign contract',
  () => {
    it(
      'uses the canonical nine-tab workspace',
      () => {
        for (
          const label
          of [
            'Objective Content',
            'C3PAO Status',
            'Artifacts',
            'Documentation',
            'Discussion',
            'Notes',
            'Findings / POA&M',
            'Tasks',
            'History',
          ]
        ) {
          expect(
            modelSource,
          ).toContain(
            label,
          )
        }
      },
    )

    it(
      'removes obsolete Objective execution concepts',
      () => {
        for (
          const forbidden
          of [
            'Assessment Execution',
            'Workflow Status',
            'Evaluation State',
            'Assessment Methods',
            'Assigned Assessor',
            'Due Date',
            'Framework Version',
            'Trending Met',
            'Trending Not Met',
            'getAssessmentObjectiveWorkspace',
            'updateAssessmentObjectiveWorkspace',
            'getAssessmentObjectiveAssessorNotes',
            'updateAssessmentObjectiveAssessorNotes',
          ]
        ) {
          expect(
            objectiveSource,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )

    it(
      'renders the canonical preparation surface',
      () => {
        for (
          const required
          of [
            'CONTROL STATEMENT',
            'Preparation Status',
            'Quick Flags',
            'Needs Documentation',
            'Needs Technical Update',
            'Trending Determination',
            'Implementation Statement',
            'Summary Notes',
          ]
        ) {
          expect(
            objectiveSource,
          ).toContain(
            required,
          )
        }
      },
    )

    it(
      'renders the independent formal C3PAO surface',
      () => {
        for (
          const required
          of [
            'C3PAO STATUS',
            'Evidence Status',
            'Final Determination',
            'C3PAO Assessment Notes',
          ]
        ) {
          expect(
            objectiveSource,
          ).toContain(
            required,
          )
        }
      },
    )

    it(
      'calls only canonical operational Objective writes',
      () => {
        for (
          const api
          of [
            'getAssessmentObjectiveOperationalWorkspace',
            'updateAssessmentObjectivePreparationStatuses',
            'updateAssessmentObjectiveTrending',
            'updateAssessmentObjectiveImplementationStatement',
            'updateAssessmentObjectiveSummaryNotes',
            'updateAssessmentObjectiveC3PaoEvidenceStatuses',
            'updateAssessmentObjectiveFinalDetermination',
            'updateAssessmentObjectiveC3PaoAssessmentNotes',
          ]
        ) {
          expect(
            objectiveSource,
          ).toContain(
            api,
          )

          expect(
            apiSource,
          ).toContain(
            api,
          )
        }
      },
    )

    it(
      'preserves Provider Internal Notes without restoring assessor notes',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'Provider Internal Notes',
        )

        expect(
          objectiveSource,
        ).toContain(
          'getAssessmentObjectiveProviderInternalNotes',
        )

        expect(
          objectiveSource,
        ).not.toContain(
          'Assessor Notes',
        )
      },
    )
  },
)