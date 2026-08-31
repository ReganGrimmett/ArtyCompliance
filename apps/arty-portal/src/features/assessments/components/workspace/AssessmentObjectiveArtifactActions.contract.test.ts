import {
  describe,
  expect,
  it,
} from 'vitest'

import actionsSource
  from './AssessmentObjectiveArtifactActions.tsx?raw'

import panelsSource
  from './AssessmentObjectiveConnectedPanels.tsx?raw'

import workspaceSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import sectionsSource
  from './AssessmentObjectiveCanonicalConnectedSections.tsx?raw'

describe(
  'Assessment Objective Artifact routed actions',
  () => {
    it(
      'exposes the three approved Objective Artifact actions',
      () => {
        expect(
          actionsSource,
        ).toContain(
          'Create Evidence Request',
        )

        expect(
          actionsSource,
        ).toContain(
          'Link Existing Artifact',
        )

        expect(
          sectionsSource,
        ).toContain(
          'Open Assessment Artifacts',
        )
      },
    )

    it(
      'creates Objective Evidence Requests through the canonical Evidence Request API',
      () => {
        expect(
          actionsSource,
        ).toContain(
          'createArtifactEvidenceRequest(',
        )

        expect(
          actionsSource,
        ).toContain(
          'createObjectiveEvidenceRequestCommand(',
        )

        expect(
          actionsSource,
        ).toContain(
          'Evidence Request created for this Objective.',
        )
      },
    )

    it(
      'reuses Organization Artifacts through canonical relationship linking only',
      () => {
        expect(
          actionsSource,
        ).toContain(
          'listOrganizationArtifacts(',
        )

        expect(
          actionsSource,
        ).toContain(
          'linkOrganizationArtifactToAssessment(',
        )

        expect(
          actionsSource,
        ).toContain(
          'createObjectiveExistingArtifactLinkCommand(',
        )

        expect(
          actionsSource,
        ).toContain(
          'currentFinalizedVersionId',
        )

        expect(
          actionsSource,
        ).not.toContain(
          "from '../../../../services/api/artifacts'",
        )

        expect(
          actionsSource,
        ).not.toContain(
          'createArtifact(',
        )
      },
    )

    it(
      'passes exact parent Requirement identity from the routed Objective node',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'node.parentAssessmentNodeId',
        )

        expect(
          workspaceSource,
        ).toContain(
          'requirementNodeId={',
        )

        expect(
          panelsSource,
        ).toContain(
          'requirementNodeId: string | null',
        )

        expect(
          panelsSource,
        ).toContain(
          'objectiveNodeId={',
        )
      },
    )

    it(
      'fails closed when parent Requirement context is unavailable',
      () => {
        expect(
          actionsSource,
        ).toContain(
          'Parent Requirement context is required',
        )

        expect(
          actionsSource,
        ).toContain(
          '!canMutate',
        )

        expect(
          actionsSource,
        ).toContain(
          'Artifact mutations are disabled',
        )
      },
    )

    it(
      'refreshes the connected Objective projection after successful mutation',
      () => {
        expect(
          panelsSource,
        ).toContain(
          'onChanged={',
        )

        expect(
          panelsSource,
        ).toContain(
          'load',
        )

        expect(
          actionsSource,
        ).toContain(
          'await onChanged()',
        )
      },
    )

    it(
      'does not implicitly change Objective assessment determinations',
      () => {
        for (
          const forbidden of [
            'updateAssessmentObjectivePreparationStatuses',
            'updateAssessmentObjectiveTrending',
            'updateAssessmentObjectiveFinalDetermination',
            'updateAssessmentObjectiveC3PaoEvidenceStatuses',
          ]
        ) {
          expect(
            actionsSource,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )

    it(
      'retains the existing Assessment evidence section as canonical navigation',
      () => {
        expect(
          panelsSource,
        ).toContain(
          "onOpenSection(",
        )

        expect(
          panelsSource,
        ).toContain(
          "'evidence'",
        )

        expect(
          panelsSource,
        ).not.toMatch(
          /onOpenSection\(\s*'artifacts'/,
        )
      },
    )
  },
)