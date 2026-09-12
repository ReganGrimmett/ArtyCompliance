import {
  describe,
  expect,
  it,
} from 'vitest'

import hierarchySource
  from './drilldown/FrameworkDrilldownHierarchyPanel.tsx?raw'

describe(
  'Framework responsive Objective selection rail',
  () => {
    it(
      'uses a dedicated Objective selection rail instead of duplicating Objectives in the left navigator',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          'function FrameworkObjectiveSelectionRail',
        )

        expect(
          hierarchySource,
        ).toContain(
          'framework-objective-selection-rail',
        )

        expect(
          hierarchySource,
        ).toContain(
          'const showObjectivesInNavigator =\n    false',
        )
      },
    )

    it(
      'uses a two-column Control and Objective layout on wide screens',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          'framework-control-objective-layout',
        )

        expect(
          hierarchySource,
        ).toContain(
          "'minmax(0,1fr) minmax(300px,360px)'",
        )

        expect(
          hierarchySource,
        ).toContain(
          "'(max-width:1199px)'",
        )
      },
    )

    it(
      'keeps the Objective rail independently scrollable and sticky on large screens',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          'framework-objective-selection-scroll',
        )

        expect(
          hierarchySource,
        ).toContain(
          "'calc(100vh - 190px)'",
        )

        expect(
          hierarchySource,
        ).toContain(
          "overflowY:",
        )

        expect(
          hierarchySource,
        ).toContain(
          "'sticky'",
        )
      },
    )

    it(
      'keeps the Objective rail available while an Objective is open',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          'framework-objective-detail-layout',
        )

        const railUses =
          hierarchySource.match(
            /<FrameworkObjectiveSelectionRail/g,
          ) ?? []

        expect(
          railUses.length,
        ).toBeGreaterThanOrEqual(
          2,
        )

        expect(
          hierarchySource,
        ).toContain(
          'selectedObjectiveId={\n                  activeObjectiveId',
        )
      },
    )

    it(
      'stacks the same Objective selector underneath on smaller workspaces',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          'stackObjectiveRail',
        )

        expect(
          hierarchySource,
        ).toContain(
          "? 'minmax(0,1fr)'",
        )

        expect(
          hierarchySource,
        ).toContain(
          "props.stacked\n            ? 'static'",
        )
      },
    )
  },
)