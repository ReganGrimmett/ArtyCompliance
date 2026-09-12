import {
  describe,
  expect,
  it,
} from 'vitest'

import nodeSource
  from './drilldown/FrameworkDrilldownNodeDetail.tsx?raw'

describe(
  'Framework canonical content compatibility',
  () => {
    it(
      'maps historical CMMC Guidance to the Discussion presentation when canonical Discussion is absent',
      () => {
        expect(
          nodeSource,
        ).toContain(
          'STEP238IFD_LEGACY_CMMC_DISCUSSION_COMPATIBILITY',
        )

        expect(
          nodeSource,
        ).toContain(
          'usingLegacyGuidanceForDiscussion',
        )

        expect(
          nodeSource,
        ).toContain(
          'controlDiscussion',
        )

        expect(
          nodeSource,
        ).toMatch(
          /node\s*\.guidance/,
        )

        expect(
          nodeSource,
        ).toContain(
          'value={\n                  controlDiscussion',
        )
      },
    )

    it(
      'never uses Guidance as a fallback for Further Discussion',
      () => {
        expect(
          nodeSource,
        ).toMatch(
          /node\s*\.furtherDiscussion/,
        )

        expect(
          nodeSource,
        ).not.toMatch(
          /furtherDiscussion[\s\S]{0,180}node\s*\.guidance/,
        )
      },
    )

    it(
      'opens Discussion and Further Discussion by default for immediate reading',
      () => {
        expect(
          nodeSource,
        ).toContain(
          'defaultExpanded={\n        props.defaultExpanded',
        )

        const defaults =
          nodeSource.match(
            /defaultExpanded\s*\/>/g,
          ) ?? []

        expect(
          defaults.length,
        ).toBeGreaterThanOrEqual(
          2,
        )
      },
    )
  },
)