import type {
  OrganizationArtifactObjectiveMapping,
} from '../../../services/api/organizationArtifacts'

export const artifactControlMappingAllFamilies =
  '__all__'

export type ArtifactControlMappingFilters = {
  search: string
  family: string
}

export type ArtifactControlMappingFamilySummary = {
  name: string
  count: number
}

export type ArtifactControlMappingExportRow = {
  Name: string
  'Objective Mappings': string
  Rationale: string
}

function normalize(
  value:
    string |
    null |
    undefined,
) {
  return (
    value
      ?.trim()
      .toLocaleLowerCase() ??
    ''
  )
}

export function artifactControlMappingFamily(
  mapping:
    OrganizationArtifactObjectiveMapping,
) {
  return (
    mapping.domainTitle
      ?.trim() ||
    'Other'
  )
}

export function buildArtifactControlMappingFamilySummaries(
  mappings:
    readonly OrganizationArtifactObjectiveMapping[],
): ArtifactControlMappingFamilySummary[] {
  const counts =
    new Map<
      string,
      number
    >()

  for (
    const mapping
    of mappings
  ) {
    const family =
      artifactControlMappingFamily(
        mapping,
      )

    counts.set(
      family,
      (
        counts.get(
          family,
        ) ??
        0
      ) +
      1,
    )
  }

  return [
    ...counts.entries(),
  ]
    .map(
      (
        [
          name,
          count,
        ],
      ) => ({
        name,
        count,
      }),
    )
    .sort(
      (
        left,
        right,
      ) =>
        right.count -
          left.count ||
        left.name.localeCompare(
          right.name,
          undefined,
          {
            numeric:
              true,
            sensitivity:
              'base',
          },
        ),
    )
}

export function filterArtifactControlMappings(
  mappings:
    readonly OrganizationArtifactObjectiveMapping[],
  filters:
    ArtifactControlMappingFilters,
) {
  const search =
    normalize(
      filters.search,
    )

  return mappings.filter(
    mapping => {
      if (
        filters.family !==
          artifactControlMappingAllFamilies &&
        artifactControlMappingFamily(
          mapping,
        ) !==
          filters.family
      ) {
        return false
      }

      if (!search) {
        return true
      }

      const searchable =
        normalize(
          [
            mapping.objectiveCode,
            mapping.objectiveTitle,
            mapping.controlCode,
            mapping.controlTitle,
            mapping.domainTitle,
            mapping.mappingRationale,
          ]
            .filter(Boolean)
            .join(' '),
        )

      return searchable.includes(
        search,
      )
    },
  )
}

function displayControlName(
  mapping:
    OrganizationArtifactObjectiveMapping,
) {
  const value =
    [
      mapping.controlCode,
      mapping.controlTitle,
    ]
      .filter(Boolean)
      .join(' — ')
      .trim()

  return (
    value ||
    mapping.objectiveTitle
  )
}

function displayObjectiveMapping(
  mapping:
    OrganizationArtifactObjectiveMapping,
) {
  return [
    mapping.objectiveCode,
    mapping.objectiveTitle,
  ]
    .filter(Boolean)
    .join(' — ')
}

export function buildArtifactControlMappingExportRows(
  mappings:
    readonly OrganizationArtifactObjectiveMapping[],
): ArtifactControlMappingExportRow[] {
  return mappings.map(
    mapping => ({
      Name:
        displayControlName(
          mapping,
        ),

      'Objective Mappings':
        displayObjectiveMapping(
          mapping,
        ),

      Rationale:
        mapping.mappingRationale
          ?.trim() ??
        '',
    }),
  )
}

function escapeXml(
  value: string,
) {
  return value
    .replaceAll(
      '&',
      '&amp;',
    )
    .replaceAll(
      '<',
      '&lt;',
    )
    .replaceAll(
      '>',
      '&gt;',
    )
    .replaceAll(
      '"',
      '&quot;',
    )
    .replaceAll(
      "'",
      '&apos;',
    )
}

export function buildArtifactControlMappingsExcelXml(
  mappings:
    readonly OrganizationArtifactObjectiveMapping[],
) {
  const rows =
    buildArtifactControlMappingExportRows(
      mappings,
    )

  const headers =
    [
      'Name',
      'Objective Mappings',
      'Rationale',
    ] as const

  const headerXml =
    headers
      .map(
        header =>
          `<Cell><Data ss:Type="String">${escapeXml(
            header,
          )}</Data></Cell>`,
      )
      .join('')

  const bodyXml =
    rows
      .map(
        row =>
          `<Row>${headers
            .map(
              header =>
                `<Cell><Data ss:Type="String">${escapeXml(
                  row[header],
                )}</Data></Cell>`,
            )
            .join('')}</Row>`,
      )
      .join('')

  return [
    '<?xml version="1.0"?>',
    '<?mso-application progid="Excel.Sheet"?>',
    '<Workbook',
    ' xmlns="urn:schemas-microsoft-com:office:spreadsheet"',
    ' xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet">',
    '<Worksheet ss:Name="Control Mappings">',
    '<Table>',
    `<Row>${headerXml}</Row>`,
    bodyXml,
    '</Table>',
    '</Worksheet>',
    '</Workbook>',
  ].join('')
}

function safeExportFileBase(
  value: string,
) {
  const normalized =
    value
      .trim()
      .replace(
        /[^a-zA-Z0-9._-]+/g,
        '-',
      )
      .replace(
        /^[-_.]+|[-_.]+$/g,
        '',
      )

  return (
    normalized ||
    'artifact'
  )
}

export function downloadArtifactControlMappingsExcel(
  artifactName: string,
  mappings:
    readonly OrganizationArtifactObjectiveMapping[],
) {
  const xml =
    buildArtifactControlMappingsExcelXml(
      mappings,
    )

  const blob =
    new Blob(
      [
        xml,
      ],
      {
        type:
          'application/vnd.ms-excel;charset=utf-8',
      },
    )

  const url =
    URL.createObjectURL(
      blob,
    )

  const anchor =
    document.createElement(
      'a',
    )

  anchor.href =
    url

  anchor.download =
    `${safeExportFileBase(
      artifactName,
    )}-control-mappings.xml`

  document.body.appendChild(
    anchor,
  )

  anchor.click()
  anchor.remove()

  URL.revokeObjectURL(
    url,
  )
}
