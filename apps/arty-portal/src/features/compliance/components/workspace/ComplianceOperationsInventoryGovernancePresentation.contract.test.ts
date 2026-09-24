import {
  describe,
  expect,
  it,
} from 'vitest'

import workspace
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import panels
  from './ComplianceOperationsInventoryDetailPanels.tsx?raw'

describe(
  'Compliance Operations inventory governance presentation',
  () => {
    it(
      'uses semantic status text and tone in list and detail surfaces',
      () => {
        expect(
          workspace,
        ).toContain(
          'complianceInventoryStatusPresentation',
        )

        expect(
          panels,
        ).toContain(
          'complianceInventoryStatusPresentation',
        )

        expect(
          workspace,
        ).toContain(
          'presentation.label',
        )

        expect(
          workspace,
        ).toContain(
          'presentation.tone',
        )

        expect(
          panels,
        ).toContain(
          'presentation.label',
        )

        expect(
          panels,
        ).toContain(
          'presentation.tone',
        )
      },
    )

    it(
      'uses classification-specific presentation',
      () => {
        expect(
          workspace,
        ).toContain(
          'complianceInventoryClassificationLabel',
        )

        expect(
          panels,
        ).toContain(
          'complianceInventoryClassificationLabel',
        )

        expect(
          panels,
        ).toContain(
          'Classification: ${label}',
        )
      },
    )

    it(
      'renders zero privileged roles as N/A and positive counts as Privileged Access links',
      () => {
        expect(
          workspace,
        ).toContain(
          "'privilegedRoleCount'",
        )

        expect(
          workspace,
        ).toContain(
          'N/A',
        )

        expect(
          workspace,
        ).toContain(
          'Not available',
        )

        expect(
          workspace,
        ).toContain(
          "'privileged-access'",
        )

        expect(
          workspace,
        ).toContain(
          'privileged roles; open Privileged Access',
        )

        expect(
          workspace,
        ).toContain(
          'tab=${encodeURIComponent(',
        )
      },
    )

    it(
      'removes implementation terminology from primary privileged surfaces',
      () => {
        expect(
          panels,
        ).not.toContain(
          'Canonical User Available',
        )

        expect(
          panels,
        ).not.toContain(
          'Canonical Group Available',
        )

        expect(
          panels,
        ).not.toContain(
          "'Role Key'",
        )

        expect(
          panels,
        ).toContain(
          "'roleDisplayName'",
        )
      },
    )
  },
)