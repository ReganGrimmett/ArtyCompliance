import __artyRawSource0 from './AssessmentObjectiveConnectedPanels.tsx?raw'
import __artyRawSource1 from './AssessmentObjectiveCanonicalConnectedSections.tsx?raw'
import __artyRawSource2 from './AssessmentObjectiveWorkspace.tsx?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

const connectedSource =
  __artyRawSource0

const presenterSource =
  __artyRawSource1

const workspaceSource =
  __artyRawSource2

describe(
  'Assessment Objective canonical action contracts',
  () => {
    it(
      'opens canonical Artifact, Document, and Finding records through record-aware Assessment navigation',
      () => {
        expect(
          connectedSource,
        ).toContain(
          'recordId?:',
        )

        expect(
          connectedSource,
        ).toContain(
          'onOpenRecord={',
        )

        expect(
          connectedSource,
        ).toMatch(
          /artifactId\s*=>\s*onOpenSection\(\s*'evidence',\s*artifactId,/s,
        )

        expect(
          connectedSource,
        ).toMatch(
          /managedDocumentId\s*=>\s*onOpenSection\(\s*'documents',\s*managedDocumentId,/s,
        )

        expect(
          connectedSource,
        ).toMatch(
          /findingId\s*=>\s*onOpenSection\(\s*'findings',\s*findingId,/s,
        )

        expect(
          workspaceSource,
        ).toMatch(
          /onOpenSection=\{\s*\(\s*section,\s*recordId,\s*\)\s*=>\s*openSection\(\s*section,\s*recordId,/s,
        )

        expect(
          workspaceSource,
        ).not.toMatch(
          /onOpenSection=\{\s*section\s*=>\s*setSection\(/s,
        )
      },
    )

    it(
      'sources Task assignees from canonical Assessment resource assignments',
      () => {
        expect(
          connectedSource,
        ).toContain(
          'getAssessmentConfiguration',
        )

        expect(
          connectedSource,
        ).toContain(
          'AssessmentConfigurationResource[]',
        )

        expect(
          connectedSource,
        ).toContain(
          'configuration.resources',
        )

        expect(
          connectedSource,
        ).toContain(
          'taskOwnerAssignmentId',
        )

        expect(
          connectedSource,
        ).toContain(
          'label="Assignee"',
        )

        expect(
          connectedSource,
        ).toContain(
          'resource.assignmentId',
        )

        expect(
          connectedSource,
        ).toContain(
          'resource.displayName',
        )

        expect(
          connectedSource,
        ).toContain(
          'resource.roleName',
        )

        expect(
          connectedSource,
        ).toContain(
          'resources={',
        )
      },
    )

    it(
      'persists the selected canonical Task owner identity and Assessment resource role',
      () => {
        expect(
          connectedSource,
        ).toMatch(
          /const taskOwner\s*=\s*taskOwnerAssignmentId\s*\?\s*resources\.find/s,
        )

        expect(
          connectedSource,
        ).toMatch(
          /resource\.assignmentId\s*===\s*taskOwnerAssignmentId/s,
        )

        expect(
          connectedSource,
        ).toMatch(
          /ownerUserId:\s*taskOwner\?\.userId\s*\?\?\s*null,/s,
        )

        expect(
          connectedSource,
        ).toMatch(
          /ownerResourceRoleDefinitionId:\s*taskOwner\s*\?\.resourceRoleDefinitionId\s*\?\?\s*null,/s,
        )

        expect(
          connectedSource,
        ).not.toMatch(
          /ownerUserId:\s*null,\s*ownerResourceRoleDefinitionId:\s*null,/s,
        )
      },
    )

    it(
      'fails closed when the selected Task assignment is stale',
      () => {
        expect(
          connectedSource,
        ).toMatch(
          /taskOwnerAssignmentId\s*&&\s*!taskOwner/s,
        )

        expect(
          connectedSource,
        ).toContain(
          'The selected assignee is no longer assigned to this Assessment.',
        )

        expect(
          connectedSource,
        ).toMatch(
          /setTaskOwnerAssignmentId\(\s*'',\s*\)/s,
        )
      },
    )

    it(
      'renders Task owner identity from canonical Assessment resource assignments',
      () => {
        expect(
          presenterSource,
        ).toContain(
          'resolveTaskResource',
        )

        expect(
          presenterSource,
        ).toContain(
          'taskOwnerName',
        )

        expect(
          presenterSource,
        ).toContain(
          'taskOwnerRoleName',
        )

        expect(
          presenterSource,
        ).toMatch(
          /resource\.userId\s*===\s*item\.ownerUserId/s,
        )

        expect(
          presenterSource,
        ).toMatch(
          /resource\.resourceRoleDefinitionId\s*===\s*item\.ownerResourceRoleDefinitionId/s,
        )
      },
    )

    it(
      'keeps record actions distinct from section-level open actions',
      () => {
        expect(
          presenterSource,
        ).toMatch(
          /ObjectiveArtifactsSection\(\{[\s\S]*?onOpen,[\s\S]*?onOpenRecord,/,
        )

        expect(
          presenterSource,
        ).toMatch(
          /ObjectiveDocumentationSection\(\{[\s\S]*?onOpen,[\s\S]*?onOpenRecord,/,
        )

        expect(
          presenterSource,
        ).toMatch(
          /ObjectiveFindingsPoamSection\(\{[\s\S]*?onOpen,[\s\S]*?onOpenRecord,/,
        )
      },
    )
  },
)