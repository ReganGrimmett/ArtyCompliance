import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource from './frameworks.ts?raw'

describe(
  'Framework drilldown API client contract',
  () => {
    it(
      'preserves the legacy full-version API',
      () => {
        expect(apiSource)
          .toContain(
            'getFrameworkVersion',
          )

        expect(apiSource)
          .toContain(
            '/versions/${versionId}`',
          )

        expect(apiSource)
          .toContain(
            'nodes: FrameworkNode[]',
          )
      },
    )

    it(
      'defines the read-only drilldown routes',
      () => {
        for (
          const route
          of [
            '/workspace',
            '/hierarchy',
            '/nodes/${nodeId}',
            '/relationships',
            '/usage',
          ]
        ) {
          expect(apiSource)
            .toContain(
              route,
            )
        }
      },
    )

    it(
      'supports server-side hierarchy search sort and paging',
      () => {
        for (
          const field
          of [
            'searchAll',
            'search:',
            'canonicalType',
            'sortBy',
            'sortDirection',
            'page:',
            'pageSize',
          ]
        ) {
          expect(apiSource)
            .toContain(
              field,
            )
        }
      },
    )

    it(
      'exposes exact source provenance fields',
      () => {
        for (
          const field
          of [
            'discussion:',
            'furtherDiscussion:',
            'sourceDocument:',
            'sourceVersion:',
            'sourcePublication:',
            'sourceUrl:',
            'sourceSha256:',
            'sourceReference:',
            'objectiveSourcePage:',
          ]
        ) {
          expect(apiSource)
            .toContain(
              field,
            )
        }
      },
    )

    it(
      'uses stable logical identity for node-scoped relationships and usage',
      () => {
        expect(apiSource)
          .toContain(
            'logicalNodeId',
          )

        expect(apiSource)
          .toContain(
            'FrameworkDrilldownRelationshipSummary',
          )

        expect(apiSource)
          .toContain(
            'FrameworkDrilldownUsageResponse',
          )
      },
    )
  },
)