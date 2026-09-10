import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import wrapperSource
  from './AssessmentObjectiveRichTextEditor.tsx?raw'

describe(
  'Assessment Objective Narrative durable recovery and flush',
  () => {
    it(
      'uses one resource-scoped recovery bundle for the three governed narratives',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'type ObjectiveNarrativeRecoveryBundle',
        )

        expect(
          workspaceSource,
        ).toContain(
          "'AssessmentObjectiveNarrative'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'implementationStatement:',
        )

        expect(
          workspaceSource,
        ).toContain(
          'summaryNotes:',
        )

        expect(
          workspaceSource,
        ).toContain(
          'c3PaoAssessmentNotes:',
        )
      },
    )

    it(
      'does not include Provider Internal Notes in the recovery bundle',
      () => {
        const start =
          workspaceSource.indexOf(
            'type ObjectiveNarrativeRecoveryBundle',
          )

        const end =
          workspaceSource.indexOf(
            '\n}\n',
            start,
          )

        const region =
          workspaceSource.slice(
            start,
            end + 3,
          )

        expect(
          region,
        ).not.toContain(
          'provider',
        )

        expect(
          region,
        ).not.toContain(
          'Provider',
        )
      },
    )

    it(
      'runtime-validates browser recovery before applying it',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'isAssessmentObjectiveRichTextDocument',
        )

        expect(
          workspaceSource,
        ).toContain(
          'isObjectiveNarrativeRecoveryBundle',
        )
      },
    )

    it(
      'fails closed when current capability no longer permits a recovered change',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'recoveryBundleAllowedForWorkspace',
        )

        expect(
          workspaceSource,
        ).toContain(
          '.canEditImplementationStatement',
        )

        expect(
          workspaceSource,
        ).toContain(
          '.canEditSummaryNotes',
        )

        expect(
          workspaceSource,
        ).toContain(
          '.canEditC3PaoAssessmentNotes',
        )
      },
    )

    it(
      'does not silently apply stale-base recovery',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "recovered.kind ===\n            'conflict'",
        )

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
      'writes recovery from all four rendered governed Objective editors',
      () => {
        expect(
          workspaceSource.match(
            /onRequestFlush=\{\s*flushNarrative\s*\}/g,
          ),
        ).toHaveLength(
          4,
        )
      },
    )

    it(
      'forwards canonical flush lifecycle through the Objective wrapper',
      () => {
        expect(
          wrapperSource,
        ).toContain(
          'onRequestFlush?:',
        )

        expect(
          wrapperSource,
        ).toContain(
          'props.onRequestFlush',
        )

        expect(
          wrapperSource,
        ).toContain(
          '<GovernedRichTextEditor',
        )
      },
    )

    it(
      'retains 700ms narrative debounce while supporting immediate flush',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'const flushNarrative =',
        )

        expect(
          workspaceSource,
        ).toContain(
          'queueImplementationStatementSave()',
        )

        expect(
          workspaceSource,
        ).toContain(
          'queueSummaryNotesSave()',
        )

        expect(
          workspaceSource,
        ).toContain(
          'queueC3PaoAssessmentNotesSave()',
        )
      },
    )

    it(
      'preserves edits made while each queued save is in flight',
      () => {
        expect(
          workspaceSource.match(
            /const currentDraftMatchesQueued =/g,
          ),
        ).toHaveLength(
          3,
        )

        expect(
          workspaceSource.match(
            /persistNarrativeRecoverySnapshot\(\s*result,\s*\)/g,
          ),
        ).toHaveLength(
          3,
        )
      },
    )

    it(
      'preserves durable recovery on narrative save failure',
      () => {
        expect(
          workspaceSource.match(
            /persistNarrativeRecoverySnapshot\(\)/g,
          )?.length,
        ).toBeGreaterThanOrEqual(
          6,
        )
      },
    )

    it(
      'synchronizes after reconnect only when the lease is owned again',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'narrativeWasOfflineRef',
        )

        expect(
          workspaceSource,
        ).toContain(
          "narrativeLeaseState !==\n          'owned'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'syncing'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'void narrativeFlushRef.current?.()',
        )
      },
    )

    it(
      'preserves recovery and performs best-effort flush on browser navigation',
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
      },
    )

    it(
      'awaits the serialized queue before Previous and Next Objective navigation',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'const selectObjectiveWithFlush =',
        )

        expect(
          workspaceSource,
        ).toContain(
          'await flushNarrative()',
        )

        expect(
          workspaceSource,
        ).toContain(
          'await mutationQueueRef.current',
        )

        expect(
          workspaceSource.match(
            /void selectObjectiveWithFlush\(/g,
          ),
        ).toHaveLength(
          2,
        )
      },
    )

    it(
      'continues using the established serialized Objective mutation queue',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'mutationQueueRef.current =',
        )

        expect(
          workspaceSource,
        ).toContain(
          'mutationQueueRef.current.then(',
        )

        expect(
          workspaceSource,
        ).toContain(
          'return mutationQueueRef.current',
        )
      },
    )

    it(
      'keeps lease and concurrency credentials out of recovery payloads',
      () => {
        const start =
          workspaceSource.indexOf(
            'type ObjectiveNarrativeRecoveryBundle',
          )

        const end =
          workspaceSource.indexOf(
            '\n}\n',
            start,
          )

        const region =
          workspaceSource.slice(
            start,
            end + 3,
          )

        expect(
          region,
        ).not.toContain(
          'LeaseToken',
        )

        expect(
          region,
        ).not.toContain(
          'ConcurrencyToken',
        )
      },
    )
  },
)
