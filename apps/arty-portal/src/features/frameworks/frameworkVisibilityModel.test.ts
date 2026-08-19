import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  flattenHierarchy,
} from './frameworkHierarchyModel'

import {
  visibleHierarchyEntries,
} from './frameworkVisibilityModel'

type Node = {
  key: string
  parentKey: string | null
  sortOrder: number
  code: string
}

function hierarchy(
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

function visible(
  nodes: readonly Node[],
  expanded:
    readonly string[] = [],
) {
  return visibleHierarchyEntries(
    hierarchy(nodes),
    new Set(expanded),
    node => node.key,
  )
}

describe(
  'frameworkVisibilityModel',
  () => {
    const nodes: Node[] = [
      {
        key: 'family',
        parentKey: null,
        sortOrder: 1,
        code: 'AC',
      },
      {
        key: 'requirement',
        parentKey: 'family',
        sortOrder: 1,
        code: 'AC.L2-3.1.1',
      },
      {
        key: 'objective-a',
        parentKey: 'requirement',
        sortOrder: 1,
        code: '3.1.1[a]',
      },
      {
        key: 'objective-b',
        parentKey: 'requirement',
        sortOrder: 2,
        code: '3.1.1[b]',
      },
    ]

    it(
      'shows roots initially',
      () => {
        expect(
          visible(nodes).map(
            item => item.node.key,
          ),
        ).toEqual([
          'family',
        ])
      },
    )

    it(
      'shows requirements when family is expanded',
      () => {
        expect(
          visible(
            nodes,
            ['family'],
          ).map(
            item => item.node.key,
          ),
        ).toEqual([
          'family',
          'requirement',
        ])
      },
    )

    it(
      'shows objectives when requirement is expanded',
      () => {
        expect(
          visible(
            nodes,
            [
              'family',
              'requirement',
            ],
          ).map(
            item => item.node.code,
          ),
        ).toEqual([
          'AC',
          'AC.L2-3.1.1',
          '3.1.1[a]',
          '3.1.1[b]',
        ])
      },
    )

    it(
      'hides descendants when ancestor is collapsed',
      () => {
        expect(
          visible(
            nodes,
            ['requirement'],
          ).map(
            item => item.node.key,
          ),
        ).toEqual([
          'family',
        ])
      },
    )

    it(
      'bounds initial CMMC Level 2 rendering',
      () => {
        const large:
          Node[] = []

        for (
          let family = 0;
          family < 14;
          family += 1
        ) {
          large.push({
            key:
              `family-${family}`,
            parentKey: null,
            sortOrder: family,
            code:
              `F-${family}`,
          })
        }

        for (
          let requirement = 0;
          requirement < 110;
          requirement += 1
        ) {
          large.push({
            key:
              `requirement-${requirement}`,
            parentKey:
              `family-${
                requirement % 14
              }`,
            sortOrder:
              requirement,
            code:
              `R-${requirement}`,
          })
        }

        for (
          let objective = 0;
          objective < 320;
          objective += 1
        ) {
          large.push({
            key:
              `objective-${objective}`,
            parentKey:
              `requirement-${
                objective % 110
              }`,
            sortOrder:
              objective,
            code:
              `O-${objective}`,
          })
        }

        expect(
          large.length,
        ).toBe(444)

        expect(
          visible(large).length,
        ).toBe(14)
      },
    )
  },
)
