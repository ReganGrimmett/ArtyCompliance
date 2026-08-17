import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  flattenHierarchy,
} from './frameworkHierarchyModel'

type Node = {
  key: string
  parentKey: string | null
  sortOrder: number
  code: string
}

function flatten(
  nodes: readonly Node[],
) {
  return flattenHierarchy(
    nodes,
    node => node.key,
    node => node.parentKey,
    node => node.sortOrder,
    node => node.code,
  )
}

describe(
  'frameworkHierarchyModel',
  () => {
    it(
      'places CMMC objectives beneath their parent requirement',
      () => {
        const result =
          flatten([
            {
              key: 'objective-b',
              parentKey:
                'requirement',
              sortOrder: 20,
              code: '3.1.1[b]',
            },
            {
              key: 'requirement',
              parentKey: 'family',
              sortOrder: 10,
              code:
                'AC.L2-3.1.1',
            },
            {
              key: 'family',
              parentKey: null,
              sortOrder: 10,
              code: 'AC',
            },
            {
              key: 'objective-a',
              parentKey:
                'requirement',
              sortOrder: 10,
              code: '3.1.1[a]',
            },
          ])

        expect(
          result.map(
            item => [
              item.node.code,
              item.depth,
            ],
          ),
        ).toEqual([
          ['AC', 0],
          ['AC.L2-3.1.1', 1],
          ['3.1.1[a]', 2],
          ['3.1.1[b]', 2],
        ])
      },
    )

    it(
      'keeps children adjacent to their parent',
      () => {
        const result =
          flatten([
            {
              key: 'second',
              parentKey: null,
              sortOrder: 20,
              code: 'B',
            },
            {
              key: 'child',
              parentKey: 'first',
              sortOrder: 10,
              code: 'A[a]',
            },
            {
              key: 'first',
              parentKey: null,
              sortOrder: 10,
              code: 'A',
            },
          ])

        expect(
          result.map(
            item => item.node.key,
          ),
        ).toEqual([
          'first',
          'child',
          'second',
        ])
      },
    )

    it(
      'keeps orphaned historical nodes visible',
      () => {
        const result =
          flatten([
            {
              key: 'orphan',
              parentKey: 'missing',
              sortOrder: 10,
              code: 'X',
            },
          ])

        expect(result).toHaveLength(1)
        expect(result[0].depth).toBe(0)
      },
    )

    it(
      'does not duplicate hierarchy nodes',
      () => {
        const result =
          flatten([
            {
              key: 'root',
              parentKey: null,
              sortOrder: 10,
              code: 'R',
            },
            {
              key: 'child',
              parentKey: 'root',
              sortOrder: 10,
              code: 'R[a]',
            },
          ])

        expect(
          new Set(
            result.map(
              item => item.node.key,
            ),
          ).size,
        ).toBe(2)
      },
    )

    it(
      'does not recurse forever on cyclic historical data',
      () => {
        const result =
          flatten([
            {
              key: 'a',
              parentKey: 'b',
              sortOrder: 10,
              code: 'A',
            },
            {
              key: 'b',
              parentKey: 'a',
              sortOrder: 20,
              code: 'B',
            },
          ])

        expect(result).toHaveLength(2)
      },
    )
  },
)
