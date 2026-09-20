import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsChangeReviewWorkspacePage.tsx?raw'

describe(
  'Compliance Operations Change Review Center workspace contract',
  () => {
    it(
      'uses one persistent server-backed Change Review workspace',
      () => {
        expect(
          source,
        ).toContain(
          'getComplianceOperationsChangeReviews(',
        )
        expect(
          source,
        ).toContain(
          'useSearchParams',
        )
        expect(
          source,
        ).toContain(
          'TablePagination',
        )
        expect(
          source,
        ).toContain(
          'TableSortLabel',
        )
      },
    )

    it(
      'surfaces every canonical queue filter',
      () => {
        for (
          const marker
          of [
            'Search Change Reviews',
            'Status',
            'Category',
            'Assigned to me',
            'Overdue only',
          ]
        ) {
          expect(
            source,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'keeps sorting and pagination server-backed',
      () => {
        for (
          const field
          of [
            "'friendlynumber'",
            "'status'",
            "'category'",
            "'due'",
            "'detected'",
          ]
        ) {
          expect(
            source,
          ).toContain(
            field,
          )
        }

        expect(
          source,
        ).toContain(
          'pageSize:',
        )
      },
    )

    it(
      'renders bulk approval only from row-specific server capabilities',
      () => {
        expect(
          source,
        ).toContain(
          '.canBulkApprove',
        )
        expect(
          source,
        ).toContain(
          "item.status ===\n            'Pending'",
        )
        expect(
          source,
        ).toContain(
          'Approve selected',
        )
      },
    )

    it(
      'hides mutation selection outside an Organization target',
      () => {
        expect(
          source,
        ).toContain(
          "activeScope?.target.kind ===\n    'Organization'",
        )
        expect(
          source,
        ).toContain(
          '{organizationTarget && (',
        )
      },
    )

    it(
      'caps selected bulk approvals at the backend maximum',
      () => {
        expect(
          source,
        ).toContain(
          'next.size >=\n                100',
        )
        expect(
          source,
        ).toContain(
          'next.size <\n            100',
        )
      },
    )

    it(
      'keeps detail navigation URL-state aware and keyboard accessible',
      () => {
        expect(
          source,
        ).toContain(
          'buildComplianceChangeReviewDetailPath(',
        )
        expect(
          source,
        ).toContain(
          'tabIndex={0}',
        )
        expect(
          source,
        ).toContain(
          "event.key ===\n                                    'Enter'",
        )
      },
    )

    it(
      'does not implement client-side post-pagination record filtering',
      () => {
        expect(
          source,
        ).not.toContain(
          'filteredItems',
        )
        expect(
          source,
        ).not.toContain(
          '.filter(item => item.title',
        )
      },
    )
  },
)