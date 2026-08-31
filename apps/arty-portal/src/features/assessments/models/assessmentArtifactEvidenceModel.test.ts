import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  artifactObjectiveMutationPolicy,
  objectiveArtifactActions,
  assessmentArtifactAddMethods,
  assessmentArtifactEvidenceViews,
  createObjectiveArtifactFilter,
  createObjectiveEvidenceRequestCommand,
  createObjectiveExistingArtifactLinkCommand,
} from './assessmentArtifactEvidenceModel'

describe(
  'Assessment Artifact and Objective integration model',
  () => {
    const context = {
      organizationId:
        'organization-1',
      assessmentId:
        'assessment-1',
      requirementNodeId:
        'requirement-1',
      objectiveNodeId:
        'objective-1',
      requirementCode:
        'AC.L2-3.1.1',
      objectiveCode:
        'AC.L2-3.1.1[a]',
    }

    it(
      'defines the approved in-page Assessment views',
      () => {
        expect(
          assessmentArtifactEvidenceViews.map(
            view =>
              view.label,
          ),
        ).toEqual([
          'Overview',
          'Evidence Requests',
          'Artifacts',
          'Collections',
          'Evidence Package',
          'History',
        ])
      },
    )

    it(
      'defines every approved Add Artifact or Evidence entry point',
      () => {
        expect(
          assessmentArtifactAddMethods.map(
            method =>
              method.label,
          ),
        ).toEqual([
          'Upload New Artifact',
          'Select Existing Organization Artifact',
          'Collect Using Artimation',
          'Import From Integration',
          'Generate From Compliance Operations',
          'Respond to Evidence Request',
        ])
      },
    )

    it(
      'defines the approved Objective Artifact contextual actions',
      () => {
        expect(
          objectiveArtifactActions.map(
            action =>
              action.label,
          ),
        ).toEqual([
          'Create Evidence Request',
          'Link Existing Artifact',
          'Open Assessment Artifacts',
        ])
      },
    )
    it(
      'retains Organization Assessment Requirement and Objective context when requesting evidence',
      () => {
        const command =
          createObjectiveEvidenceRequestCommand(
            context,
          )

        expect(
          command.organizationId,
        ).toBe(
          'organization-1',
        )

        expect(
          command.assessmentId,
        ).toBe(
          'assessment-1',
        )

        expect(
          command.request.requirementNodeId,
        ).toBe(
          'requirement-1',
        )

        expect(
          command.request.objectiveNodeIds,
        ).toEqual([
          'objective-1',
        ])
      },
    )

    it(
      'links an existing canonical Artifact by relationships rather than cloning it',
      () => {
        const command =
          createObjectiveExistingArtifactLinkCommand(
            context,
            'artifact-version-4',
          )

        expect(
          command.organizationId,
        ).toBe(
          'organization-1',
        )

        expect(
          command.assessmentId,
        ).toBe(
          'assessment-1',
        )

        expect(
          command.request
            .assessmentFrameworkNodeIds,
        ).toEqual([
          'requirement-1',
          'objective-1',
        ])

        expect(
          command.request
            .artifactVersionId,
        ).toBe(
          'artifact-version-4',
        )

        expect(
          Object.keys(
            command.request,
          ).sort(),
        ).toEqual([
          'artifactVersionId',
          'assessmentFrameworkNodeIds',
          'linkReason',
        ].sort())
      },
    )

    it(
      'projects Objective context into Assessment Artifact filtering',
      () => {
        expect(
          createObjectiveArtifactFilter(
            context,
          ),
        ).toEqual({
          assessmentId:
            'assessment-1',
          requirementNodeId:
            'requirement-1',
          objectiveNodeId:
            'objective-1',
        })
      },
    )

    it(
      'does not infer Objective determinations from Artifact relationship changes',
      () => {
        expect(
          artifactObjectiveMutationPolicy,
        ).toEqual({
          changesPreparationStatus:
            false,
          changesTrendingDetermination:
            false,
          changesFinalDetermination:
            false,
        })
      },
    )

    it(
      'fails closed when Objective identity is missing',
      () => {
        expect(
          () =>
            createObjectiveEvidenceRequestCommand({
              ...context,
              objectiveNodeId:
                '   ',
            }),
        ).toThrow(
          'Objective identifier is required.',
        )
      },
    )
  },
)
