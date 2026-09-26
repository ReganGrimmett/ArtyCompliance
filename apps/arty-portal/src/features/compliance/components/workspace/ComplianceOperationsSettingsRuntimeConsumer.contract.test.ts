import {
  describe,
  expect,
  it,
} from 'vitest'

import editor
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

import help
  from '../../models/complianceSettingsHelp.ts?raw'

describe(
  'Compliance Operations Settings runtime-consumer reconciliation',
  () => {
    it(
      'describes Assessment Integration as intentionally manual-only',
      () => {
        expect(
          help,
        ).toContain(
          'Assessment integration is manual in the current Compliance Operations scope',
        )

        expect(
          help,
        ).toContain(
          'does not start background synchronization or automatic Assessment mutation',
        )

        expect(
          help,
        ).toContain(
          'Unsupported automatic modes cannot be enabled here.',
        )
      },
    )

    it(
      'renders Assessment Integration as a disabled Manual contract rather than a fake automation setting',
      () => {
        const start =
          editor.indexOf(
            'function AssessmentIntegrationEditor(',
          )

        const end =
          editor.indexOf(
            'function DataSourcesEditor(',
            start,
          )

        expect(
          start,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          end,
        ).toBeGreaterThan(
          start,
        )

        const section =
          editor.slice(
            start,
            end,
          )

        expect(
          section,
        ).toContain(
          'current Compliance Operations contract supports manual Assessment integration.',
        )

        expect(
          section,
        ).toContain(
          "'Manual'",
        )

        expect(
          section,
        ).toContain(
          'disabled',
        )

        expect(
          section,
        ).not.toContain(
          'onChange={',
        )
      },
    )

    it(
      'does not present Assessment Integration help as permission to mutate historical evidence',
      () => {
        expect(
          help,
        ).toContain(
          'cannot rewrite prior assessment evidence',
        )

        expect(
          help,
        ).toContain(
          'Assessment imports remain deliberate authorized actions',
        )
      },
    )
  },
)
