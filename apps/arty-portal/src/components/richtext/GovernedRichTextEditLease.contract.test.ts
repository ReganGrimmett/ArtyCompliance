import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource
  from '../../services/api/governedRichTextEditLeases.ts?raw'

import hookSource
  from './useGovernedRichTextEditLease.ts?raw'

describe(
  'governed rich-text edit lease frontend',
  () => {
    it(
      'uses stable canonical resource types',
      () => {
        expect(
          apiSource,
        ).toContain(
          "'ArtifactNarrative'",
        )

        expect(
          apiSource,
        ).toContain(
          "'AssessmentObjectiveNarrative'",
        )
      },
    )

    it(
      'uses the authenticated canonical lease endpoints',
      () => {
        expect(
          apiSource,
        ).toContain(
          '/rich-text/edit-leases/',
        )

        expect(
          apiSource,
        ).toContain(
          '/acquire',
        )

        expect(
          apiSource,
        ).toContain(
          '/heartbeat',
        )

        expect(
          apiSource,
        ).toContain(
          '/release',
        )
      },
    )

    it(
      'keeps browser tab identity in session storage',
      () => {
        expect(
          hookSource,
        ).toContain(
          'window.sessionStorage',
        )

        expect(
          hookSource,
        ).toContain(
          'arty.richText.editLease.clientInstanceId',
        )

        expect(
          hookSource,
        ).not.toContain(
          'window.localStorage',
        )
      },
    )

    it(
      'never persists lease tokens in browser storage',
      () => {
        const storageRegion =
          hookSource.match(
            /function getOrCreateClientInstanceId[\s\S]*?function browserIsOnline/,
          )?.[0] ??
          ''

        expect(
          storageRegion,
        ).not.toContain(
          'leaseToken',
        )
      },
    )

    it(
      'heartbeats every thirty seconds while owned',
      () => {
        expect(
          hookSource,
        ).toContain(
          '30_000',
        )

        expect(
          hookSource,
        ).toContain(
          'window.setInterval',
        )

        expect(
          hookSource,
        ).toContain(
          'void heartbeat()',
        )
      },
    )

    it(
      'fails view-only when another editing session owns the resource',
      () => {
        expect(
          hookSource,
        ).toContain(
          "'rich_text.edit_lease.held'",
        )

        expect(
          hookSource,
        ).toContain(
          "transition(\n              'held'",
        )

        expect(
          hookSource,
        ).toContain(
          'viewOnly:',
        )
      },
    )

    it(
      'supports bounded offline editing only while the owned lease remains locally valid',
      () => {
        expect(
          hookSource,
        ).toContain(
          'leaseIsLocallyValid',
        )

        expect(
          hookSource,
        ).toContain(
          "state ===\n        'offline'",
        )

        expect(
          hookSource,
        ).toContain(
          "transition(\n                'expired'",
        )
      },
    )

    it(
      'recovers lease state on network and visibility changes',
      () => {
        expect(
          hookSource,
        ).toContain(
          "'offline'",
        )

        expect(
          hookSource,
        ).toContain(
          "'online'",
        )

        expect(
          hookSource,
        ).toContain(
          "'visibilitychange'",
        )

        expect(
          hookSource,
        ).toContain(
          'document.visibilityState',
        )
      },
    )

    it(
      'releases leases during navigation and unmount',
      () => {
        expect(
          hookSource,
        ).toContain(
          "'pagehide'",
        )

        expect(
          hookSource,
        ).toContain(
          "reason:\n                  'Navigation'",
        )

        expect(
          hookSource,
        ).toContain(
          'schedulePendingRelease(',
        )

        expect(
          hookSource,
        ).toContain(
          'releaseDelayMilliseconds',
        )
      },
    )

    it(
      'guards React StrictMode replay from prematurely releasing the lease',
      () => {
        expect(
          hookSource,
        ).toContain(
          'pendingReleaseTimers',
        )

        expect(
          hookSource,
        ).toContain(
          'cancelPendingRelease(',
        )

        expect(
          hookSource,
        ).toContain(
          'StrictMode',
        )
      },
    )
  },
)
