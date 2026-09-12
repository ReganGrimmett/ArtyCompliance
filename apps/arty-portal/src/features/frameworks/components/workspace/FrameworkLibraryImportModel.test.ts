import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  frameworkImportTemplate,
  parseFrameworkImportText,
} from './FrameworkLibraryImportModel'

describe(
  'Framework Library import model',
  () => {
    it(
      'parses the governed template',
      () => {
        const parsed =
          parseFrameworkImportText(
            JSON.stringify(
              frameworkImportTemplate,
            ),
          )

        expect(
          parsed.code,
        ).toBe(
          'CUSTOM-FRAMEWORK',
        )

        expect(
          parsed.nodes,
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'defaults optional scoring to no scoring',
      () => {
        const parsed =
          parseFrameworkImportText(
            JSON.stringify({
              code:
                'CUSTOM-1',
              name:
                'Custom One',
              versionLabel:
                '1.0',
              revision:
                '1',
              nodes: [
                {
                  key:
                    'c1',
                  canonicalType:
                    'Requirement',
                  displayType:
                    'Control',
                  code:
                    'C1',
                  title:
                    'Control One',
                },
              ],
            }),
          )

        expect(
          parsed.scoringProfile,
        ).toBeNull()

        expect(
          parsed.nodes[0]
            .rollupFromChildren,
        ).toBe(
          true,
        )
      },
    )

    it(
      'rejects invalid JSON',
      () => {
        expect(
          () =>
            parseFrameworkImportText(
              '{nope',
            ),
        ).toThrow(
          'not valid JSON',
        )
      },
    )

    it(
      'rejects imports without hierarchy nodes',
      () => {
        expect(
          () =>
            parseFrameworkImportText(
              JSON.stringify({
                code:
                  'EMPTY',
                name:
                  'Empty',
                versionLabel:
                  '1.0',
                revision:
                  '1',
                nodes:
                  [],
              }),
            ),
        ).toThrow(
          'at least one hierarchy node',
        )
      },
    )

    it(
      'preserves scoring rules and serializes terminology objects',
      () => {
        const parsed =
          parseFrameworkImportText(
            JSON.stringify({
              code:
                'SCORED',
              name:
                'Scored Framework',
              versionLabel:
                '1.0',
              revision:
                '1',
              terminologyJson: {
                control:
                  'Requirement',
              },
              nodes: [
                {
                  key:
                    'c1',
                  canonicalType:
                    'Requirement',
                  displayType:
                    'Control',
                  code:
                    'C1',
                  title:
                    'Control One',
                  isScoreBearing:
                    true,
                },
              ],
              scoringProfile: {
                name:
                  'Scoring',
                method:
                  'Additive',
                initialScore:
                  10,
                rules: [
                  {
                    nodeKey:
                      'c1',
                    notMetDelta:
                      -1,
                  },
                ],
              },
            }),
          )

        expect(
          parsed.terminologyJson,
        ).toContain(
          '"control":"Requirement"',
        )

        expect(
          parsed.scoringProfile
            ?.rules[0]
            .notMetDelta,
        ).toBe(
          -1,
        )
      },
    )
  },
)