import type {
  OrganizationArtifactAssessmentUse,
} from '../../../services/api/organizationArtifacts'

export const artifactAssessmentUsageAll =
  '__all__'

export type ArtifactAssessmentUsageFilters = {
  search: string
  assessmentType: string
  assessmentStatus: string
  submissionStatus: string
}

export type ArtifactAssessmentUsageSummary = {
  total: number
  byType: Record<string, number>
  byStatus: Record<string, number>
  bySubmissionStatus:
    Record<string, number>
}

export const artifactAssessmentUsageExportHeaders =
  [
    'Assessment Name',
    'Type',
    'Status',
    'Primary Resources',
    'Artifact Due Date',
    'Submission Status',
    'Last Activity',
  ] as const

function normalized(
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

function activityTime(
  usage:
    OrganizationArtifactAssessmentUse,
) {
  const value =
    usage.lastActivityAtUtc ??
    usage.linkedAtUtc

  const parsed =
    new Date(value)

  return Number.isNaN(
    parsed.getTime(),
  )
    ? 0
    : parsed.getTime()
}

function increment(
  target:
    Record<string, number>,
  value:
    string |
    null |
    undefined,
  fallback: string,
) {
  const key =
    value?.trim() ||
    fallback

  target[key] =
    (target[key] ?? 0) +
    1
}

export function activeArtifactAssessmentUses(
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[],
) {
  return [
    ...assessmentUses,
  ]
    .filter(
      usage =>
        usage.isActive,
    )
    .sort(
      (
        left,
        right,
      ) => {
        const activityDifference =
          activityTime(right) -
          activityTime(left)

        if (
          activityDifference !==
          0
        ) {
          return activityDifference
        }

        return (
          left.assessmentName ??
          left.assessmentId
        ).localeCompare(
          right.assessmentName ??
          right.assessmentId,
        )
      },
    )
}

export function buildArtifactAssessmentUsageSummary(
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[],
): ArtifactAssessmentUsageSummary {
  const active =
    activeArtifactAssessmentUses(
      assessmentUses,
    )

  const byType:
    Record<string, number> = {}

  const byStatus:
    Record<string, number> = {}

  const bySubmissionStatus:
    Record<string, number> = {}

  for (
    const usage
    of active
  ) {
    increment(
      byType,
      usage.assessmentType,
      'Not specified',
    )

    increment(
      byStatus,
      usage.assessmentStatus,
      'Not specified',
    )

    increment(
      bySubmissionStatus,
      usage.submissionStatus,
      'Associated',
    )
  }

  return {
    total:
      active.length,
    byType,
    byStatus,
    bySubmissionStatus,
  }
}

export function filterArtifactAssessmentUses(
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[],
  filters:
    ArtifactAssessmentUsageFilters,
) {
  const search =
    normalized(
      filters.search,
    )

  return activeArtifactAssessmentUses(
    assessmentUses,
  ).filter(
    usage => {
      if (
        filters.assessmentType !==
          artifactAssessmentUsageAll &&
        usage.assessmentType !==
          filters.assessmentType
      ) {
        return false
      }

      if (
        filters.assessmentStatus !==
          artifactAssessmentUsageAll &&
        usage.assessmentStatus !==
          filters.assessmentStatus
      ) {
        return false
      }

      const submissionStatus =
        usage.submissionStatus ??
        'Associated'

      if (
        filters.submissionStatus !==
          artifactAssessmentUsageAll &&
        submissionStatus !==
          filters.submissionStatus
      ) {
        return false
      }

      if (!search) {
        return true
      }

      const resourceSearch =
        (
          usage.primaryResources ??
          []
        )
          .flatMap(
            resource => [
              resource.displayName,
              resource.roleName,
              resource.roleKey,
            ],
          )
          .filter(
            (
              value,
            ): value is string =>
              Boolean(value),
          )
          .join(' ')

      const haystack =
        [
          usage.assessmentName,
          usage.assessmentType,
          usage.assessmentStatus,
          usage.submissionStatus,
          resourceSearch,
        ]
          .filter(
            (
              value,
            ): value is string =>
              Boolean(value),
          )
          .join(' ')

      return normalized(
        haystack,
      ).includes(
        search,
      )
    },
  )
}

function exportDate(
  value:
    string |
    null |
    undefined,
  dateOnly:
    boolean,
) {
  if (!value) {
    return '—'
  }

  const parsed =
    new Date(value)

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return value
  }

  if (dateOnly) {
    return parsed
      .toISOString()
      .slice(
        0,
        10,
      )
  }

  return parsed
    .toISOString()
}

function primaryResourcesText(
  usage:
    OrganizationArtifactAssessmentUse,
) {
  const resources =
    usage.primaryResources ??
    []

  if (
    resources.length ===
    0
  ) {
    return '—'
  }

  return resources
    .map(
      resource => {
        const displayName =
          resource.displayName
            ?.trim()

        return displayName
          ? `${displayName} (${resource.roleName})`
          : resource.roleName
      },
    )
    .join('; ')
}

export function buildArtifactAssessmentUsageExportRows(
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[],
) {
  return assessmentUses.map(
    usage => [
      usage.assessmentName
        ?.trim() ||
        'Assessment',
      usage.assessmentType ??
        '—',
      usage.assessmentStatus ??
        '—',
      primaryResourcesText(
        usage,
      ),
      exportDate(
        usage.artifactDueDate,
        true,
      ),
      usage.submissionStatus ??
        'Associated',
      exportDate(
        usage.lastActivityAtUtc ??
          usage.linkedAtUtc,
        false,
      ),
    ],
  )
}

function xmlEscape(
  value:
    string |
    number,
) {
  return String(value)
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

function spreadsheetCell(
  value:
    string |
    number,
) {
  return (
    '<Cell><Data ss:Type="String">' +
    xmlEscape(value) +
    '</Data></Cell>'
  )
}

export function buildArtifactAssessmentUsageExcelXml(
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[],
) {
  const rows =
    buildArtifactAssessmentUsageExportRows(
      assessmentUses,
    )

  const header =
    '<Row>' +
    artifactAssessmentUsageExportHeaders
      .map(
        spreadsheetCell,
      )
      .join('') +
    '</Row>'

  const body =
    rows
      .map(
        row =>
          '<Row>' +
          row
            .map(
              spreadsheetCell,
            )
            .join('') +
          '</Row>',
      )
      .join('')

  return (
    '<?xml version="1.0"?>' +
    '<?mso-application progid="Excel.Sheet"?>' +
    '<Workbook ' +
    'xmlns="urn:schemas-microsoft-com:office:spreadsheet" ' +
    'xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet">' +
    '<Worksheet ss:Name="Assessments Using">' +
    '<Table>' +
    header +
    body +
    '</Table>' +
    '</Worksheet>' +
    '</Workbook>'
  )
}

function safeExportFileBase(
  value: string,
) {
  const safe =
    value
      .trim()
      .replace(
        /[^a-z0-9._-]+/gi,
        '-',
      )
      .replace(
        /^[-.]+|[-.]+$/g,
        '',
      )

  return safe ||
    'artifact'
}

export function downloadArtifactAssessmentUsageExcel(
  artifactName:
    string,
  assessmentUses:
    readonly OrganizationArtifactAssessmentUse[],
) {
  const xml =
    buildArtifactAssessmentUsageExcelXml(
      assessmentUses,
    )

  const blob =
    new Blob(
      [xml],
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
    )}-assessments-using.xml`

  document.body.appendChild(
    anchor,
  )

  anchor.click()
  anchor.remove()

  URL.revokeObjectURL(
    url,
  )
}