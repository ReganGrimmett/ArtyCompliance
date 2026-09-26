import type { SettingHelpMetadata } from '../../../components/settings/SettingHelp'
import type { ComplianceSettingsSectionKey } from './complianceOperationsSettingsWorkspaceModel'

const scope = 'The currently selected organization or Provider self workspace. Customer settings remain owned by that customer.'

export const complianceSettingsHelp: Readonly<Record<ComplianceSettingsSectionKey, SettingHelpMetadata>> = {
  'responsibilities': {
    name: 'Responsibilities',
    description: 'Choose who reviews operational changes and who provides backup coverage.',
    controls: 'Primary reviewers, backup reviewers, reviewer roles, and escalation ownership.',
    scope,
    expectedBehavior: 'The selected assignments provide the reviewer and responsibility rules for the selected operational areas.',
    example: 'Assign the security team as the primary reviewer for user changes and an operations lead as backup.',
    consequence: 'Review the selected people and roles before saving. Assignments do not grant permissions.',
  },
  'review-schedules': {
    name: 'Review Schedules',
    description: 'Set when recurring inventory reviews should take place.',
    controls: 'Enabled schedules, review scope, recurrence, templates, and due windows.',
    scope,
    expectedBehavior: 'Enabled schedules define the planned review cadence for the selected scope.',
    example: 'Schedule a recurring review of privileged access and give reviewers an appropriate completion window.',
    consequence: 'Check timing and scope before enabling a schedule. A schedule is separate from collecting new source data.',
  },
  'review-templates': {
    name: 'Review Templates',
    description: 'Prepare reusable settings for recurring reviews.',
    controls: 'Review scope, recurrence, due windows, reminder offsets, and supported filters.',
    scope,
    expectedBehavior: 'Templates provide reusable review configuration for schedules that select them.',
    example: 'Create a quarterly access review template for administrators to select when configuring schedules.',
    consequence: 'Verify the template and the schedules that use it before changing the review design.',
  },
  'alert-rules': {
    name: 'Alert Rules',
    description: 'Choose which supported inventory changes require attention.',
    controls: 'Enabled change rules and authorized notification recipients.',
    scope,
    expectedBehavior: 'Enabled rules determine which supported changes are handled by the alert workflow.',
    example: 'Enable alerts for disabled users and select the authorized security reviewer or reviewer role.',
    consequence: 'Recipients must have the appropriate access. Selecting a recipient does not grant access.',
  },
  'device-coverage-rules': {
    name: 'Device Coverage Rules',
    description: 'Define which source observations are expected for a device.',
    controls: 'The data sources required to consider device source coverage complete.',
    scope,
    expectedBehavior: 'Coverage is evaluated against the sources selected here; source availability remains separate.',
    example: 'Require both Intune and Defender observations for managed corporate devices.',
    consequence: 'Selecting a required source does not connect it or give Arty permission to collect from it.',
  },
  'inactivity-rules': {
    name: 'Inactivity Rules',
    description: 'Define when user or device inactivity should require attention.',
    controls: 'Inactivity thresholds, review requirements, and supported exclusions.',
    scope,
    expectedBehavior: 'Available activity data is evaluated against the configured inactivity thresholds.',
    example: 'Set a user inactivity threshold and exclude an approved account only after reviewing the reason.',
    consequence: 'A missing activity signal is not proof of inactivity. Review source availability and exclusions.',
  },
  'privilege-catalog': {
    name: 'Privilege Catalog',
    description: 'Define which supported roles should be treated as privileged.',
    controls: 'Privileged roles, sensitivity, classification, and enablement.',
    scope,
    expectedBehavior: 'The catalog supplies the role definitions used by privileged access evaluation.',
    example: 'Review the sensitivity assigned to a directory administrator role.',
    consequence: 'Changing this catalog does not change permissions in Microsoft or assign an Arty role.',
  },
  // STEP240OBR33CR2B1_REVIEW_POLICY_HELP
  'service-account-rules': {
    name: 'Service Account Rules',
    description: 'Configure service account detection and tenant-owned review cadence policy.',
    controls: 'Supported signals, account name patterns, candidate thresholds, exclusions, allowed review cadences, and an explicitly selected default.',
    scope,
    expectedBehavior: 'Configured signals inform candidate detection; detection is separate from a human confirmation.',
    example: 'Flag UPN usernames that do not match an approved naming convention, and use Governed Exclusions for approved account exceptions.',
    consequence: 'An unavailable signal is not proof of account type. Policy edits do not rewrite historical governance or stored account dates; the default must remain in the allowed set.',
  },
  'software-rules': {
    name: 'Software Rules',
    description: 'Configure how discovered software is reviewed and authorized.',
    controls: 'New product review, version-level approval, and exception availability.',
    scope,
    expectedBehavior: 'These rules control the configured software governance workflow.',
    example: 'Require review for newly discovered products and decide whether versions need separate approval.',
    consequence: 'Changing a governance rule does not install, uninstall, or alter software on devices.',
  },
  'escalations': {
    name: 'Escalations',
    description: 'Configure reminders and escalation of overdue reviews.',
    controls: 'Reminder offsets, past-due thresholds, and authorized escalation recipients.',
    scope,
    expectedBehavior: 'The configured timing and recipients guide the reminder and escalation workflow.',
    example: 'Send a reminder before a review is due and escalate to a designated reviewer when overdue.',
    consequence: 'Confirm recipient access and notification expectations before changing the timing.',
  },
  'assessment-integration': {
    name: 'Assessment Integration',
    description: 'Configure the supported relationship between operations and assessments.',
    controls: 'The available assessment integration mode.',
    scope,
    expectedBehavior: 'Assessment integration is manual in the current Compliance Operations scope; this setting does not start background synchronization or automatic Assessment mutation.',
    example: 'Use the available manual integration mode when assessment imports require a deliberate action.',
    consequence: 'Unsupported automatic modes cannot be enabled here. Assessment imports remain deliberate authorized actions and this setting cannot rewrite prior assessment evidence.',
  },
  'data-sources': {
    name: 'Data Sources',
    description: 'Configure how connected sources contribute to operational inventory.',
    controls: 'Source visibility, published connection selection, freshness thresholds, and reconciliation cadence.',
    scope,
    expectedBehavior: 'A configured source can be collected through its permitted source synchronization workflow.',
    example: 'Select the published Intune connection for the current organization and review its freshness policy.',
    consequence: 'Visibility alone does not connect a source. Refresh reads Arty data; Sync contacts the configured source.',
  },
}

export function complianceSettingHelp(key: ComplianceSettingsSectionKey): SettingHelpMetadata {
  return complianceSettingsHelp[key]
}
