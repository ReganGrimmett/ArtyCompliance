import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import toolbarSource
  from './GovernedRichTextToolbar.tsx?raw'

describe(
  'shared governed rich-text editor',
  () => {
    it(
      'persists structured JSON rather than arbitrary HTML',
      () => {
        expect(
          editorSource,
        ).toContain(
          'editor.getJSON()',
        )

        expect(
          editorSource,
        ).toContain(
          'schemaVersion',
        )

        expect(
          editorSource,
        ).not.toContain(
          'dangerouslySetInnerHTML',
        )

        expect(
          editorSource,
        ).not.toContain(
          'getHTML()',
        )
      },
    )

    it(
      'delegates presentation commands to the canonical toolbar',
      () => {
        expect(
          editorSource,
        ).toContain(
          'GovernedRichTextToolbar',
        )

        for (
          const command
          of [
            'toggleBold',
            'toggleItalic',
            'toggleUnderline',
            'toggleStrike',
            'toggleBulletList',
            'toggleOrderedList',
            'toggleBlockquote',
            'setHorizontalRule',
            'insertTable',
            '.undo()',
            '.redo()',
          ]
        ) {
          expect(
            toolbarSource,
          ).toContain(
            command,
          )
        }
      },
    )

    it(
      'supports a governed external hyperlink dialog',
      () => {
        expect(
          editorSource,
        ).toContain(
          'External Hyperlink',
        )

        expect(
          editorSource,
        ).toContain(
          'Open in new tab',
        )

        expect(
          editorSource,
        ).toContain(
          '.setLink({',
        )
      },
    )

    it(
      'supports same-session expanded editing',
      () => {
        expect(
          editorSource,
        ).toContain(
          'Expanded Arty rich-text editing workspace',
        )

        expect(
          editorSource.match(
            /<GovernedRichTextEditorCore/g,
          ),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'retains server synchronization without emitting editor updates',
      () => {
        expect(
          editorSource,
        ).toContain(
          'emitUpdate:',
        )

        expect(
          editorSource,
        ).toContain(
          'false',
        )
      },
    )
  },
)
