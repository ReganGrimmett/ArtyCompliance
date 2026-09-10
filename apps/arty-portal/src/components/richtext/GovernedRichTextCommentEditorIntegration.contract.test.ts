import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  governedRichTextToolbarProfiles,
} from './GovernedRichTextToolbarProfiles'

import toolbarSource
  from './GovernedRichTextToolbar.tsx?raw'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import viewerSource
  from './GovernedRichTextViewer.tsx?raw'

describe(
  'Governed rich-text comment schema and toolbar integration',
  () => {
    it(
      'enables comment commands for Full Document',
      () => {
        expect(
          governedRichTextToolbarProfiles
            .fullDocument
            .commands,
        ).toContain(
          'comment',
        )
      },
    )

    it(
      'enables comment commands for Enterprise Narrative',
      () => {
        expect(
          governedRichTextToolbarProfiles
            .enterpriseNarrative
            .commands,
        ).toContain(
          'comment',
        )
      },
    )

    it(
      'keeps Compact Narrative collaboration disabled',
      () => {
        expect(
          governedRichTextToolbarProfiles
            .compactNarrative
            .commands,
        ).not.toContain(
          'comment',
        )
      },
    )

    it(
      'exposes an explicit selection-aware comment toolbar command',
      () => {
        for (
          const marker
          of [
            'commentEnabled',
            'commentBusy',
            'onRequestComment',
            'AddCommentRoundedIcon',
            'commentCommand.execute',
            "'artyCommentAnchor'",
          ]
        ) {
          expect(
            toolbarSource,
          ).toContain(
            marker,
          )
        }

        expect(
          toolbarSource,
        ).toContain(
          '.selection',
        )

        expect(
          toolbarSource,
        ).toContain(
          '.empty',
        )
      },
    )

    it(
      'registers artyCommentAnchor in the editable editor schema',
      () => {
        expect(
          editorSource,
        ).toContain(
          'GovernedRichTextCommentExtension',
        )

        expect(
          editorSource,
        ).toMatch(
          /GovernedRichTextCommentExtension,\s*\n\s*TableKit,/,
        )
      },
    )

    it(
      'registers artyCommentAnchor in the read-only viewer schema',
      () => {
        expect(
          viewerSource,
        ).toContain(
          'GovernedRichTextCommentExtension',
        )

        expect(
          viewerSource,
        ).toMatch(
          /GovernedRichTextCommentExtension,\s*\n\s*TableKit,/,
        )
      },
    )

    it(
      'removes malformed attachment-era extension joins',
      () => {
        expect(
          editorSource,
        ).not.toContain(
          '),        TableKit,',
        )

        expect(
          viewerSource,
        ).not.toContain(
          '),        TableKit,',
        )
      },
    )

    it(
      'normalizes attachment toolbar JSX without removing attachment authoring',
      () => {
        expect(
          editorSource,
        ).toContain(
          'attachmentAuthoring.enabled',
        )

        expect(
          editorSource,
        ).toContain(
          'attachmentAuthoring.busy',
        )

        expect(
          editorSource,
        ).toContain(
          'attachmentAuthoring.onRequestAttachment',
        )

        expect(
          editorSource,
        ).toContain(
          '{attachmentAuthoring.surface}',
        )

        expect(
          editorSource,
        ).not.toContain(
          '}        referenceEnabled={',
        )

        expect(
          editorSource,
        ).not.toContain(
          '}        expanded={',
        )

        expect(
          editorSource,
        ).not.toContain(
          '}        onToggleExpanded={',
        )
      },
    )
  },
)
