import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource
  from '../../../../services/api/artifactDefinitions.ts?raw'

import commandsSource
  from '../../models/artifactWorkspaceCommands.ts?raw'

import workspaceSource
  from './ArtifactWorkspaceExperience.tsx?raw'

import actionsSource
  from './ArtifactInventoryActions.tsx?raw'

import removalDialogSource
  from './ArtifactDefinitionRemovalDialog.tsx?raw'

describe(
  'Artifact Definition governed removal workflow',
  () => {
    it(
      'exposes canonical removal planning and physical delete API boundaries',
      () => {
        expect(
          apiSource,
        ).toContain(
          'getArtifactDefinitionRemovalPlan',
        )

        expect(
          apiSource,
        ).toContain(
          '/removal-plan',
        )

        expect(
          apiSource,
        ).toContain(
          'deleteArtifactDefinition',
        )

        expect(
          apiSource,
        ).toContain(
          'apiClient.delete',
        )

        expect(
          apiSource,
        ).toContain(
          'expectedConcurrencyToken',
        )
      },
    )

    it(
      'does not implement workspace Definition Delete by silently retiring the definition',
      () => {
        expect(
          commandsSource,
        ).toMatch(
          /deleteArtifactWorkspaceDefinition[\s\S]*?return\s+deleteArtifactDefinition\(/,
        )

        expect(
          commandsSource,
        ).not.toMatch(
          /deleteArtifactWorkspaceDefinition[\s\S]*?return\s+retireArtifactDefinition\(/,
        )

        expect(
          commandsSource,
        ).toContain(
          'retireArtifactWorkspaceDefinition',
        )
      },
    )

    it(
      'keeps Artifact Definition removal planning outside the canonical Organization Artifact inventory',
      () => {
        for (
          const forbidden
          of [
            'getArtifactDefinitionRemovalPlan',
            'ArtifactDefinitionRemovalPlan',
            'ArtifactDefinitionRemovalDialog',
            'deleteArtifactWorkspaceDefinition',
            'retireArtifactWorkspaceDefinition',
            'removalDefinition',
            'removalPlan',
          ]
        ) {
          expect(
            workspaceSource,
          ).not.toContain(
            forbidden,
          )
        }

        expect(
          workspaceSource,
        ).toContain(
          'deleteOrganizationArtifact',
        )

        expect(
          workspaceSource,
        ).toContain(
          'OrganizationArtifactLifecycleDialog',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Deleted Recovery',
        )

        expect(
          workspaceSource,
        ).toContain(
          'recoveryView',
        )
      },
    )

    it(
      'keeps Remove semantics on Definition governance while Organization Artifact deletion remains explicit',
      () => {
        expect(
          removalDialogSource,
        ).toContain(
          'Remove Artifact Definition',
        )

        expect(
          removalDialogSource,
        ).toContain(
          'Delete Artifact Definition',
        )

        expect(
          removalDialogSource,
        ).toContain(
          'Retire Artifact Definition',
        )

        expect(
          actionsSource,
        ).toContain(
          'Delete',
        )

        expect(
          actionsSource,
        ).not.toContain(
          'Remove Artifact Definition',
        )
      },
    )
  },
)
