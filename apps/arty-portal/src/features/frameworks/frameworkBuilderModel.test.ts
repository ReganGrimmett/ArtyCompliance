import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  createFrameworkNode,
  emptyScoringProfile,
  reconcileScoringRules,
  removeNode,
  validateDraft,
} from './frameworkBuilderModel'

describe(
  'frameworkBuilderModel',
  () => {
    it(
      'creates ordered framework nodes',
      () => {
        const first =
          createFrameworkNode([])

        first.key = 'AC'
        first.code = 'AC'
        first.title =
          'Access Control'

        const second =
          createFrameworkNode(
            [first],
            'AC',
          )

        expect(
          second.parentKey,
        ).toBe('AC')

        expect(
          second.sortOrder,
        ).toBeGreaterThan(
          first.sortOrder,
        )
      },
    )

    it(
      'does not delete a parent with children',
      () => {
        const parent =
          createFrameworkNode([])

        parent.key = 'AC'
        parent.code = 'AC'
        parent.title = 'AC'

        const child =
          createFrameworkNode(
            [parent],
            'AC',
          )

        child.key = 'AC.1'
        child.code = 'AC.1'
        child.title = 'AC.1'

        expect(
          () =>
            removeNode(
              [parent, child],
              'AC',
            ),
        ).toThrow(
          /re-parent child nodes/i,
        )
      },
    )

    it(
      'reconciles rules only for score-bearing nodes',
      () => {
        const scored =
          createFrameworkNode([])

        scored.key = 'A'
        scored.code = 'A'
        scored.title = 'A'
        scored.isScoreBearing = true

        const unscored =
          createFrameworkNode(
            [scored],
          )

        unscored.key = 'B'
        unscored.code = 'B'
        unscored.title = 'B'

        const rules =
          reconcileScoringRules(
            [scored, unscored],
            [],
          )

        expect(rules).toHaveLength(1)
        expect(rules[0].nodeKey)
          .toBe('A')
      },
    )

    it(
      'rejects duplicate node keys',
      () => {
        const node =
          createFrameworkNode([])

        node.key = 'AC'
        node.code = 'AC'
        node.title = 'AC'

        const duplicate = {
          ...node,
          sortOrder: 20,
        }

        const errors =
          validateDraft({
            expectedConcurrencyToken:
              crypto.randomUUID(),
            versionLabel: '1.0',
            revision: '1',
            level: null,
            profile: null,
            terminologyJson: null,
            nodes: [
              node,
              duplicate,
            ],
            scoringProfile:
              emptyScoringProfile(),
          })

        expect(
          errors.some(
            error =>
              error.includes(
                'must be unique',
              ),
          ),
        ).toBe(true)
      },
    )
  },
)