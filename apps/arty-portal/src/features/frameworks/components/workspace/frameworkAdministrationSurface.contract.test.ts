import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource from './FrameworkWorkspacePage.tsx?raw'
import landingSource from './FrameworkLibraryLanding.tsx?raw'
import lifecycleSource from './FrameworkLifecycleSettings.tsx?raw'

describe(
  'Framework administration surfaces',
  () => {
    it(
      'exposes Create Framework from the canonical Framework Library',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'data-testid="create-framework-action"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Create Framework',
        )

        expect(
          workspaceSource,
        ).toContain(
          'createFramework(',
        )
      },
    )

    it(
      'uses a dedicated canonical Framework Library landing surface',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          '<FrameworkLibraryLanding',
        )

        expect(
          landingSource,
        ).toContain(
          'data-testid="framework-library-toolbar"',
        )

        expect(
          landingSource,
        ).toContain(
          'Search Frameworks',
        )
      },
    )

    it(
      'does not mount the legacy Framework administration application in Settings',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          '<FrameworkLifecycleSettings',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          '<FrameworksPage',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'data-testid="arty-managed-framework-settings"',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'read-only for this managed Framework.',
        )
      },
    )

    it(
      'keeps lifecycle and destructive administration inside the owned organization Framework boundary',
      () => {
        expect(
          lifecycleSource,
        ).toContain(
          'FrameworkDeletionPanel',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'Archive Framework',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'Unarchive Framework',
        )

        expect(
          workspaceSource,
        ).toContain(
          "framework?.layer ===",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'OrganizationConfiguration'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'framework.originOrganizationId ===',
        )

        expect(
          workspaceSource,
        ).toContain(
          'activeAuthoringOrganizationId',
        )
      },
    )
  },
)