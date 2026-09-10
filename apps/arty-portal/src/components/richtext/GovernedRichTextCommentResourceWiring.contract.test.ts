import {
  describe,
  expect,
  it,
} from 'vitest'

import artifactDetailsSource
  from '../../features/artifacts/components/workspace/ArtifactDetailsRichTextWorkspace.tsx?raw'

import artifactOverviewSource
  from '../../features/artifacts/components/workspace/ArtifactWorkspaceOverview.tsx?raw'

import objectiveEditorSource
  from '../../features/assessments/components/workspace/AssessmentObjectiveRichTextEditor.tsx?raw'

import objectiveWorkspaceSource
  from '../../features/assessments/components/workspace/AssessmentObjectiveWorkspace.tsx?raw'

describe(
  'Governed rich-text comment resource wiring',
  () => {
    it('wires six Artifact Detail comment contexts', () => {
      expect(
        artifactDetailsSource.match(
          /commentContext=\{\{/g,
        ),
      ).toHaveLength(6)
    })

    it('wires each canonical Artifact field twice in Details', () => {
      for (
        const field
        of [
          'Description',
          'CollectionInstructions',
          'ReviewerGuidance',
        ]
      ) {
        expect(
          artifactDetailsSource.match(
            new RegExp(
              `fieldKey:\\s*\\n\\s*'${field}'`,
              'g',
            ),
          ),
        ).toHaveLength(2)
      }
    })

    it('separates Artifact collaboration from anchor lease ownership', () => {
      expect(
        artifactDetailsSource,
      ).toContain(
        "canCollaborate:\n                    canManage &&\n                    artifactLeaseState !==\n                      'offline'",
      )

      expect(
        artifactDetailsSource,
      ).toContain(
        "canAnchor:\n                    canManage &&\n                    artifactLeaseCanEdit &&\n                    artifactLeaseState !==\n                      'offline'",
      )
    })

    it('keeps three Artifact Detail viewers anchor read-only', () => {
      expect(
        artifactDetailsSource.match(
          /canAnchor:\s*\n\s*false,/g,
        ),
      ).toHaveLength(3)
    })

    it('wires three Artifact Overview viewer contexts', () => {
      expect(
        artifactOverviewSource.match(
          /commentContext=\{\{/g,
        ),
      ).toHaveLength(3)

      expect(
        artifactOverviewSource,
      ).toContain(
        'artifact.ownerOrganizationId',
      )
    })

    it('keeps Artifact Overview collaboration read-only', () => {
      expect(
        artifactOverviewSource.match(
          /canCollaborate:\s*\n\s*false,/g,
        ),
      ).toHaveLength(3)

      expect(
        artifactOverviewSource.match(
          /canAnchor:\s*\n\s*false,/g,
        ),
      ).toHaveLength(3)

      expect(
        artifactOverviewSource,
      ).not.toContain(
        '}}                value={',
      )
    })

    it('defines exact Objective collaboration props', () => {
      for (
        const marker
        of [
          'GovernedRichTextObjectiveCommentFieldKey',
          'assessmentNodeId: string',
          'canCollaborate: boolean',
          'canAnchor: boolean',
          "'AssessmentObjectiveNarrative'",
          'props.assessmentNodeId',
          'props.fieldKey',
        ]
      ) {
        expect(
          objectiveEditorSource,
        ).toContain(marker)
      }
    })

    it('uses canonical Assessment Framework Node identity four times', () => {
      expect(
        objectiveWorkspaceSource.match(
          /assessmentNodeId=\{\s*node\.assessmentFrameworkNodeId\s*\}\s*fieldKey="/g,
        ),
      ).toHaveLength(4)
    })

    it('wires Implementation Statement once', () => {
      expect(
        objectiveWorkspaceSource.match(
          /fieldKey="ImplementationStatement"/g,
        ),
      ).toHaveLength(1)
    })

    it('wires Summary Notes twice as one canonical field in two views', () => {
      expect(
        objectiveWorkspaceSource.match(
          /fieldKey="SummaryNotes"/g,
        ),
      ).toHaveLength(2)
    })

    it('wires C3PAO Assessment Notes once', () => {
      expect(
        objectiveWorkspaceSource.match(
          /fieldKey="C3PaoAssessmentNotes"/g,
        ),
      ).toHaveLength(1)
    })

    it('excludes Provider Internal Notes and Assessor Notes', () => {
      expect(
        objectiveWorkspaceSource,
      ).not.toContain(
        'fieldKey="ProviderInternalNotes"',
      )

      expect(
        objectiveWorkspaceSource,
      ).not.toContain(
        'fieldKey="AssessorNotes"',
      )
    })
  },
)
