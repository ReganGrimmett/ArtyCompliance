import {
  describe,
  expect,
  it,
} from 'vitest'

import wrapperSource
  from './AssessmentObjectiveRichTextEditor.tsx?raw'

import sharedSource
  from '../../../../components/richtext/GovernedRichTextEditor.tsx?raw'

import toolbarSource
  from '../../../../components/richtext/GovernedRichTextToolbar.tsx?raw'

describe(
  'Assessment Objective rich-text editor contract',
  () => {
    it(
      'delegates to the shared governed rich-text editor',
      () => {
        expect(
          wrapperSource,
        ).toContain(
          'GovernedRichTextEditor',
        )

        expect(
          wrapperSource,
        ).not.toContain(
          'useEditor(',
        )
      },
    )

    it(
      'persists governed structured JSON rather than arbitrary HTML',
      () => {
        expect(
          sharedSource,
        ).toContain(
          'editor.getJSON()',
        )

        expect(
          sharedSource,
        ).toContain(
          'schemaVersion',
        )

        expect(
          sharedSource,
        ).not.toContain(
          'dangerouslySetInnerHTML',
        )

        expect(
          sharedSource,
        ).not.toContain(
          'getHTML()',
        )
      },
    )

    it(
      'inherits canonical enterprise toolbar commands',
      () => {
        expect(
          wrapperSource,
        ).toContain(
          'profile="enterpriseNarrative"',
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
      'makes Objective rich-text fields expandable by default',
      () => {
        expect(
          wrapperSource,
        ).toContain(
          'expandable={',
        )

        expect(
          wrapperSource,
        ).toContain(
          'props.expandable ??',
        )

        expect(
          wrapperSource,
        ).toContain(
          'true',
        )
      },
    )

    it(
      'suppresses autosave feedback during server synchronization',
      () => {
        expect(
          sharedSource,
        ).toContain(
          'emitUpdate:',
        )

        expect(
          sharedSource,
        ).toContain(
          'false',
        )
      },
    )
  },
)
