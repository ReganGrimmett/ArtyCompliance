import {
  describe,
  expect,
  it,
} from 'vitest'

import objectiveSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import requirementsSource
  from './AssessmentRequirementsWorkspace.tsx?raw'

import routerSource
  from './AssessmentWorkspaceContentRouter.tsx?raw'

import executionApiSource
  from '../../../../services/api/assessmentExecution.ts?raw'

import filterModelSource
  from '../../requirements/models/assessmentRequirementFiltersModel.ts?raw'


describe(
  'governed Assessment Objective workspace contract',
  () => {
    it(
      'exposes the complete seven-tab Objective work surface',
      () => {
        for (
          const tab
          of [
            '"content"',
            '"evidence"',
            '"documentation"',
            '"notes"',
            '"findings"',
            '"tasks"',
            '"history"',
          ]
        ) {
          expect(
            filterModelSource,
          ).toContain(
            tab,
          )
        }

        expect(
          objectiveSource,
        ).toContain(
          'assessmentObjectiveContentTabs',
        )
      },
    )


    it(
      'uses governed Objective execution APIs rather than placeholder panels',
      () => {
        for (
          const api
          of [
            'getAssessmentObjectiveWorkspace',
            'updateAssessmentObjectiveWorkspace',
            'getAssessmentObjectiveAssessorNotes',
            'updateAssessmentObjectiveAssessorNotes',
            'getAssessmentObjectiveProviderInternalNotes',
            'updateAssessmentObjectiveProviderInternalNotes',
            'getAssessmentExecutionNodeHistory',
          ]
        ) {
          expect(
            objectiveSource,
          ).toContain(
            api,
          )
        }

        for (
          const placeholder
          of [
            'AssessmentObjectiveEvaluationPanel',
            'AssessmentRequirementEvidencePanel',
            'AssessmentRequirementDocumentationPanel',
            'AssessmentRequirementFindingsPanel',
            'AssessmentRequirementActivityPanel',
            'AssessmentArtifactRelationshipPanel',
            'AssessmentRequirementDetailPanel',
          ]
        ) {
          expect(
            objectiveSource,
          ).not.toContain(
            placeholder,
          )
        }
      },
    )


    it(
      'fails closed for assessor and Provider-private note surfaces',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'isAxiosError',
        )

        expect(
          objectiveSource,
        ).toContain(
          'status === 403',
        )

        expect(
          objectiveSource,
        ).toContain(
          'status === 404',
        )

        expect(
          objectiveSource,
        ).toContain(
          'assessorNotesAvailable ===',
        )

        expect(
          objectiveSource,
        ).toContain(
          'providerNotesAvailable ===',
        )

        expect(
          objectiveSource,
        ).toContain(
          'Provider Internal Notes',
        )
      },
    )


    it(
      'preserves canonical domain handoffs instead of creating duplicate records',
      () => {
        for (
          const section
          of [
            "'evidence'",
            "'documents'",
            "'findings'",
            "'tasks'",
          ]
        ) {
          expect(
            objectiveSource,
          ).toContain(
            `setSection(
                  ${section}`,
          )
        }

        expect(
          objectiveSource,
        ).not.toContain(
          'ArtifactDefinition',
        )

        expect(
          objectiveSource,
        ).not.toContain(
          'Artimation',
        )
      },
    )


    it(
      'uses optimistic concurrency and keeps final determination governed separately',
      () => {
        expect(
          objectiveSource,
        ).toContain(
          'expectedAssessmentConcurrencyToken',
        )

        expect(
          objectiveSource,
        ).toContain(
          'expectedExecutionConcurrencyToken',
        )

        expect(
          objectiveSource,
        ).toContain(
          'expectedProviderNoteConcurrencyToken',
        )

        expect(
          objectiveSource,
        ).toContain(
          "responseStatus(",
        )

        expect(
          objectiveSource,
        ).toMatch(
          /responseStatus\([\s\S]*?\)\s*===\s*409/,
        )

        expect(
          objectiveSource,
        ).not.toContain(
          'updateAssessmentDetermination',
        )
      },
    )


    it(
      'passes locked Organization and Assessment context without altering the hierarchy contract',
      () => {
        expect(
          requirementsSource,
        ).toContain(
          "AssessmentObjectiveWorkspace",
        )

        expect(
          requirementsSource,
        ).toContain(
          "organizationId={",
        )

        expect(
          requirementsSource,
        ).toContain(
          "assessmentId={",
        )

        expect(
          routerSource,
        ).toContain(
          'organizationId={organizationId}',
        )

        expect(
          routerSource,
        ).toContain(
          'assessmentId={assessmentId}',
        )

        expect(
          executionApiSource,
        ).toContain(
          '/nodes/${assessmentNodeId}/history',
        )
      },
    )
  },
)