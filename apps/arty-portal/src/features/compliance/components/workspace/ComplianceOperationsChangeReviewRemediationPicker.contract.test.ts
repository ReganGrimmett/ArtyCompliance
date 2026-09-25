import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsChangeReviewRemediationPicker.tsx?raw'

describe(
  'Compliance Operations Change Review remediation picker contract',
  () => {
    it(
      'uses the canonical remediation candidate API',
      () => {
        expect(
          source,
        ).toContain(
          'listComplianceChangeReviewRemediationCandidates',
        )
      },
    )

    it(
      'never exposes raw remediation identifier entry',
      () => {
        expect(
          source,
        ).not.toContain(
          'Remediation ID',
        )

        expect(
          source,
        ).not.toContain(
          'linkedWorkId',
        )
      },
    )

    it(
      'uses bounded server search',
      () => {
        expect(
          source,
        ).toContain(
          'value.slice(',
        )

        expect(
          source,
        ).toContain(
          '200',
        )

        expect(
          source,
        ).toContain(
          'take:',
        )
      },
    )

    it(
      'groups candidates by canonical remediation kind',
      () => {
        expect(
          source,
        ).toContain(
          'groupBy={',
        )

        expect(
          source,
        ).toContain(
          'option.kind',
        )
      },
    )

    it(
      'surfaces domain visibility restrictions',
      () => {
        expect(
          source,
        ).toContain(
          'No existing remediation domains are visible under your current Task, Finding, and POA&amp;M permissions.',
        )
      },
    )

    it(
      'aborts stale candidate reads',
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

        expect(
          source,
        ).toContain(
          'requestKey',
        )
      },
    )
  },
)