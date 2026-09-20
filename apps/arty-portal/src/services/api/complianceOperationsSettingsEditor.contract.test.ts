import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsSettingsEditor.ts?raw'

describe(
  'Compliance Operations Settings governed editor API contract',
  () => {
    it(
      'uses the section scoped principal selector',
      () => {
        expect(
          source,
        ).toContain(
          '/selectors/principals',
        )
      },
    )

    it(
      'uses the section scoped canonical inventory selector',
      () => {
        expect(
          source,
        ).toContain(
          '/selectors/inventory',
        )
      },
    )

    it(
      'uses the authorized source connection selector',
      () => {
        expect(
          source,
        ).toContain(
          '/selectors/source-connections',
        )
      },
    )

    it(
      'sends optimistic concurrency on settings mutation',
      () => {
        expect(
          source,
        ).toContain(
          'expectedConcurrencyToken',
        )
      },
    )

    it(
      'bounds selector search and result size',
      () => {
        expect(
          source,
        ).toContain(
          '.slice(',
        )

        expect(
          source,
        ).toContain(
          'Math.min(',
        )
      },
    )

    it(
      'does not expose a raw identifier mutation endpoint',
      () => {
        expect(
          source,
        ).not.toContain(
          'rawGuid',
        )

        expect(
          source,
        ).not.toContain(
          'manualGuid',
        )
      },
    )
  },
)