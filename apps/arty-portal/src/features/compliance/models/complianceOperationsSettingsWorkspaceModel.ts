// STEP240OBR33CR2B1_REVIEW_POLICY_SUMMARY
import {
  serviceAccountReviewPolicySummary,
} from './complianceOperationsServiceAccountReviewPolicyModel'

import {
  complianceOperationsPermissions as P,
  type ComplianceOperationsPermission,
} from '../security/complianceOperationsPermissions'

export const complianceSettingsSectionKeys = [
  'responsibilities',
  'review-schedules',
  'review-templates',
  'alert-rules',
  'device-coverage-rules',
  'inactivity-rules',
  'privilege-catalog',
  'service-account-rules',
  'software-rules',
  'escalations',
  'assessment-integration',
  'data-sources',
] as const

export type ComplianceSettingsSectionKey =
  (typeof complianceSettingsSectionKeys)[number]

export type ComplianceSettingsSectionGroup =
  | 'Governance'
  | 'Reviews'
  | 'Automation'
  | 'Integration'

export type ComplianceSettingsSectionDefinition =
  Readonly<{
    key: ComplianceSettingsSectionKey
    label: string
    description: string
    group: ComplianceSettingsSectionGroup
    viewPermission: ComplianceOperationsPermission
    managePermission: ComplianceOperationsPermission
  }>

export const complianceSettingsSectionDefinitions:
  readonly ComplianceSettingsSectionDefinition[] = [
    {
      key:
        'responsibilities',
      label:
        'Responsibilities',
      description:
        'Assign primary and backup reviewers, reviewer roles, and escalation ownership across canonical operational areas.',
      group:
        'Governance',
      viewPermission:
        P.settingsResponsibilitiesView,
      managePermission:
        P.settingsResponsibilitiesManage,
    },
    {
      key:
        'review-schedules',
      label:
        'Review Schedules',
      description:
        'Configure recurring certification schedules, scope, due windows, templates, and enablement.',
      group:
        'Reviews',
      viewPermission:
        P.settingsReviewSchedulesView,
      managePermission:
        P.settingsReviewSchedulesManage,
    },
    {
      key:
        'review-templates',
      label:
        'Review Templates',
      description:
        'Define reusable scheduled-review cadence, scope, due windows, reminder offsets, and filtering.',
      group:
        'Reviews',
      viewPermission:
        P.settingsReviewTemplatesView,
      managePermission:
        P.settingsReviewTemplatesManage,
    },
    {
      key:
        'alert-rules',
      label:
        'Alert Rules',
      description:
        'Control supported inventory-change alerts, enablement, and authorized notification recipients.',
      group:
        'Governance',
      viewPermission:
        P.settingsAlertRulesView,
      managePermission:
        P.settingsAlertRulesManage,
    },
    {
      key:
        'device-coverage-rules',
      label:
        'Device Coverage Rules',
      description:
        'Define which canonical Microsoft source observations are required for complete device coverage.',
      group:
        'Automation',
      viewPermission:
        P.settingsDeviceCoverageRulesView,
      managePermission:
        P.settingsDeviceCoverageRulesManage,
    },
    {
      key:
        'inactivity-rules',
      label:
        'Inactivity Rules',
      description:
        'Configure user and device inactivity thresholds, review behavior, and governed exclusions.',
      group:
        'Automation',
      viewPermission:
        P.settingsInactivityRulesView,
      managePermission:
        P.settingsInactivityRulesManage,
    },
    {
      key:
        'privilege-catalog',
      label:
        'Privilege Catalog',
      description:
        'Define the canonical privileged-role catalog, sensitivity, classification, and enablement.',
      group:
        'Governance',
      viewPermission:
        P.settingsPrivilegeCatalogView,
      managePermission:
        P.settingsPrivilegeCatalogManage,
    },
    {
      key:
        'service-account-rules',
      label:
        'Service Account Rules',
      description:
        'Configure detection signals, name patterns, candidate threshold, governed exclusions, and allowed review cadences.',
      group:
        'Automation',
      viewPermission:
        P.settingsServiceAccountRulesView,
      managePermission:
        P.settingsServiceAccountRulesManage,
    },
    {
      key:
        'software-rules',
      label:
        'Software Rules',
      description:
        'Configure new-product review, version-level authorization, and exception behavior.',
      group:
        'Automation',
      viewPermission:
        P.settingsSoftwareRulesView,
      managePermission:
        P.settingsSoftwareRulesManage,
    },
    {
      key:
        'escalations',
      label:
        'Escalations',
      description:
        'Configure reminder timing, past-due escalation thresholds, and authorized escalation recipients.',
      group:
        'Governance',
      viewPermission:
        P.settingsEscalationsView,
      managePermission:
        P.settingsEscalationsManage,
    },
    {
      key:
        'assessment-integration',
      label:
        'Assessment Integration',
      description:
        'Control the supported Compliance Operations integration mode with Assessments.',
      group:
        'Integration',
      viewPermission:
        P.settingsAssessmentIntegrationView,
      managePermission:
        P.settingsAssessmentIntegrationManage,
    },
    {
      key:
        'data-sources',
      label:
        'Data Sources',
      description:
        'Configure source visibility, freshness thresholds, and reconciliation cadence without exposing connector secrets.',
      group:
        'Integration',
      viewPermission:
        P.settingsDataSourcesView,
      managePermission:
        P.settingsDataSourcesManage,
    },
  ]

