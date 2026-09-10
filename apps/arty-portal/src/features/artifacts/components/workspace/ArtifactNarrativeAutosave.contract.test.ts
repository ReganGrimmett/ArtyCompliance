import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource
  from './ArtifactDetailsRichTextWorkspace.tsx?raw'

import pageSource
  from './ArtifactDetailWorkspacePage.tsx?raw'

import apiSource
  from '../../../../services/api/organizationArtifacts.ts?raw'

describe(
  'Artifact Narrative governed autosave',
  () => {
    it(
      'uses the canonical Artifact Narrative edit lease',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "resourceType:\n        'ArtifactNarrative'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'useGovernedRichTextEditLease',
        )
      },
    )

    it(
      'submits ephemeral lease credentials with structured rich text',
      () => {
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

        expect(
          apiSource,
        ).toContain(
          'editLeaseToken?:',
        )

        expect(
          apiSource,
        ).toContain(
          'editLeaseClientInstanceId?:',
        )
      },
    )

    it(
      'debounces Artifact Narrative persistence',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'window.setTimeout',
        )

        expect(
          workspaceSource,
        ).toContain(
          '700',
        )

        expect(
          workspaceSource,
        ).toContain(
          'saveLatest',
        )
      },
    )

    it(
      'removes the old manual save action',
      () => {
        expect(
          workspaceSource,
        ).not.toContain(
          'Save Narrative Content',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          'SaveRoundedIcon',
        )
      },
    )

    it(
      'exposes all canonical save states',
      () => {
        for (
          const label
          of [
            'Saving…',
            'Saved',
            'Offline',
            'Syncing…',
            'Save Failed',
            'Conflict Detected',
          ]
        ) {
          expect(
            workspaceSource,
          ).toContain(
            label,
          )
        }
      },
    )

    it(
      'fails view only when another editor owns the lease',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "lease.state ===\n            'held'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'editorDisabled',
        )

        expect(
          workspaceSource,
        ).toContain(
          'View only — another session is editing',
        )
      },
    )

    it(
      'uses the returned canonical Artifact detail for the next concurrency token',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'detailRef.current =\n            result',
        )

        expect(
          workspaceSource,
        ).toContain(
          'expectedConcurrencyToken:',
        )
      },
    )

    it(
      'keeps the editor mounted across autosave token changes',
      () => {
        expect(
          pageSource,
        ).toContain(
          'key={\n                    artifact.artifactId',
        )

        const richTextMountStart =
          pageSource.indexOf(
            '<ArtifactDetailsRichTextWorkspace',
          )

        const richTextMountEnd =
          pageSource.indexOf(
            '/>',
            richTextMountStart,
          )

        expect(
          richTextMountStart,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          richTextMountEnd,
        ).toBeGreaterThan(
          richTextMountStart,
        )

        const richTextMountSource =
          pageSource.slice(
            richTextMountStart,
            richTextMountEnd + 2,
          )

        expect(
          richTextMountSource,
        ).not.toContain(
          'artifact.concurrencyToken',
        )
      },
    )

    it(
      'preserves local draft state on save failure and conflict',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'The current draft remains in the editor.',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Your current draft remains in the workspace',
        )

        expect(
          workspaceSource,
        ).toMatch(
          /responseStatus\(\s*caught,\s*\)\s*===\s*409/,
        )
      },
    )
  },
)
