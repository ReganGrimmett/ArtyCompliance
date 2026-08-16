import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  assessmentEvidencePath,
  formatEvidenceBytes,
  lifecycleActions,
  shortSha256,
} from './evidenceModel'

describe(
  'assessment evidence model',
  () => {
    it(
      'builds the canonical assessment evidence path',
      () => {
        expect(
          assessmentEvidencePath(
            'assessment-1',
          ),
        ).toBe(
          '/assessments/assessment-1/evidence',
        )
      },
    )

    it(
      'requires review before finalization when QA is enabled',
      () => {
        expect(
          lifecycleActions(
            'Pending',
            true,
          ),
        ).toEqual([
          'review',
        ])
      },
    )

    it(
      'permits direct finalization from Pending when QA is disabled',
      () => {
        expect(
          lifecycleActions(
            'Pending',
            false,
          ),
        ).toEqual([
          'review',
          'finalize',
        ])
      },
    )

    it(
      'exposes reviewer decisions only while evidence is in review',
      () => {
        expect(
          lifecycleActions(
            'InReview',
            true,
          ),
        ).toEqual([
          'request-changes',
          'reject',
          'approve',
        ])
      },
    )

    it(
      'does not permit rejected evidence to bypass back into finalization',
      () => {
        expect(
          lifecycleActions(
            'Rejected',
            false,
          ),
        ).toEqual([
          'review',
        ])
      },
    )

    it(
      'keeps finalized evidence immutable',
      () => {
        expect(
          lifecycleActions(
            'Finalized',
            false,
          ),
        ).toEqual([])
      },
    )

    it(
      'formats immutable evidence identity without exposing oversized values',
      () => {
        expect(
          formatEvidenceBytes(
            1048576,
          ),
        ).toBe('1.0 MB')

        expect(
          shortSha256(
            'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
          ),
        ).toBe(
          'aaaaaaaaaaaa...aaaaaaaa',
        )
      },
    )
  },
)
