import {
  describe,
  expect,
  it,
} from 'vitest'

import creationPageSource from './ArtifactCreationPage.tsx?raw'
import wizardSource from './creation/ArtifactDefinitionCreationWizard.tsx?raw'
import basicDetailsSource from './creation/ArtifactBasicDetailsStep.tsx?raw'

describe(
  'Artifact create/edit workflow contract',
  () => {
    it(
      'loads existing drafts or published versions when definitionId is supplied',
      () => {
        expect(
          creationPageSource,
        ).toContain(
          "searchParams",
        )

        expect(
          creationPageSource,
        ).toContain(
          "tryGetArtifactDefinitionDraft",
        )

        expect(
          creationPageSource,
        ).toContain(
          "getArtifactDefinitionVersion",
        )

        expect(
          creationPageSource,
        ).toContain(
          "updateArtifactWorkspaceDefinition",
        )
      },
    )

    it(
      'does not use the old Automatic configuration popup',
      () => {
        expect(
          wizardSource,
        ).not.toContain(
          'ArtifactAutomaticCollectionDialog',
        )

        expect(
          wizardSource,
        ).not.toContain(
          'automaticDialogOpen',
        )

        expect(
          basicDetailsSource,
        ).not.toContain(
          'Configure Automatic Collection',
        )
      },
    )

    it(
      'renders Automatic Collection Setup as a wizard step',
      () => {
        expect(
          wizardSource,
        ).toContain(
          "'Automatic Collection Setup'",
        )

        expect(
          wizardSource,
        ).toContain(
          '<ArtifactAutomaticCollectionStep',
        )
      },
    )
  },
)