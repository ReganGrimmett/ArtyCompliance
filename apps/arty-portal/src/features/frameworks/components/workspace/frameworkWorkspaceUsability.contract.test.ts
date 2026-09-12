import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource
  from './FrameworkWorkspacePage.tsx?raw'

import hierarchySource
  from './drilldown/FrameworkDrilldownHierarchyPanel.tsx?raw'

import nodeSource
  from './drilldown/FrameworkDrilldownNodeDetail.tsx?raw'

describe(
  'Framework workspace usability refinement',
  () => {
    it(
      'collapses the Framework Library after selection and provides explicit restore controls',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'libraryCollapsed',
        )

        expect(
          workspaceSource,
        ).toContain(
          'setLibraryCollapsed',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Collapse Framework Library',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Framework Library',
        )

        expect(
          workspaceSource,
        ).toContain(
          '<MenuOpenRoundedIcon />',
        )
      },
    )

    it(
      'uses the full workspace width when the Framework Library is collapsed',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "libraryCollapsed",
        )

        expect(
          workspaceSource,
        ).toContain(
          "? 'minmax(0,1fr)'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'minmax(240px,300px) minmax(0,1fr)'",
        )
      },
    )

    it(
      'does not present legacy Guidance as canonical Control content',
      () => {
        expect(
          nodeSource,
        ).toContain(
          'STEP238IEA_CANONICAL_CONTROL_READING_SURFACE',
        )

        expect(
          nodeSource,
        ).not.toContain(
          'title="Guidance"',
        )

        expect(
          nodeSource,
        ).toContain(
          'historical Framework Version stores its Discussion narrative',
        )
      },
    )

    it(
      'renders Requirement Discussion and Further Discussion as distinct readable Control sections',
      () => {
        expect(
          nodeSource,
        ).toContain(
          'framework-control-requirement',
        )

        expect(
          nodeSource,
        ).toContain(
          'framework-control-discussion',
        )

        expect(
          nodeSource,
        ).toContain(
          'framework-control-further-discussion',
        )

        expect(
          nodeSource,
        ).toMatch(
          /node\s*\.discussion/,
        )

        expect(
          nodeSource,
        ).toMatch(
          /node\s*\.furtherDiscussion/,
        )
      },
    )

    it(
      'fails visibly when the selected Framework Version lacks reconciled source content',
      () => {
        expect(
          nodeSource,
        ).toContain(
          'framework-control-source-incomplete',
        )

        expect(
          nodeSource,
        ).toContain(
          'official-source Framework Version must be selected or activated',
        )

        expect(
          nodeSource,
        ).toContain(
          'Further Discussion is unavailable in the selected Framework Version',
        )
      },
    )

    it(
      'improves hierarchy flow with persistent readable navigation and level context',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          "'(max-width:980px)'",
        )

        expect(
          hierarchySource,
        ).toContain(
          "'280px minmax(0,1fr)'",
        )

        expect(
          hierarchySource,
        ).toContain(
          'framework-drilldown-context-header',
        )

        expect(
          hierarchySource,
        ).toContain(
          'framework-drilldown-progress',
        )

        expect(
          hierarchySource,
        ).toContain(
          '1. Domain',
        )

        expect(
          hierarchySource,
        ).toContain(
          '2. Control',
        )

        expect(
          hierarchySource,
        ).toContain(
          '3. Objective',
        )
      },
    )
  },
)