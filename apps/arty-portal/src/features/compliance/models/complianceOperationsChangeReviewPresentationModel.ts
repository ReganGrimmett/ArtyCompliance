const acronyms:
  Readonly<Record<string, string>> = {
    aad:
      'AAD',
    api:
      'API',
    cui:
      'CUI',
    id:
      'ID',
    ids:
      'IDs',
    ip:
      'IP',
    mfa:
      'MFA',
    os:
      'OS',
    pim:
      'PIM',
    rbac:
      'RBAC',
    sku:
      'SKU',
    upn:
      'UPN',
    url:
      'URL',
    urls:
      'URLs',
    utc:
      'UTC',
  }

const changeTypeLabels:
  Readonly<Record<string, string>> = {
    'users.new':
      'New user detected',
    'users.disabled':
      'User disabled',
    'users.deleted':
      'User deleted',
    'users.re-enabled':
      'User re-enabled',
    'users.license-changed':
      'User licenses changed',
    'users.user-type-changed':
      'User type changed',
    'users.guest-changed':
      'Guest status changed',
    'users.profile-changed':
      'User profile changed',
    'users.classification-changed':
      'User classification changed',

    'groups.member-added':
      'Group member added',
    'groups.member-removed':
      'Group member removed',
    'groups.owner-changed':
      'Group owner changed',
    'groups.privileged-assignment-changed':
      'Group privileged assignment changed',
    'groups.sharepoint-access-changed':
      'Group SharePoint access changed',

    'privileged.directory-role-changed':
      'Directory role assignment changed',
    'privileged.azure-rbac-changed':
      'Azure RBAC assignment changed',
    'privileged.pim-assignment-state-changed':
      'PIM assignment state changed',
    'privileged.assignment-path-changed':
      'Privilege assignment path changed',

    'devices.new':
      'New device detected',
    'devices.deleted':
      'Device deleted',
    'devices.classification-changed':
      'Device classification changed',
    'devices.missing-required-coverage':
      'Device missing required source coverage',

    'software.new-product':
      'New software product detected',
    'software.version-detected':
      'New software version detected',

    'service-accounts.governance-changed':
      'Service Account governance changed',
  }

const categoryLabels:
  Readonly<Record<string, string>> = {
    Users:
      'Users',
    Groups:
      'Groups',
    PrivilegedAccess:
      'Privileged Access',
    Devices:
      'Devices',
    Software:
      'Software',
    ServiceAccounts:
      'Service Accounts',
  }

const subjectLabels:
  Readonly<Record<string, string>> = {
    User:
      'User',
    Group:
      'Group',
    GroupMembership:
      'Group Membership',
    GroupOwner:
      'Group Owner',
    PrivilegedAssignment:
      'Privileged Assignment',
    Device:
      'Device',
    SoftwareProduct:
      'Software Product',
    SoftwareVersion:
      'Software Version',
    SoftwareInstallation:
      'Software Installation',
    ServiceAccount:
      'Service Account',
  }

const sourceLabels:
  Readonly<Record<string, string>> = {
    Entra:
      'Microsoft Entra ID',
    Intune:
      'Microsoft Intune',
    Defender:
      'Microsoft Defender for Endpoint',
    Azure:
      'Microsoft Azure',
    SharePoint:
      'Microsoft SharePoint',
    ComplianceOperationsGovernance:
      'Arty Governance',
    ComplianceOperationsAutomation:
      'Arty Automation',
  }

const eventLabels:
  Readonly<Record<string, string>> = {
    Generated:
      'Review created',
    Viewed:
      'Review viewed',
    Approved:
      'Change approved',
    Declined:
      'Change declined',
    Resolved:
      'Review resolved',
    SupportCaseAssociated:
      'Support case updated',
    LinkedWorkAssociated:
      'Remediation linked',
  }

const recipientResolutionLabels:
  Readonly<Record<string, string>> = {
    AlertRule:
      'Alert rule',
    Responsibility:
      'Responsibility routing',
  }

