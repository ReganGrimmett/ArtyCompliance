import {
  describe,
  expect,
  it,
} from 'vitest'

import inventoryFiltersSource from './ArtifactInventoryFilters.tsx?raw'
import inventoryWorkspaceSource from './ArtifactWorkspaceExperience.tsx?raw'

describe(
  'Organization Artifact dynamic applicability filters',
  () => {
    it(
      'loads active applicability configuration beside the server inventory',
      () => {
        expect(
          inventoryWorkspaceSource,
        ).toContain(
          'ArtifactApplicabilitySettingsService',
        )

        expect(
          inventoryWorkspaceSource,
        ).toContain(
          '.listDefinitions(',
        )

        expect(
          inventoryWorkspaceSource,
        ).toContain(
          'applicabilityDefinitionResult',
        )
      },
    )

    it(
      'sends applicability tokens to the server-backed inventory query',
      () => {
        expect(
          inventoryWorkspaceSource,
        ).toContain(
          'buildArtifactApplicabilityFilterTokens',
        )

        expect(
          inventoryWorkspaceSource,
        ).toContain(
          'applicabilityFilterTokens',
        )

        expect(
          inventoryWorkspaceSource,
        ).toContain(
          'applicability:',
        )
      },
    )

    it(
      'renders configured Single and Multiple applicability fields dynamically',
      () => {
        expect(
          inventoryFiltersSource,
        ).toContain(
          'props.applicabilityDefinitions',
        )

        expect(
          inventoryFiltersSource,
        ).toContain(
          "definition.selectionMode ===",
        )

        expect(
          inventoryFiltersSource,
        ).toContain(
          "'Multiple'",
        )

        expect(
          inventoryFiltersSource,
        ).toContain(
          'multiple',
        )
      },
    )

    it(
      'does not implement client-side Artifact filtering after server pagination',
      () => {
        expect(
          inventoryWorkspaceSource,
        ).toContain(
          'const filteredInventoryItems =',
        )

        expect(
          inventoryWorkspaceSource,
        ).toContain(
          'inventoryItems',
        )

        expect(
          inventoryWorkspaceSource,
        ).not.toContain(
          'inventoryItems.filter(',
        )
      },
    )
  },
)
