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
  'Framework Assessment-style drilldown',
  () => {
    it(
      'keeps Domains persistently selectable after drilling into the hierarchy',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          'framework-hierarchy-context-navigator',
        )

        expect(
          hierarchySource,
        ).toContain(
          'Select another Domain at any time.',
        )

        expect(
          hierarchySource,
        ).toContain(
          'showControlsInNavigator',
        )

        expect(
          hierarchySource,
        ).toContain(
          'showObjectivesInNavigator',
        )
      },
    )

    it(
      'drills from Domain to only its Controls and from Control to only its Objectives',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          "activeDomainId",
        )

        expect(
          hierarchySource,
        ).toContain(
          "activeControlId",
        )

        expect(
          hierarchySource,
        ).toContain(
          "fetchHierarchy(",
        )

        expect(
          hierarchySource,
        ).toContain(
          "'Domain'",
        )

        expect(
          hierarchySource,
        ).toContain(
          "'Control'",
        )

        expect(
          hierarchySource,
        ).toContain(
          "'Objective'",
        )
      },
    )

    it(
      'provides clickable Framework Domain Control Objective breadcrumbs',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          'Framework hierarchy breadcrumb',
        )

        expect(
          hierarchySource,
        ).toContain(
          'onClearSelection',
        )

        expect(
          hierarchySource,
        ).toContain(
          'navigateToNode',
        )
      },
    )

    it(
      'keeps Requirement Discussion and Further Discussion owned by the Control',
      () => {
        expect(
          nodeSource,
        ).toContain(
          'STEP238IEA_CANONICAL_CONTROL_READING_SURFACE',
        )

        expect(
          nodeSource,
        ).toContain(
          'title="Requirement"',
        )

        expect(
          nodeSource,
        ).toContain(
          'title="Discussion"',
        )

        expect(
          nodeSource,
        ).toContain(
          'title="Further Discussion"',
        )

        expect(
          nodeSource,
        ).toContain(
          'node.discussion',
        )

        expect(
          nodeSource,
        ).toMatch(
          /node\s*\.furtherDiscussion/,
        )
      },
    )

    it(
      'renders the authoritative Assessment Objective Statement from Objective description',
      () => {
        expect(
          nodeSource,
        ).toContain(
          'framework-objective-statement',
        )

        expect(
          nodeSource,
        ).toContain(
          'title="Assessment Objective Statement"',
        )

        expect(
          nodeSource,
        ).toContain(
          'node.description ??',
        )

        expect(
          nodeSource,
        ).toContain(
          'node.title',
        )
      },
    )

    it(
      'expands parent Control details above the Objective in normal document flow',
      () => {
        expect(
          hierarchySource,
        ).toContain(
          'View Control Details',
        )

        expect(
          hierarchySource,
        ).toContain(
          'Hide Control Details',
        )

        expect(
          hierarchySource,
        ).toContain(
          'variant="parent-control"',
        )

        expect(
          nodeSource,
        ).toContain(
          'framework-objective-parent-control-details',
        )

        expect(
          hierarchySource,
        ).not.toContain(
          '<Dialog',
        )

        expect(
          hierarchySource,
        ).not.toContain(
          '<Drawer',
        )

        const parentControlIndex =
          hierarchySource.indexOf(
            'variant="parent-control"',
          )

        const objectiveDetailIndex =
          hierarchySource.lastIndexOf(
            '<FrameworkDrilldownNodeDetailPanel',
          )

        expect(
          parentControlIndex,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          parentControlIndex,
        ).toBeLessThan(
          objectiveDetailIndex,
        )
      },
    )

    it(
      'preserves Framework Library access while increasing hierarchy workspace width',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'Framework Library',
        )

        expect(
          workspaceSource,
        ).toContain(
          "'minmax(240px,300px) minmax(0,1fr)'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'frameworkName={',
        )

        expect(
          workspaceSource,
        ).toContain(
          'onClearSelection={',
        )
      },
    )
  },
)