const definitionsByKey =
  new Map<
    ComplianceSettingsSectionKey,
    ComplianceSettingsSectionDefinition
  >(
    complianceSettingsSectionDefinitions.map(
      definition => [
        definition.key,
        definition,
      ],
    ),
  )

export function complianceSettingsSectionDefinition(
  value: unknown,
): ComplianceSettingsSectionDefinition | null {
  if (
    typeof value !==
      'string'
  ) {
    return null
  }

  return (
    definitionsByKey.get(
      value as ComplianceSettingsSectionKey,
    ) ??
    null
  )
}

type JsonObject =
  Readonly<Record<string, unknown>>

export type ComplianceSettingsSummaryItem =
  Readonly<{
    label: string
    value: string
  }>

function object(
  value: unknown,
): value is JsonObject {
  return (
    value !==
      null &&
    typeof value ===
      'object' &&
    !Array.isArray(
      value,
    )
  )
}

function arrayLength(
  value: unknown,
) {
  return Array.isArray(
    value,
  )
    ? value.length
    : 0
}

function enabledCount(
  value: unknown,
) {
  if (
    !Array.isArray(
      value,
    )
  ) {
    return 0
  }

  return value.filter(
    item =>
      object(
        item,
      ) &&
      item.isEnabled ===
        true,
  ).length
}

function yesNo(
  value: unknown,
) {
  return value ===
    true
    ? 'Enabled'
    : 'Disabled'
}

function optionalNumber(
  value: unknown,
  suffix = '',
) {
  return (
    typeof value ===
      'number' &&
    Number.isFinite(
      value,
    )
  )
    ? `${value}${suffix}`
    : 'Not configured'
}

