import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildComplianceInventoryDetailPath,
  complianceInventoryDetailDefinition,
  complianceInventoryDetailDefinitions,
  complianceInventoryDetailVisible,
  complianceInventoryRecordId,
  complianceInventoryReturnPath,
  isComplianceInventoryDetailArea,
  validComplianceInventoryRecordId,
} from './complianceOperationsInventoryDetailModel'

import {
  complianceOperationsPermissions as P,
} from '../security/complianceOperationsPermissions'

const id =
  '11111111-1111-4111-8111-111111111111'

describe(
  'Compliance Operations inventory detail model',
  () => {
    it(
      'defines exactly the six canonical detail areas',
      () => {
        expect(
          complianceInventoryDetailDefinitions.map(
            value =>
              value.area,
          ),
        ).toEqual([
          'users',
          'devices',
          'groups',
          'privileged-access',
          'service-accounts',
          'software',
        ])
      },
    )

    it(
      'preserves the canonical domain-specific detail sections',
      () => {
        expect(
          complianceInventoryDetailDefinition(
            'users',
          ).tabs.map(
            value =>
              value.label,
          ),
        ).toContain(
          'SharePoint Access',
        )

        expect(
          complianceInventoryDetailDefinition(
            'devices',
          ).tabs.map(
            value =>
              value.label,
          ),
        ).toContain(
          'Source Coverage',
        )

        expect(
          complianceInventoryDetailDefinition(
            'service-accounts',
          ).tabs.map(
            value =>
              value.label,
          ),
        ).toContain(
          'Arty Governance Data',
        )

        expect(
          complianceInventoryDetailDefinition(
            'software',
          ).tabs.map(
            value =>
              value.label,
          ),
        ).toContain(
          'Authorization',
        )
      },
    )

    it(
      'extracts canonical identifiers without guessing',
      () => {
        expect(
          complianceInventoryRecordId(
            'users',
            {
              id,
            },
          ),
        ).toBe(
          id,
        )

        expect(
          complianceInventoryRecordId(
            'privileged-access',
            {
              assignmentId:
                id,
            },
          ),
        ).toBe(
          id,
        )

        expect(
          complianceInventoryRecordId(
            'service-accounts',
            {
              profileId:
                id,
            },
          ),
        ).toBe(
          id,
        )

        expect(
          complianceInventoryRecordId(
            'software',
            {
              productId:
                id,
            },
          ),
        ).toBe(
          id,
        )

        expect(
          complianceInventoryRecordId(
            'groups',
            {
              productId:
                id,
            },
          ),
        ).toBeNull()
      },
    )

    it(
      'rejects empty and malformed record identifiers',
      () => {
        expect(
          validComplianceInventoryRecordId(
            id,
          ),
        ).toBe(
          true,
        )

        expect(
          validComplianceInventoryRecordId(
            '00000000-0000-0000-0000-000000000000',
          ),
        ).toBe(
          false,
        )

        expect(
          validComplianceInventoryRecordId(
            'not-a-guid',
          ),
        ).toBe(
          false,
        )
      },
    )

    it(
      'builds subordinate detail routes and preserves same-area inventory state',
      () => {
        const path =
          buildComplianceInventoryDetailPath(
            'users',
            id,
            'area=users&page=3&pageSize=50&sort=name&direction=desc&search=alex',
          )

        expect(
          path,
        ).toContain(
          `/compliance/inventory/users/${id}`,
        )

        expect(
          decodeURIComponent(
            path,
          ),
        ).toContain(
          'area=users',
        )

        expect(
          decodeURIComponent(
            path,
          ),
        ).toContain(
          'search=alex',
        )
      },
    )

    it(
      'does not carry inventory return state across areas',
      () => {
        expect(
          buildComplianceInventoryDetailPath(
            'devices',
            id,
            'area=users&search=alex',
          ),
        ).toBe(
          `/compliance/inventory/devices/${id}`,
        )

        const returned =
          complianceInventoryReturnPath(
            'devices',
            'area=users&search=alex',
          )

        expect(
          returned,
        ).toContain(
          'area=devices',
        )

        expect(
          returned,
        ).not.toContain(
          'search=alex',
        )
      },
    )

    it(
      'evaluates area visibility from the canonical granular permission',
      () => {
        expect(
          complianceInventoryDetailVisible(
            [
              P.usersView,
            ],
            'users',
          ),
        ).toBe(
          true,
        )

        expect(
          complianceInventoryDetailVisible(
            [
              P.usersView,
            ],
            'devices',
          ),
        ).toBe(
          false,
        )
      },
    )

    it(
      'never treats overview as a record-detail area',
      () => {
        expect(
          isComplianceInventoryDetailArea(
            'overview',
          ),
        ).toBe(
          false,
        )

        expect(
          isComplianceInventoryDetailArea(
            'software',
          ),
        ).toBe(
          true,
        )
      },
    )
  },
)
