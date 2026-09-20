import {
  describe,
  expect,
  it,
} from 'vitest'

import detailSource
  from './ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'

import pickerSource
  from './ComplianceOperationsChangeReviewRemediationPicker.tsx?raw'

import apiSource
  from '../../../../services/api/complianceOperationsChangeReviews.ts?raw'

const candidateFunctionStart =
  apiSource.indexOf(
    'export async function\n  listComplianceChangeReviewRemediationCandidates(',
  )

const candidateFunction =
  candidateFunctionStart >=
    0
    ? apiSource.slice(
        candidateFunctionStart,
      )
    : ''

describe(
  'Compliance Operations Change Review remediation closure',
  () => {
    it(
      'reads candidates through live decline authority without mutating remediation',
      () => {
        expect(
          candidateFunctionStart,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          candidateFunction,
        ).toContain(
          'authorizeOrganizationMutation(',
        )

        expect(
          candidateFunction,
        ).toContain(
          'P.changeReviewsDecline',
        )

        expect(
          candidateFunction,
        ).toContain(
          'apiClient.get<unknown>(',
        )

        expect(
          candidateFunction,
        ).not.toContain(
          'apiClient.put<unknown>(',
        )

        expect(
          candidateFunction,
        ).not.toContain(
          'apiClient.post<unknown>(',
        )
      },
    )

    it(
      'keeps picker selection local until the governed decline command',
      () => {
        expect(
          pickerSource,
        ).toContain(
          'props.onChange(',
        )

        expect(
          pickerSource,
        ).not.toContain(
          'associateComplianceChangeReviewRemediation',
        )

        expect(
          pickerSource,
        ).not.toContain(
          'apiClient.put',
        )

        expect(
          pickerSource,
        ).not.toContain(
          'apiClient.post',
        )
      },
    )

    it(
      'submits the authorized selected candidate as canonical linked work',
      () => {
        expect(
          detailSource,
        ).toMatch(
          /const remediation\s*=\s*selectedRemediation\s*\?\?\s*overview\.linkedWork/,
        )

        expect(
          detailSource,
        ).toMatch(
          /linkedWorkKind:\s*remediation\.kind/,
        )

        expect(
          detailSource,
        ).toMatch(
          /linkedWorkId:\s*remediation\.id/,
        )

        expect(
          detailSource,
        ).toContain(
          'declineComplianceChangeReview(',
        )
      },
    )

    it(
      'preserves an already-linked remediation when no replacement is selected',
      () => {
        expect(
          detailSource,
        ).toMatch(
          /selectedRemediation\s*\?\?\s*overview\.linkedWork/,
        )

        expect(
          detailSource,
        ).toContain(
          'Leave the picker empty to retain it',
        )
      },
    )

    it(
      'fails closed when decline lacks either a reason or remediation',
      () => {
        expect(
          detailSource,
        ).toMatch(
          /!reason\.trim\(\)/,
        )

        expect(
          detailSource,
        ).toMatch(
          /!selectedRemediation\s*&&\s*!overview\s*\?\.linkedWork/,
        )

        expect(
          detailSource,
        ).toContain(
          'Select an existing remediation record before declining.',
        )
      },
    )

    it(
      'does not expose raw remediation identifier entry',
      () => {
        expect(
          pickerSource,
        ).not.toContain(
          'Remediation ID',
        )

        expect(
          pickerSource,
        ).not.toContain(
          'linkedWorkId',
        )

        expect(
          pickerSource,
        ).toContain(
          'Search existing remediation',
        )
      },
    )

    it(
      'cancels stale candidate reads and binds results to the current request scope',
      () => {
        expect(
          pickerSource,
        ).toContain(
          'new AbortController()',
        )

        expect(
          pickerSource,
        ).toContain(
          'controller.abort()',
        )

        expect(
          pickerSource,
        ).toContain(
          'requestKey',
        )

        expect(
          apiSource,
        ).toContain(
          'assertLiveScope(',
        )
      },
    )
  },
)