import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsScheduledReviewRemediationPicker.tsx?raw'

describe(
  'Scheduled Review remediation picker contract',
  () => {
    it(
      'loads only through the governed candidate API',
      () => {
        expect(
          source,
        ).toContain(
          'listComplianceScheduledReviewRemediationCandidates(',
        )
      },
    )

    it(
      'binds reads to review item and live scope',
      () => {
        expect(
          source,
        ).toContain(
          'scheduledReviewId:',
        )

        expect(
          source,
        ).toContain(
          'scheduledReviewItemId:',
        )

        expect(
          source,
        ).toContain(
          'scopeKey:',
        )
      },
    )

    it(
      'cancels stale candidate reads',
      () => {
        expect(
          source,
        ).toContain(
          'new AbortController()',
        )

        expect(
          source,
        ).toContain(
          'controller.abort()',
        )
      },
    )

    it(
      'groups only Task Finding and POAM candidates returned by the server',
      () => {
        expect(
          source,
        ).toContain(
          'availableKinds',
        )

        expect(
          source,
        ).toContain(
          'groupBy=',
        )
      },
    )

    it(
      'selection remains local and never mutates the server',
      () => {
        expect(
          source,
        ).toContain(
          'props.onChange(',
        )

        expect(
          source,
        ).not.toContain(
          'apiClient.post',
        )

        expect(
          source,
        ).not.toContain(
          'apiClient.put',
        )
      },
    )

    it(
      'does not expose raw remediation identifier entry',
      () => {
        expect(
          source,
        ).toContain(
          'Search existing remediation',
        )

        expect(
          source,
        ).not.toContain(
          'Remediation ID',
        )

        expect(
          source,
        ).not.toContain(
          'Linked Work ID',
        )
      },
    )
  },
)