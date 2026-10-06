import {
  describe,
  expect,
  it,
} from 'vitest'

import cardSource from './ArtifactInventoryCard.tsx?raw'
import cardGridSource from './ArtifactInventoryCardGrid.tsx?raw'
import detailPageSource from './ArtifactDetailWorkspacePage.tsx?raw'
import headerSource from './ArtifactWorkspaceHeader.tsx?raw'
import inventorySource from './ArtifactDefinitionInventory.tsx?raw'
import landingSource from './ArtifactInventoryLandingSummary.tsx?raw'
import lifecycleChipSource from './ArtifactInventoryLifecycleChip.tsx?raw'
import navigationSource from './ArtifactDetailWorkspaceNavigation.tsx?raw'
import tableSource from './ArtifactInventoryTable.tsx?raw'
import toolbarSource from './ArtifactInventoryToolbar.tsx?raw'

describe(
  'Artifact workspace responsive and accessibility acceptance',
  () => {
    it(
      'preserves list and small medium large card presentation modes',
      () => {
        expect(
          inventorySource,
        ).toContain(
          "'table'",
        )

        expect(
          inventorySource,
        ).toContain(
          "'card'",
        )

        for (
          const size
          of [
            'small',
            'medium',
            'large',
          ]
        ) {
          expect(
            toolbarSource,
          ).toMatch(
            new RegExp(
              `<ToggleButton\\s+value=["']${size}["']`,
            ),
          )
        }

        expect(
          cardGridSource,
        ).toContain(
          'gridTemplateColumns',
        )
      },
    )

    it(
      'keeps Artifact cards keyboard operable',
      () => {
        for (
          const marker
          of [
            'handleKeyDown',
            'event.preventDefault()',
            'activateCard()',
          ]
        ) {
          expect(
            cardSource,
          ).toContain(
            marker,
          )
        }

        expect(
          cardSource,
        ).toMatch(
          /event\.key\s*!==\s*["']Enter["']/,
        )

        expect(
          cardSource,
        ).toMatch(
          /event\.key\s*!==\s*["'] ["']/,
        )
      },
    )

    it(
      'keeps sortable table semantics and governed lifecycle rendering',
      () => {
        expect(
          tableSource,
        ).toContain(
          'TableSortLabel',
        )

        expect(
          tableSource,
        ).toContain(
          'field="status"',
        )

        expect(
          tableSource,
        ).toContain(
          'ArtifactInventoryLifecycleChip',
        )
      },
    )

    it(
      'uses a mobile-first Artifact context grid',
      () => {
        expect(
          headerSource,
        ).toMatch(
          /gridTemplateColumns:\s*\{\s*xs:\s*'1fr',\s*sm:\s*'repeat\(2,minmax\(0,1fr\)\)',\s*md:\s*'repeat\(4,minmax\(0,1fr\)\)',\s*lg:\s*'repeat\(4,minmax\(0,1fr\)\) minmax\(175px,1\.1fr\) minmax\(175px,1\.1fr\)'/,
        )
      },
    )

    it(
      'keeps the detail workspace navigation scrollable and keyboard visible',
      () => {
        for (
          const marker
          of [
            'component="nav"',
            'aria-label="Artifact workspace sections"',
            'aria-label="Artifact workspace navigation"',
            'variant="scrollable"',
            'scrollButtons="auto"',
            'allowScrollButtonsMobile',
            'Mui-focusVisible',
            'outlineColor:',
          ]
        ) {
          expect(
            navigationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'identifies the selected Artifact workspace tab semantically',
      () => {
        expect(
          navigationSource,
        ).toContain(
          'aria-current',
        )

        expect(
          navigationSource,
        ).toContain(
          "'page'",
        )

        expect(
          navigationSource,
        ).toMatch(
          /props\.activeTab\s*===\s*tab/,
        )
      },
    )

    it(
      'retains accessible lifecycle and empty-result context',
      () => {
        expect(
          lifecycleChipSource,
        ).toContain(
          'aria-label',
        )

        expect(
          lifecycleChipSource,
        ).toContain(
          'Lifecycle status:',
        )

        expect(
          lifecycleChipSource,
        ).toContain(
          'data-lifecycle-state',
        )

        expect(
          inventorySource,
        ).toContain(
          'artifact-inventory-empty-state',
        )
      },
    )

    it(
      'preserves canonical landing and detail workspace hierarchy',
      () => {
        expect(
          landingSource,
        ).toContain(
          'artifact-enterprise-library-summary',
        )

        expect(
          detailPageSource,
        ).toContain(
          'ArtifactDetailWorkspaceHeaderPanel',
        )

        expect(
          detailPageSource,
        ).toContain(
          'ArtifactDetailWorkspaceNavigation',
        )

        expect(
          detailPageSource,
        ).toContain(
          'ArtifactWorkspaceOverview',
        )
      },
    )
  },
)
