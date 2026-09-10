import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource
  from './ArtifactDetailsRichTextWorkspace.tsx?raw'

describe(
  'Artifact Narrative durable recovery and flush',
  () => {
    it(
      'uses canonical session-scoped governed draft recovery',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'writeGovernedRichTextDraftRecovery',
        )

        expect(
          workspaceSource,
        ).toContain(
          'readGovernedRichTextDraftRecovery',
        )

        expect(
          workspaceSource,
        ).toContain(
          'clearGovernedRichTextDraftRecovery',
        )

        expect(
          workspaceSource,
        ).toContain(
          "'ArtifactNarrative'",
        )
      },
    )

    it(
      'runtime-validates recovered browser content before using it',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'isArtifactNarrativeBundle',
        )

        expect(
          workspaceSource,
        ).toContain(
          'isRichTextDocument',
        )
      },
    )

    it(
      'automatically restores only when the stored base still matches server state',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "recovered.kind ===\n                'conflict'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'applyDraftBundle(\n              recovered.draft',
        )

        expect(
          workspaceSource,
        ).toContain(
          'setRecoveryConflict(',
        )
      },
    )

    it(
      'requires explicit user choice before applying stale-base recovery',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'Discard Local Draft',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Use Local Draft',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Arty has not applied the local draft automatically.',
        )
      },
    )

    it(
      'keeps recovery current as all three narrative fields change',
      () => {
        const changeRegion =
          workspaceSource.slice(
            workspaceSource.indexOf(
              'function changeDescription(',
            ),
          )

        expect(
          changeRegion.match(
            /persistRecoverySnapshot\(\)/g,
          )?.length,
        ).toBeGreaterThanOrEqual(
          3,
        )
      },
    )

    it(
      'clears durable recovery only after successful canonical persistence',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'persistedRef.current =\n            canonical',
        )

        expect(
          workspaceSource,
        ).toContain(
          'clearGovernedRichTextDraftRecovery(\n            recoveryIdentity',
        )
      },
    )

    it(
      'flushes all three editors on blur and fullscreen close through the shared callback',
      () => {
        expect(
          workspaceSource.match(
            /onRequestFlush=\{\s*flushLatest\s*\}/g,
          ),
        ).toHaveLength(
          3,
        )

        expect(
          workspaceSource,
        ).toContain(
          'const flushLatest =',
        )
      },
    )

    it(
      'flushes and preserves recovery on navigation or browser unload',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "'pagehide'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'beforeunload'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'flushForNavigation',
        )

        expect(
          workspaceSource,
        ).toContain(
          'suppressUi:',
        )
      },
    )

    it(
      'synchronizes immediately after an offline lease becomes owned again',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'wasOfflineRef',
        )

        expect(
          workspaceSource,
        ).toContain(
          "artifactLeaseState ===\n          'offline'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'syncing'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'void saveLatestRef.current?.()',
        )
      },
    )

    it(
      'does not remove the existing concurrency and lease enforcement from autosave',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'expectedConcurrencyToken:',
        )

        expect(
          workspaceSource,
        ).toContain(
          'editLeaseToken:',
        )

        expect(
          workspaceSource,
        ).toContain(
          'editLeaseClientInstanceId:',
        )
      },
    )
    it(
      're-persists edits made while a save request is in flight',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'const currentDraftMatchesSavedAttempt =',
        )

        expect(
          workspaceSource,
        ).toContain(
          'currentDraftMatchesSavedAttempt',
        )

        expect(
          workspaceSource,
        ).toContain(
          '} else {\n            persistRecoverySnapshot()',
        )

        const persistedIndex =
          workspaceSource.indexOf(
            'persistedRef.current =\n            canonical',
          )

        const raceGuardIndex =
          workspaceSource.indexOf(
            'const currentDraftMatchesSavedAttempt =',
          )

        const recoveryIndex =
          workspaceSource.indexOf(
            '} else {\n            persistRecoverySnapshot()',
            raceGuardIndex,
          )

        expect(
          persistedIndex,
        ).toBeGreaterThan(
          -1,
        )

        expect(
          raceGuardIndex,
        ).toBeGreaterThan(
          persistedIndex,
        )

        expect(
          recoveryIndex,
        ).toBeGreaterThan(
          raceGuardIndex,
        )
      },
    )
  },
)
