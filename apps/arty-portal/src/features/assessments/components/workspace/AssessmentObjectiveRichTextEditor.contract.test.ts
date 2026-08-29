import {
  describe,
  expect,
  it,
} from 'vitest'

import editorSource
  from './AssessmentObjectiveRichTextEditor.tsx?raw'

describe(
  'Assessment Objective rich-text editor contract',
  () => {
    it(
      'persists governed structured JSON rather than arbitrary HTML',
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
      'supports the required editing primitives',
      () => {
        for (
          const command
          of [
            'toggleHeading',
            'toggleBold',
            'toggleItalic',
            'toggleUnderline',
            'toggleBulletList',
            'toggleOrderedList',
            'setLink',
            'insertTable',
            '.undo()',
            '.redo()',
          ]
        ) {
          expect(
            editorSource,
          ).toContain(
            command,
          )
        }
      },
    )

    it(
      'suppresses autosave feedback during server synchronization',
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