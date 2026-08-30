import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource
  from '../../../../services/api/assessmentObjectiveConnected.ts?raw'

import panelSource
  from './AssessmentObjectiveConnectedPanels.tsx?raw'

import sectionsSource
  from './AssessmentObjectiveCanonicalConnectedSections.tsx?raw'

describe(
  'Assessment Objective canonical contextual tabs',
  () => {
    it(
      'projects canonical Artifact lifecycle and version metadata',
      () => {
        for (
          const token of [
            'versionNumber',
            'status',
            'source',
            'createdBy',
            'collectionDateUtc',
            'updatedAtUtc',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            token,
          )
        }

        expect(
          sectionsSource,
        ).toContain(
          'Open in Artifacts',
        )
      },
    )

    it(
      'projects governed Document metadata without creating a second repository',
      () => {
        for (
          const token of [
            'documentType',
            'ownerOrganizationId',
            'versionNumber',
            'pageEnd',
            'sectionAnchor',
            'bindingMode',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            token,
          )
        }

        expect(
          sectionsSource,
        ).toContain(
          'No Objective-local Document copy is created.',
        )

        expect(
          sectionsSource,
        ).toContain(
          'Open Document',
        )
      },
    )

    it(
      'keeps Discussion and Further Discussion distinct',
      () => {
        expect(
          apiSource,
        ).toContain(
          'discussionEmptyState',
        )

        expect(
          apiSource,
        ).toContain(
          'furtherDiscussionEmptyState',
        )

        expect(
          sectionsSource,
        ).toContain(
          'No Discussion is provided for this Objective.',
        )

        expect(
          sectionsSource,
        ).toContain(
          'No Further Discussion is provided for this Objective.',
        )
      },
    )

    it(
      'keeps Findings and POAM on canonical connected records',
      () => {
        expect(
          panelSource,
        ).toContain(
          'createAssessmentObjectiveFinding',
        )

        expect(
          panelSource,
        ).toContain(
          'createAssessmentObjectivePoamItem',
        )

        expect(
          sectionsSource,
        ).toContain(
          '+ Create Finding',
        )

        expect(
          sectionsSource,
        ).toContain(
          '+ Create POA&M',
        )

        expect(
          sectionsSource,
        ).toContain(
          'Open in Findings / POA&M',
        )
      },
    )

    it(
      'shows canonical Finding lifecycle context',
      () => {
        for (
          const token of [
            'findingTypeKey',
            'severityKey',
            'lifecycleState',
            'updatedAtUtc',
            'resolvedAtUtc',
            'closedAtUtc',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'shows canonical POAM remediation lifecycle context',
      () => {
        expect(
          apiSource,
        ).toContain(
          'actualCompletionDateUtc',
        )

        expect(
          apiSource,
        ).toContain(
          'responsibleParty',
        )

        expect(
          apiSource,
        ).toContain(
          'targetCompletionDateUtc',
        )
      },
    )

    it(
      'keeps Tasks on canonical Work Items',
      () => {
        expect(
          panelSource,
        ).toContain(
          'createAssessmentObjectiveTask',
        )

        expect(
          sectionsSource,
        ).toContain(
          '+ Create Task',
        )

        expect(
          sectionsSource,
        ).toContain(
          'Open Task',
        )

        for (
          const token of [
            'ownerResourceRoleDefinitionId',
            'startAtUtc',
            'completedAtUtc',
            'updatedAtUtc',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'uses responsive contextual metadata cards rather than duplicate repositories',
      () => {
        expect(
          sectionsSource,
        ).toMatch(
          /xl:\s*'repeat\(4, minmax\(0, 1fr\)\)'/,
        )

        expect(
          sectionsSource,
        ).toMatch(
          /sm:\s*'repeat\(2, minmax\(0, 1fr\)\)'/,
        )

        expect(
          panelSource,
        ).toContain(
          'ObjectiveArtifactsSection',
        )

        expect(
          panelSource,
        ).toContain(
          'ObjectiveDocumentationSection',
        )

        expect(
          panelSource,
        ).toContain(
          'ObjectiveFindingsPoamSection',
        )

        expect(
          panelSource,
        ).toContain(
          'ObjectiveTasksSection',
        )
      },
    )
  },
)