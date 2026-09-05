import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSourceRaw from '../workspace/ArtifactWorkspaceExperience.tsx?raw'
import settingsSourceRaw from './ArtifactSettingsWorkspace.tsx?raw'


const workspace =
  workspaceSourceRaw.replace(
    /\r\n/g,
    '\n',
  )

const settings =
  settingsSourceRaw.replace(
    /\r\n/g,
    '\n',
  )


describe(
  'Artifact Settings workspace mount',
  () => {
    it(
      'mounts Settings inside the Artifact workspace rather than creating another route',
      () => {
        expect(
          workspace,
        ).toContain(
          'ArtifactSettingsWorkspace',
        )

        expect(
          workspace,
        ).toContain(
          'searchParams.get(',
        )

        expect(
          workspace,
        ).toContain(
          '"settings"',
        )

        expect(
          workspace,
        ).not.toContain(
          '/artifacts/settings',
        )
      },
    )


    it(
      'preserves the existing Artifact inventory and creation actions',
      () => {
        expect(
          workspace,
        ).toContain(
          'ArtifactDefinitionInventory',
        )

        expect(
          workspace,
        ).toContain(
          'ArtifactInventoryToolbar',
        )

        expect(
          workspace,
        ).toContain(
          'New Organization Artifact',
        )

        expect(
          workspace,
        ).toContain(
          '"/artifacts/create"',
        )

        expect(
          workspace,
        ).toContain(
          'Back to Artifacts',
        )
      },
    )


    it(
      'derives settings mutation availability from the established Artifact capability',
      () => {
        expect(
          workspace,
        ).toContain(
          'useWorkspaceCapabilities',
        )

        expect(
          workspace,
        ).toContain(
          '"canManageArtifacts"',
        )

        expect(
          workspace,
        ).toContain(
          'canManageArtifactSettings',
        )
      },
    )


    it(
      'passes canonical target and actor organization context into settings',
      () => {
        expect(
          workspace,
        ).toContain(
          'organizationId={',
        )

        expect(
          workspace,
        ).toContain(
          'context?.actorOrganizationId',
        )

        expect(
          workspace,
        ).toContain(
          'context?.accessPath ===',
        )

        expect(
          workspace,
        ).toContain(
          '"ProviderDelegated"',
        )

        expect(
          workspace,
        ).toContain(
          'canCreateProviderScope={',
        )
      },
    )


    it(
      'keeps Provider-owned Artifact Type mutations fail closed in the presentation layer',
      () => {
        expect(
          settings,
        ).toContain(
          '!props.actorOrganizationId',
        )

        expect(
          settings,
        ).toContain(
          'return false',
        )

        expect(
          settings,
        ).toMatch(
          /artifactType\s+\.ownerOrganizationId\s*===\s*props\.actorOrganizationId/,
        )

        expect(
          settings,
        ).toContain(
          'props.canCreateProviderScope &&',
        )
      },
    )
  },
)
