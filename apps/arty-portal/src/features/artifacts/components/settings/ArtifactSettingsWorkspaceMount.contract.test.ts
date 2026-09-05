import {
  describe,
  expect,
  it,
} from 'vitest'

import artifactSettingsSource from './ArtifactSettingsWorkspace.tsx?raw'
import artifactTypeSettingsSource from './ArtifactTypeSettingsPanel.tsx?raw'
import artifactWorkspaceSource from '../workspace/ArtifactWorkspaceExperience.tsx?raw'

describe(
  'Artifact Settings workspace mount',
  () => {
    it(
      'mounts Settings inside the Artifact workspace rather than creating another route',
      () => {
        expect(
          artifactWorkspaceSource,
        ).toContain(
          'ArtifactSettingsWorkspace',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          'searchParams.get(',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          '"settings"',
        )

        expect(
          artifactWorkspaceSource,
        ).not.toContain(
          'navigate("/artifacts/settings")',
        )
      },
    )

    it(
      'preserves the existing Artifact inventory and creation actions',
      () => {
        expect(
          artifactWorkspaceSource,
        ).toContain(
          'ArtifactDefinitionInventory',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          'New Organization Artifact',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          '"/artifacts/create"',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          'Back to Artifacts',
        )
      },
    )

    it(
      'derives settings mutation availability from the established Artifact capability',
      () => {
        expect(
          artifactWorkspaceSource,
        ).toContain(
          'useWorkspaceCapabilities',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          '"canManageArtifacts"',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          'canManageArtifactSettings',
        )
      },
    )

    it(
      'passes canonical target and ProviderDelegated actor organization context into settings',
      () => {
        expect(
          artifactWorkspaceSource,
        ).toContain(
          'organizationId={',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          'context?.actorOrganizationId',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          'context?.accessPath ===',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          '"ProviderDelegated"',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          'providerActorOrganizationId',
        )

        expect(
          artifactWorkspaceSource,
        ).toContain(
          'actorOrganizationId={',
        )

        expect(
          artifactWorkspaceSource,
        ).not.toContain(
          'canCreateProviderScope',
        )

        expect(
          artifactSettingsSource,
        ).toContain(
          'actorOrganizationId={',
        )
      },
    )

    it(
      'keeps Provider-owned Artifact Type mutations fail closed while public creation remains Organization scoped',
      () => {
        expect(
          artifactTypeSettingsSource,
        ).toContain(
          'artifactType.scope !==',
        )

        expect(
          artifactTypeSettingsSource,
        ).toContain(
          "'Provider'",
        )

        expect(
          artifactTypeSettingsSource,
        ).toContain(
          '!props.actorOrganizationId',
        )

        expect(
          artifactTypeSettingsSource,
        ).toContain(
          'return false',
        )

        expect(
          artifactTypeSettingsSource,
        ).toContain(
          '.ownerOrganizationId ===',
        )

        expect(
          artifactTypeSettingsSource,
        ).not.toContain(
          'canCreateProviderScope',
        )

        expect(
          artifactTypeSettingsSource,
        ).not.toContain(
          'label="Scope"',
        )

        expect(
          artifactTypeSettingsSource,
        ).not.toContain(
          'label="Stable Key"',
        )
      },
    )
  },
)