export function complianceSettingsConfigurationSummary(
  sectionKey: ComplianceSettingsSectionKey,
  configuration: unknown,
): readonly ComplianceSettingsSummaryItem[] {
  if (!object(configuration)) {
    return [
      {
        label:
          'Configuration',
        value:
          'Unavailable',
      },
    ]
  }

  switch (sectionKey) {
    case 'responsibilities': {
      return [
        {
          label:
            'Operational areas',
          value:
            String(
              arrayLength(
                configuration.areas,
              ),
            ),
        },
      ]
    }

    case 'review-schedules': {
      return [
        {
          label:
            'Schedules',
          value:
            String(
              arrayLength(
                configuration.schedules,
              ),
            ),
        },
        {
          label:
            'Enabled',
          value:
            String(
              enabledCount(
                configuration.schedules,
              ),
            ),
        },
      ]
    }

    case 'review-templates': {
      return [
        {
          label:
            'Templates',
          value:
            String(
              arrayLength(
                configuration.templates,
              ),
            ),
        },
        {
          label:
            'Enabled',
          value:
            String(
              enabledCount(
                configuration.templates,
              ),
            ),
        },
      ]
    }

    case 'alert-rules': {
      return [
        {
          label:
            'Alert rules',
          value:
            String(
              arrayLength(
                configuration.rules,
              ),
            ),
        },
        {
          label:
            'Enabled',
          value:
            String(
              enabledCount(
                configuration.rules,
              ),
            ),
        },
      ]
    }

    case 'device-coverage-rules': {
      return [
        {
          label:
            'Required sources',
          value:
            String(
              arrayLength(
                configuration.requiredSourceKeys,
              ),
            ),
        },
      ]
    }

    case 'inactivity-rules': {
      return [
        {
          label:
            'User inactivity',
          value:
            optionalNumber(
              configuration.userInactiveDays,
              ' days',
            ),
        },
        {
          label:
            'Device inactivity',
          value:
            optionalNumber(
              configuration.deviceInactiveDays,
              ' days',
            ),
        },
        {
          label:
            'Review required',
          value:
            yesNo(
              configuration.requireReview,
            ),
        },
      ]
    }

    case 'privilege-catalog': {
      return [
        {
          label:
            'Catalog entries',
          value:
            String(
              arrayLength(
                configuration.entries,
              ),
            ),
        },
        {
          label:
            'Enabled',
          value:
            String(
              enabledCount(
                configuration.entries,
              ),
            ),
        },
      ]
    }

    case 'service-account-rules': {
      return [
        ...serviceAccountReviewPolicySummary(configuration),
        {
          label:
            'Enabled signals',
          value:
            String(
              arrayLength(
                configuration.enabledSignalKeys,
              ),
            ),
        },
        {
          label:
            'Candidate threshold',
          value:
            optionalNumber(
              configuration.candidateThreshold,
            ),
        },
        {
          label:
            'Name patterns',
          value:
            String(
              arrayLength(
                configuration.namePatterns,
              ),
            ),
        },
        {
          label:
            'Excluded users',
          value:
            String(
              arrayLength(
                configuration.excludedCanonicalUserIds,
              ),
            ),
        },
      ]
    }

    case 'software-rules': {
      return [
        {
          label:
            'Review new products',
          value:
            yesNo(
              configuration.reviewNewProducts,
            ),
        },
        {
          label:
            'Version-level approval',
          value:
            yesNo(
              configuration.versionLevelApprovalEnabled,
            ),
        },
        {
          label:
            'Exceptions',
          value:
            yesNo(
              configuration.allowExceptions,
            ),
        },
      ]
    }

    case 'escalations': {
      return [
        {
          label:
            'Reminder offsets',
          value:
            String(
              arrayLength(
                configuration.reminderDaysBeforeDue,
              ),
            ),
        },
        {
          label:
            'Past-due escalation',
          value:
            optionalNumber(
              configuration.escalateDaysPastDue,
              ' days',
            ),
        },
        {
          label:
            'Recipients',
          value:
            String(
              arrayLength(
                configuration.recipients,
              ),
            ),
        },
      ]
    }

    case 'assessment-integration': {
      return [
        {
          label:
            'Mode',
          value:
            typeof configuration.mode ===
              'string'
              ? configuration.mode
              : 'Unavailable',
        },
      ]
    }

    case 'data-sources': {
      const sources =
        Array.isArray(
          configuration.sources,
        )
          ? configuration.sources
          : []

      return [
        {
          label:
            'Sources',
          value:
            String(
              sources.length,
            ),
        },
        {
          label:
            'Visible',
          value:
            String(
              sources.filter(
                source =>
                  object(
                    source,
                  ) &&
                  source.isVisible ===
                    true,
              ).length,
            ),
        },
      ]
    }
  }
}