import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  OrganizationArtifactObjectiveMapping,
} from '../../../services/api/organizationArtifacts'

import {
  artifactControlMappingAllFamilies,
  buildArtifactControlMappingExportRows,
  buildArtifactControlMappingFamilySummaries,
  buildArtifactControlMappingsExcelXml,
  filterArtifactControlMappings,
} from './artifactControlMappingsModel'

function mapping(
  overrides:
    Partial<
      OrganizationArtifactObjectiveMapping
    > = {},
): OrganizationArtifactObjectiveMapping {
  return {
    mappingId:
      crypto.randomUUID(),

    frameworkId:
      'framework-1',

    frameworkVersionId:
      'version-1',

    frameworkNodeId:
      crypto.randomUUID(),

    logicalNodeId:
      crypto.randomUUID(),

    objectiveCode:
      '3.1.1[a]',

    objectiveTitle:
      'Verify authorized users.',

    controlCode:
      '3.1.1',

    controlTitle:
      'Limit system access.',

    domainTitle:
      'Access Control',

    mappingRationale:
      'Evidence supports the access control objective.',

    createdAtUtc:
      '2026-09-05T20:00:00Z',

    updatedAtUtc:
      null,

    ...overrides,
  }
}

describe(
  'Artifact Control Mappings model',
  () => {
    it(
      'builds deterministic Domain or Family summary counts',
      () => {
        const result =
          buildArtifactControlMappingFamilySummaries([
            mapping(),
            mapping(),
            mapping({
              domainTitle:
                'Audit and Accountability',
            }),
            mapping({
              domainTitle:
                null,
            }),
          ])

        expect(
          result,
        ).toEqual([
          {
            name:
              'Access Control',
            count:
              2,
          },
          {
            name:
              'Audit and Accountability',
            count:
              1,
          },
          {
            name:
              'Other',
            count:
              1,
          },
        ])
      },
    )

    it(
      'searches Objective, Control, Family, and rationale text',
      () => {
        const mappings =
          [
            mapping(),
            mapping({
              objectiveCode:
                '3.3.1[a]',
              objectiveTitle:
                'Review audit events.',
              controlCode:
                '3.3.1',
              controlTitle:
                'Create and retain audit logs.',
              domainTitle:
                'Audit and Accountability',
              mappingRationale:
                'Central SIEM evidence.',
            }),
          ]

        expect(
          filterArtifactControlMappings(
            mappings,
            {
              search:
                'siem',
              family:
                artifactControlMappingAllFamilies,
            },
          ),
        ).toHaveLength(
          1,
        )

        expect(
          filterArtifactControlMappings(
            mappings,
            {
              search:
                '3.1.1',
              family:
                artifactControlMappingAllFamilies,
            },
          ),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'combines Family filtering with search',
      () => {
        const mappings =
          [
            mapping(),
            mapping({
              domainTitle:
                'Audit and Accountability',
              mappingRationale:
                'Review evidence.',
            }),
          ]

        const result =
          filterArtifactControlMappings(
            mappings,
            {
              search:
                'review',
              family:
                'Audit and Accountability',
            },
          )

        expect(
          result,
        ).toHaveLength(
          1,
        )

        expect(
          result[0]
            .domainTitle,
        ).toBe(
          'Audit and Accountability',
        )
      },
    )

    it(
      'exports the exact required business columns',
      () => {
        const rows =
          buildArtifactControlMappingExportRows([
            mapping(),
          ])

        expect(
          Object.keys(
            rows[0],
          ),
        ).toEqual([
          'Name',
          'Objective Mappings',
          'Rationale',
        ])

        expect(
          rows[0][
            'Objective Mappings'
          ],
        ).toContain(
          '3.1.1[a]',
        )
      },
    )

    it(
      'generates an Excel-compatible SpreadsheetML document and escapes cell data',
      () => {
        const xml =
          buildArtifactControlMappingsExcelXml([
            mapping({
              controlTitle:
                'Access & Identity <Control>',
              mappingRationale:
                'A & B',
            }),
          ])

        expect(
          xml,
        ).toContain(
          '<?mso-application progid="Excel.Sheet"?>',
        )

        expect(
          xml,
        ).toContain(
          'Name',
        )

        expect(
          xml,
        ).toContain(
          'Objective Mappings',
        )

        expect(
          xml,
        ).toContain(
          'Rationale',
        )

        expect(
          xml,
        ).toContain(
          'Access &amp; Identity &lt;Control&gt;',
        )

        expect(
          xml,
        ).toContain(
          'A &amp; B',
        )
      },
    )
  },
)