const fieldLabels:
  Readonly<Record<string, string>> = {
    accountEnabled:
      'Account Enabled',
    assignedLicenses:
      'Assigned Licenses',
    classificationKey:
      'Classification',
    previousClassificationKey:
      'Previous Classification',
    complianceState:
      'Compliance State',
    encryptionState:
      'Encryption State',
    displayName:
      'Display Name',
    displayVersion:
      'Version',
    groupDisplayName:
      'Group',
    hostName:
      'Host Name',
    isGuest:
      'Guest Account',
    isPimAssignment:
      'PIM Assignment',
    licenseIds:
      'License IDs',
    linkedWorkId:
      'Remediation ID',
    linkedWorkKind:
      'Remediation Type',
    missingSourceKeys:
      'Missing Sources',
    newStatus:
      'New Status',
    observedSourceKeys:
      'Observed Sources',
    operatingSystem:
      'Operating System',
    operatingSystemVersion:
      'Operating System Version',
    previousStatus:
      'Previous Status',
    publisher:
      'Publisher',
    reason:
      'Reason',
    requiredSourceKeys:
      'Required Sources',
    roleDisplayName:
      'Role',
    ruleKey:
      'Rule',
    scopeDisplayName:
      'Scope',
    serviceAccountClassification:
      'Service Account Classification',
    subjectObjectId:
      'Subject ID',
    subjectObjectKind:
      'Subject Type',
    supportCaseReference:
      'Support Case',
    supportCaseUrl:
      'Support Case URL',
    userPrincipalName:
      'User Principal Name',
    userType:
      'User Type',
  }

function humanize(
  value: string,
) {
  const normalized =
    value
      .trim()
      .replace(
        /([a-z0-9])([A-Z])/g,
        '$1 $2',
      )
      .replace(
        /([A-Z]+)([A-Z][a-z])/g,
        '$1 $2',
      )
      .replace(
        /[._-]+/g,
        ' ',
      )
      .replace(
        /\s+/g,
        ' ',
      )

  if (!normalized) {
    return 'Not available'
  }

  return normalized
    .split(
      ' ',
    )
    .map(
      token => {
        const acronym =
          acronyms[
            token.toLowerCase()
          ]

        if (acronym) {
          return acronym
        }

        return (
          token.charAt(
            0,
          ).toUpperCase() +
          token.slice(
            1,
          ).toLowerCase()
        )
      },
    )
    .join(
      ' ',
    )
}

export function
  complianceChangeReviewChangeTypeLabel(
    value: string,
  ) {
  return (
    changeTypeLabels[
      value
    ] ??
    humanize(
      value,
    )
  )
}

export function
  complianceChangeReviewCategoryLabel(
    value: string,
  ) {
  return (
    categoryLabels[
      value
    ] ??
    humanize(
      value,
    )
  )
}

export function
  complianceChangeReviewSubjectLabel(
    value: string,
  ) {
  return (
    subjectLabels[
      value
    ] ??
    humanize(
      value,
    )
  )
}

export function
  complianceChangeReviewSourceLabel(
    value:
      string
      | null,
  ) {
  if (!value) {
    return 'Not available'
  }

  return (
    sourceLabels[
      value
    ] ??
    humanize(
      value,
    )
  )
}

export function
  complianceChangeReviewSourceAuthorityLabel(
    sourceKey: string,
    sourceAuthorityKey: string,
  ) {
  if (
    sourceAuthorityKey ===
    'System'
  ) {
    return 'Arty system authority'
  }

  switch (
    sourceKey
  ) {
    case 'Entra':
      return 'Connected Entra tenant'
    case 'Intune':
      return 'Connected Intune tenant'
    case 'Defender':
      return 'Connected Defender tenant'
    case 'Azure':
      return 'Connected Azure tenant'
    case 'SharePoint':
      return 'Connected SharePoint tenant'
    default:
      return 'Configured source authority'
  }
}

export function
  complianceChangeReviewEventLabel(
    value: string,
  ) {
  return (
    eventLabels[
      value
    ] ??
    humanize(
      value,
    )
  )
}

export function
  complianceChangeReviewRecipientKindLabel(
    value: string,
  ) {
  switch (
    value
  ) {
    case 'User':
      return 'User'
    case 'Role':
      return 'Role'
    default:
      return humanize(
        value,
      )
  }
}

export function
  complianceChangeReviewRecipientResolutionLabel(
    value: string,
  ) {
  return (
    recipientResolutionLabels[
      value
    ] ??
    humanize(
      value,
    )
  )
}

export function
  complianceChangeReviewFieldLabel(
    value: string,
  ) {
  return (
    fieldLabels[
      value
    ] ??
    humanize(
      value,
    )
  )
}

export function
  complianceChangeReviewAccessContextLabel(
    accessPath:
      string
      | null,
    designation:
      string
      | null,
  ) {
  if (!accessPath) {
    return 'System or historical context'
  }

  if (
    accessPath ===
    'System'
  ) {
    return 'Arty system'
  }

  if (
    accessPath ===
    'DirectMember'
  ) {
    return 'Direct organization member'
  }

  if (
    accessPath ===
    'ProviderDelegated'
  ) {
    return designation
      ? `Provider delegated · ${humanize(
          designation,
        )}`
      : 'Provider delegated'
  }

  return humanize(
    accessPath,
  )
}
