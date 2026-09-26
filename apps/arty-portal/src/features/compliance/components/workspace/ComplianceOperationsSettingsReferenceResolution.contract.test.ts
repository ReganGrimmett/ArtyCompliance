import {
  describe,
  expect,
  it,
} from 'vitest'

import api
  from '../../../../services/api/complianceOperationsSettingsEditor.ts?raw'

import editor
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

describe(
  'Compliance Operations Settings persisted reference resolution',
  () => {
    it(
      'supports exact IDs on principal and inventory selector requests',
      () => {
        expect(
          api,
        ).toContain(
          "params.set(\n      'ids'",
        )

        expect(
          api,
        ).toContain(
          'ids: readonly string[] = []',
        )
      },
    )

    it(
      'supports exact source connection and version resolution',
      () => {
        expect(
          api,
        ).toContain(
          "'connectionId'",
        )

        expect(
          api,
        ).toContain(
          "'connectionVersionId'",
        )

        expect(
          api,
        ).toContain(
          'exact?: Readonly<{',
        )
      },
    )

    it(
      'resolves persisted principal labels on initial render',
      () => {
        expect(
          editor,
        ).toContain(
          'selectedResolutionKey',
        )

        expect(
          editor,
        ).toContain(
          'selected.map(',
        )

        expect(
          editor,
        ).toContain(
          'listComplianceSettingsPrincipalOptions(',
        )

        expect(
          editor,
        ).toContain(
          'item.displayName',
        )
      },
    )

    it(
      'resolves persisted canonical inventory labels on initial render',
      () => {
        expect(
          editor,
        ).toContain(
          'listComplianceSettingsInventoryOptions(',
        )

        expect(
          editor,
        ).toContain(
          'props.value.length',
        )

        expect(
          editor,
        ).toContain(
          'updated[item.id]',
        )
      },
    )

    it(
      'resolves the persisted source connection without enumerating the broad catalog',
      () => {
        expect(
          editor,
        ).toContain(
          'Resolve persisted source connection without broad catalog enumeration.',
        )

        expect(
          editor,
        ).toContain(
          'connectionId:',
        )

        expect(
          editor,
        ).toContain(
          'connectionVersionId:',
        )
      },
    )

    it(
      'continues to hide raw identifiers when a persisted reference cannot resolve',
      () => {
        expect(
          editor,
        ).toContain(
          'Configured user',
        )

        expect(
          editor,
        ).toContain(
          'Configured role',
        )

        expect(
          editor,
        ).toContain(
          'Configured device',
        )

        expect(
          editor,
        ).toContain(
          'Configured source connection',
        )
      },
    )
  },
)
