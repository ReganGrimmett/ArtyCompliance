import {
  describe,
  expect,
  it,
} from 'vitest'

import inventorySource from './ArtifactDefinitionInventory.tsx?raw'
import summarySource from './ArtifactInventoryLandingSummary.tsx?raw'
import toolbarSource from './ArtifactInventoryToolbar.tsx?raw'
import workspaceSource from './ArtifactWorkspaceExperience.tsx?raw'

describe(
  'Artifact Inventory enterprise landing hierarchy',
  () => {
    it(
      'mounts the operational Organization Artifact summary in the canonical workspace',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'ArtifactInventoryLandingSummary',
        )

        expect(
          workspaceSource,
        ).toContain(
          'artifactSummary',
        )

        expect(
          workspaceSource,
        ).toContain(
          'getOrganizationArtifactLibrarySummary',
        )
      },
    )

    it(
      'uses Organization-wide server lifecycle metrics instead of the loaded inventory page',
      () => {
        for (
          const marker
          of [
            'props.summary',
            '.totalArtifacts',
            '.activeArtifacts',
            '.draftArtifacts',
            '.changesRequested',
          ]
        ) {
          expect(
            summarySource,
          ).toContain(
            marker,
          )
        }

        expect(
          summarySource,
        ).not.toContain(
          'props.totalCount',
        )

        expect(
          summarySource,
        ).not.toContain(
          'firstVisible',
        )

        expect(
          summarySource,
        ).not.toContain(
          'lastVisible',
        )
      },
    )

    it(
      'shows the four authoritative operational Artifact widgets without creating another navigation destination',
      () => {
        for (
          const marker
          of [
            'Organization Artifact Library',
            'Total Artifacts',
            'Active Artifacts',
            'Draft Artifacts',
            'Change Requested',
            'Organization Artifact operational summary',
          ]
        ) {
          expect(
            summarySource,
          ).toContain(
            marker,
          )
        }

        expect(
          summarySource,
        ).not.toContain(
          'navigate(',
        )

        expect(
          summarySource,
        ).not.toContain(
          '<Link',
        )
      },
    )

    it(
      'keeps presentation controls independent from operational metric authority',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'ArtifactViewMode',
        )

        expect(
          toolbarSource,
        ).toContain(
          'ArtifactCardSize',
        )

        expect(
          workspaceSource,
        ).toContain(
          'artifactViewMode',
        )

        expect(
          workspaceSource,
        ).toContain(
          'artifactDensity',
        )

        for (
          const obsolete
          of [
            'Current Page',
            'Presentation',
            'Query State',
          ]
        ) {
          expect(
            summarySource,
          ).not.toContain(
            obsolete,
          )
        }
      },
    )

    it(
      'retains the enterprise empty state',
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
      },
    )
  },
)
