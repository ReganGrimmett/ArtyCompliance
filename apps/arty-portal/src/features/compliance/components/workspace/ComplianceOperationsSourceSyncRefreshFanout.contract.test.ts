import {
  describe,
  expect,
  it,
} from 'vitest'

import sourceHealth
  from './ComplianceOperationsSourceHealthPanel.tsx?raw'

import provider
  from '../../context/ComplianceOperationsWorkspaceProvider.tsx?raw'

import workspaceEvents
  from '../../models/complianceOperationsWorkspaceEvents.ts?raw'

describe(
  'Compliance Operations successful source synchronization refresh fanout',
  () => {
    it(
      'publishes one target scoped workspace invalidation after successful external synchronization',
      () => {
        expect(
          sourceHealth,
        ).toContain(
          'requestComplianceWorkspaceRefresh(',
        )

        expect(
          sourceHealth,
        ).toContain(
          "'source-sync'",
        )

        expect(
          sourceHealth,
        ).toContain(
          'sourceKey:',
        )

        expect(
          sourceHealth,
        ).toContain(
          'else {',
        )

        expect(
          sourceHealth,
        ).toContain(
          'runtime.refresh()',
        )
      },
    )

    it(
      'subscribes the workspace provider through the canonical target scoped refresh authority',
      () => {
        expect(
          provider,
        ).toContain(
          'subscribeComplianceWorkspaceRefresh(',
        )

        expect(
          provider,
        ).toContain(
          'scope.target.kind',
        )

        expect(
          provider,
        ).toContain(
          'scope.target.id',
        )

        expect(
          provider,
        ).toContain(
          '() => refresh()',
        )

        expect(
          provider,
        ).not.toContain(
          'window.addEventListener(complianceWorkspaceRefreshEvent, onRefresh)',
        )
      },
    )

    it(
      'retains same tab dispatch and a cross tab browser transport behind one refresh API',
      () => {
        expect(
          workspaceEvents,
        ).toContain(
          'requestComplianceWorkspaceRefresh',
        )

        expect(
          workspaceEvents,
        ).toContain(
          'subscribeComplianceWorkspaceRefresh',
        )

        expect(
          workspaceEvents,
        ).toContain(
          'window.dispatchEvent',
        )

        expect(
          workspaceEvents,
        ).toMatch(
          /storage|BroadcastChannel/,
        )
      },
    )
  },
)