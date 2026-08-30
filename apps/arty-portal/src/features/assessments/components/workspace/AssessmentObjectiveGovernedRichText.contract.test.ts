import {
  describe,
  expect,
  it,
} from 'vitest'

import workspaceSource
  from './AssessmentObjectiveWorkspace.tsx?raw'

import apiSource
  from '../../../../services/api/assessmentObjective.ts?raw'

describe(
  'Assessment Objective governed rich text',
  () => {
    it(
      'uses governed documents for both Implementation Statement API contracts',
      () => {
        expect(
          apiSource.match(
            /implementationStatement:\s*AssessmentObjectiveRichTextDocument \| null/g,
          ),
        ).toHaveLength(
          2,
        )

        expect(
          apiSource,
        ).not.toMatch(
          /implementationStatement:\s*string \| null/,
        )
      },
    )

    it(
      'renders Implementation Statement with the shared governed editor',
      () => {
        const labelIndex =
          workspaceSource.indexOf(
            'label="Implementation Statement"',
          )

        expect(
          labelIndex,
        ).toBeGreaterThan(
          -1,
        )

        const prefix =
          workspaceSource.slice(
            Math.max(
              0,
              labelIndex - 600,
            ),
            labelIndex,
          )

        expect(
          prefix,
        ).toContain(
          '<AssessmentObjectiveRichTextEditor',
        )

        expect(
          prefix,
        ).not.toContain(
          '<TextField',
        )
      },
    )

    it(
      'autosaves Implementation Statement through structured fingerprints',
      () => {
        expect(
          workspaceSource,
        ).toMatch(
          /richFingerprint\(\s*implementationDraft,\s*\)/,
        )

        expect(
          workspaceSource,
        ).toMatch(
          /richFingerprint\(\s*workspace\.implementationStatement,\s*\)/,
        )

        expect(
          workspaceSource,
        ).toMatch(
          /implementationStatement:\s*queuedValue/,
        )
      },
    )

    it(
      'keeps all governed narrative areas on the shared editor',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'label="Implementation Statement"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'label="Summary Notes"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'label="C3PAO Assessment Notes"',
        )

        const count =
          workspaceSource.match(
            /<AssessmentObjectiveRichTextEditor/g,
          )?.length ?? 0

        expect(
          count,
        ).toBeGreaterThanOrEqual(
          4,
        )
      },
    )

    it(
      'keeps formal C3PAO state explicit and separate',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'label="C3PAO Evidence Status"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'label="Final Determination"',
        )

        expect(
          workspaceSource,
        ).toContain(
          'changeC3PaoStatuses',
        )

        expect(
          workspaceSource,
        ).toContain(
          'saveFinalDetermination',
        )
      },
    )

    it(
      'uses canonical save-state labels',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "'Saving...'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'Saved'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'Save Failed'",
        )

        expect(
          workspaceSource,
        ).toContain(
          "'Conflict Detected'",
        )
      },
    )

    it(
      'contains no Objective workspace mojibake',
      () => {
        expect(
          workspaceSource,
        ).not.toMatch(
          /Ã|Â|â€|\uFFFD/,
        )
      },
    )
  },
)