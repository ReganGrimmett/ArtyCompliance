import {
  describe,
  expect,
  it,
} from 'vitest'

import inventorySource from './ArtifactDefinitionInventory.tsx?raw'
import summarySource from './ArtifactInventoryLandingSummary.tsx?raw'
import workspaceSource from './ArtifactWorkspaceExperience.tsx?raw'

describe(
  'Artifact Inventory enterprise landing hierarchy',
  () => {
    it(
      'mounts the enterprise library summary in the canonical Artifact workspace',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'ArtifactInventoryLandingSummary',
        )

        for (
          const marker
          of [
            'artifactTotalCount',
            'inventoryItems.length',
            'artifactPage',
            'artifactPageSize',
            'artifactViewMode',
            'artifactDensity',
            'filterCount',
            'artifactSearch.trim()',
          ]
        ) {
          expect(
            workspaceSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'uses the authoritative server result total instead of deriving a global total from the loaded page',
      () => {
        expect(
          summarySource,
        ).toContain(
          'totalCount: number',
        )

        expect(
          summarySource,
        ).toContain(
          'loadedCount: number',
        )

        expect(
          summarySource,
        ).toContain(
          'value={',
        )

        expect(
          summarySource,
        ).toContain(
          'props.totalCount',
        )

        expect(
          summarySource,
        ).not.toContain(
          'items:',
        )

        for (
          const forbidden
          of [
            'props.items',
            'items.filter(',
            'inventoryItems.filter(',
            'loadedItems.filter(',
          ]
        ) {
          expect(
            summarySource,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )

    it(
      'presents canonical enterprise inventory context without creating another navigation object',
      () => {
        for (
          const label
          of [
            'Organization Artifact Library',
            'Canonical Organization Artifacts',
            'Current Page',
            'Presentation',
            'Query State',
            'server-backed',
          ]
        ) {
          expect(
            summarySource,
          ).toContain(
            label,
          )
        }

        expect(
          summarySource,
        ).not.toContain(
          'useNavigate',
        )

        expect(
          summarySource,
        ).not.toContain(
          '<Link',
        )
      },
    )

    it(
      'retains table and card presentation as user presentation preferences only',
      () => {
        expect(
          summarySource,
        ).toContain(
          "props.viewMode ===",
        )

        expect(
          summarySource,
        ).toContain(
          "'table'",
        )

        expect(
          summarySource,
        ).toContain(
          'props.cardSize',
        )

        expect(
          summarySource,
        ).toContain(
          'User presentation preference only',
        )
      },
    )

    it(
      'replaces the plain zero-row label with an enterprise empty state',
      () => {
        expect(
          inventorySource,
        ).toContain(
          'artifact-inventory-empty-state',
        )

        expect(
          inventorySource,
        ).toContain(
          'No Organization Artifacts found',
        )

        expect(
          inventorySource,
        ).toContain(
          'current search, filters, and lifecycle scope',
        )

        expect(
          inventorySource,
        ).toContain(
          "borderStyle:",
        )

        expect(
          inventorySource,
        ).toContain(
          "'dashed'",
        )
      },
    )
  },
)
