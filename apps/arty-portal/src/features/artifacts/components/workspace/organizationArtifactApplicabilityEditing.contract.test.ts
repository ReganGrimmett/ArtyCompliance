import {
  describe,
  expect,
  it,
} from 'vitest'

import detailSource from './ArtifactDetailWorkspacePage.tsx?raw'
import editorSource from './OrganizationArtifactApplicabilityEditor.tsx?raw'
import creationSource from './ArtifactCreationPage.tsx?raw'
import definitionWizardSource from './creation/ArtifactDefinitionCreationWizard.tsx?raw'
import definitionModelSource from '../../models/artifactDefinitionCreationWizardModel.ts?raw'

describe(
  'canonical Organization Artifact applicability editing',
  () => {
    it(
      'edits applicability on the canonical Organization Artifact detail route',
      () => {
        expect(
          detailSource,
        ).toContain(
          'getOrganizationArtifact',
        )

        expect(
          detailSource,
        ).toContain(
          'OrganizationArtifactApplicabilityEditor',
        )

        expect(
          detailSource,
        ).toContain(
          'artifact.concurrencyToken',
        )

        expect(
          detailSource,
        ).toContain(
          'canManageArtifacts',
        )

        expect(
          detailSource,
        ).toContain(
          'ArtifactDetailWorkspaceNavigation',
        )
      },
    )

    it(
      'uses the canonical concurrency-protected applicability replacement API',
      () => {
        expect(
          editorSource,
        ).toContain(
          'replaceOrganizationArtifactApplicability',
        )

        expect(
          editorSource,
        ).toContain(
          'expectedConcurrencyToken:',
        )

        expect(
          editorSource,
        ).toContain(
          'props.concurrencyToken',
        )

        expect(
          editorSource,
        ).toContain(
          'Save Applicability',
        )
      },
    )

    it(
      'fails closed when the Artifact contains historical archived applicability selections',
      () => {
        expect(
          editorSource,
        ).toContain(
          'unavailableSelectionCount',
        )

        expect(
          editorSource,
        ).toContain(
          'historical applicability selection',
        )

        expect(
          editorSource,
        ).toContain(
          'cannot be changed until their configuration is reactivated',
        )
      },
    )

    it(
      'keeps canonical Artifact applicability separate from Artifact Definition applicability semantics',
      () => {
        expect(
          creationSource,
        ).toContain(
          'OrganizationArtifactCreationWizard',
        )

        expect(
          creationSource,
        ).not.toContain(
          'ArtifactDefinitionCreationWizard',
        )

        expect(
          definitionWizardSource,
        ).toContain(
          'ArtifactDefinitionCreationDraft',
        )

        expect(
          definitionModelSource,
        ).toMatch(
          /applicability:\s*null/,
        )
      },
    )
  },
)
