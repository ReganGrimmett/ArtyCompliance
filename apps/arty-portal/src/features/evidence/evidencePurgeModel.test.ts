import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  canExecuteEvidencePurge,
} from './evidenceModel'

describe(
  'evidence purge presentation model',
  () => {
    it(
      'requires retention-management permission',
      () => {
        expect(
          canExecuteEvidencePurge(
            false,
            true,
          ),
        ).toBe(false)
      },
    )

    it(
      'requires server-approved purge eligibility',
      () => {
        expect(
          canExecuteEvidencePurge(
            true,
            false,
          ),
        ).toBe(false)

        expect(
          canExecuteEvidencePurge(
            true,
            true,
          ),
        ).toBe(true)
      },
    )
  },
)
