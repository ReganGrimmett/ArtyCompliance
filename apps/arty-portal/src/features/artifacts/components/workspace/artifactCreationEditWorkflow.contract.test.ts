import {
  describe,
  expect,
  it,
} from 'vitest'

import creationPageSource from './ArtifactCreationPage.tsx?raw'
import canonicalWizardSource from './creation/OrganizationArtifactCreationWizard.tsx?raw'
import routerSource from '../../../../app/router.tsx?raw'

describe(
  'canonical Organization Artifact creation route',
  () => {
    it(
      'does not masquerade Artifact Definition authoring as Organization Artifact creation',
      () => {
        expect(
          creationPageSource,
        ).not.toContain(
          'ArtifactDefinitionCreationWizard',
        )

        expect(
          creationPageSource,
        ).not.toContain(
          'createArtifactWorkspaceDefinition',
        )

        expect(
          creationPageSource,
        ).not.toContain(
          'definitionId',
        )

        expect(
          creationPageSource,
        ).toContain(
          'OrganizationArtifactCreationWizard',
        )
      },
    )

    it(
      'creates the canonical Artifact transaction',
      () => {
        expect(
          canonicalWizardSource,
        ).toContain(
          'createOrganizationArtifact',
        )

        expect(
          canonicalWizardSource,
        ).toContain(
          'buildOrganizationArtifactCreateRequest',
        )

        expect(
          canonicalWizardSource,
        ).toContain(
          'crypto.randomUUID()',
        )
      },
    )

    it(
      'requires Artifact upload permission at the creation route',
      () => {
        expect(
          routerSource,
        ).toMatch(
          /path:\s*['"]artifacts\/create['"][\s\S]*?artyPermissions\.artifactUpload[\s\S]*?<ArtifactCreationPage\s*\/>/,
        )
      },
    )
  },
)
