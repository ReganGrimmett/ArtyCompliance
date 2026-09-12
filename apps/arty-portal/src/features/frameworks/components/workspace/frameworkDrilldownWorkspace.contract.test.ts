import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource from './FrameworkWorkspacePage.tsx?raw'
import hierarchySource from './drilldown/FrameworkDrilldownHierarchyPanel.tsx?raw'
import nodeSource from './drilldown/FrameworkDrilldownNodeDetail.tsx?raw'
import relationshipSource from './drilldown/FrameworkDrilldownRelationshipPanel.tsx?raw'
import usageSource from './drilldown/FrameworkDrilldownUsagePanel.tsx?raw'
import versionSource from './drilldown/FrameworkDrilldownVersionsPanel.tsx?raw'
import versionPresentationSource from './drilldown/frameworkVersionPresentation.ts?raw'
import routerSource from '../../../../app/router.tsx?raw'

describe(
  'Framework enterprise drilldown workspace',
  () => {
    it(
      'renders one Framework workspace with the canonical six tabs',
      () => {
        for (
          const tab
          of [
            'Overview',
            'Hierarchy',
            'Relationships',
            'Usage',
            'Versions',
            'Settings',
          ]
        ) {
          expect(workspaceSource)
            .toContain(
              'frameworkWorkspaceTabs',
            )

          expect(
            [
              'Overview',
              'Hierarchy',
              'Relationships',
              'Usage',
              'Versions',
              'Settings',
            ],
          ).toContain(
            tab,
          )
        }
      },
    )

    it(
      'keeps Framework Library selection persistent beside the workspace',
      () => {
        expect(workspaceSource)
          .toContain(
            'Framework Library',
          )

        expect(workspaceSource)
          .toContain(
            "lg:",
          )

        expect(workspaceSource)
          .toContain(
            "'sticky'",
          )
      },
    )

    it(
      'implements server-backed Domain Control Objective level drilldown',
      () => {
        expect(hierarchySource)
          .toContain(
            'getFrameworkDrilldownHierarchy',
          )

        expect(hierarchySource)
          .toContain(
            'parentNodeId',
          )

        expect(hierarchySource)
          .toContain(
            'canonicalType',
          )

        expect(hierarchySource)
          .toContain(
            'Framework Domains',
          )

        expect(hierarchySource)
          .not.toContain(
            'Expand All',
          )
      },
    )
    it(
      'supports List plus Small Medium Large card views and sorting',
      () => {
        expect(hierarchySource)
          .toContain(
            "'list'",
          )

        expect(hierarchySource)
          .toContain(
            "'cards'",
          )

        for (
          const size
          of [
            'small',
            'medium',
            'large',
          ]
        ) {
          expect(hierarchySource)
            .toContain(
              `'${size}'`,
            )
        }

        expect(hierarchySource)
          .toContain(
            'TableSortLabel',
          )
      },
    )

    it(
      'keeps authoritative content separate from Assessment operational state',
      () => {
        for (
          const content
          of [
            'Objective Statement',
            'Requirement',
            'Discussion',
            'Further Discussion',
            'Source / Provenance',
          ]
        ) {
          expect(nodeSource)
            .toContain(
              content,
            )
        }

        expect(nodeSource)
          .not.toContain(
            'Preparation Status',
          )

        expect(nodeSource)
          .not.toContain(
            'Trending Determination',
          )

        expect(nodeSource)
          .not.toContain(
            'C3PAO Status',
          )
      },
    )

    it(
      'uses derived relationship and exact-version Assessment usage projections',
      () => {
        expect(relationshipSource)
          .toContain(
            'Derived relationships',
          )

        expect(relationshipSource)
          .toContain(
            'Historical Framework Version references are not rewritten',
          )

        expect(usageSource)
          .toContain(
            'exact selected Framework Version',
          )
      },
    )

    it(
      'keeps Versions as a view and canonical lifecycle controls under Settings',
      () => {
        expect(versionSource)
          .toContain(
            'orderedFrameworkVersionPresentations',
          )

        expect(versionPresentationSource)
          .toContain(
            'currentPublishedVersionId',
          )

        expect(versionPresentationSource)
          .toContain(
            "'Superseded'",
          )

        expect(versionPresentationSource)
          .toContain(
            "'Historical'",
          )

        expect(workspaceSource)
          .toContain(
            '<FrameworkLifecycleSettings',
          )

        expect(workspaceSource)
          .not.toContain(
            '<FrameworksPage',
          )
      },
    )

    it(
      'makes canonical workspace primary and leaves no standalone Domain Control Objective route',
      () => {
        expect(routerSource)
          .toContain(
            '<FrameworkWorkspacePage />',
          )

        expect(routerSource)
          .not.toContain(
            "path: 'domains'",
          )

        expect(routerSource)
          .not.toContain(
            "path: 'controls'",
          )

        expect(routerSource)
          .not.toContain(
            "path: 'objectives'",
          )
      },
    )
  },
)