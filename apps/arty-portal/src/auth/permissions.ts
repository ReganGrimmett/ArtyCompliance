export const artyPermissions = {
  organizationView:
    'organization.view',

  organizationManage:
    'organization.manage',

  usersView:
    'users.view',

  usersManage:
    'users.manage',

  assessmentView:
    'assessment.view',

  frameworkView:
    'framework.view',

  frameworkManage:
    'framework.manage',

  frameworkPublish:
    'framework.publish',

  assessmentCreate:
    'assessment.create',

  assessmentManage:
    'assessment.manage',

  assessmentExecutionView:
    'assessment.execution.view',

  assessmentExecutionEdit:
    'assessment.execution.edit',

  assessmentExecutionDetermine:
    'assessment.execution.determine',

  findingView:
    'finding.view',

  workView: 'work.view',
  workCreate: 'work.create',
  workManage: 'work.manage',
  workAssign: 'work.assign',

  artifactView:
    'artifact.view',

  artifactUpload:
    'artifact.upload',

  artifactReview:
    'artifact.review',

  artifactApprove:
    'artifact.approve',
  artifactDownload:
    'artifact.download',

  artifactReuse:
    'artifact.reuse',

  artifactGovernanceManage:
    'artifact.governance.manage',

  artifactRetentionManage:
    'artifact.retention.manage',

  artifactFinalize:
    'artifact.finalize',

  applicabilityView:
    'applicability.view',

  applicabilityCatalogManage:
    'applicability.catalog.manage',

  applicabilityScopeManage:
    'applicability.scope.manage',

  applicabilitySettingsManage:
    'applicability.settings.manage',

  reportView:
    'report.view',

  reportExport:
    'report.export',
} as const

export type ArtyPermission =
  (typeof artyPermissions)[
    keyof typeof artyPermissions
  ]

export function hasPermission(
  permissions:
    readonly string[]
    | null
    | undefined,
  requiredPermission: string,
) {
  if (
    !requiredPermission ||
    !requiredPermission.trim()
  ) {
    return false
  }

  return Boolean(
    permissions?.includes(
      requiredPermission,
    ),
  )
}

export function hasAnyPermission(
  permissions:
    readonly string[]
    | null
    | undefined,
  requiredPermissions:
    readonly string[],
) {
  if (
    requiredPermissions.length === 0
  ) {
    return false
  }

  return requiredPermissions.some(
    permission =>
      hasPermission(
        permissions,
        permission,
      ),
  )
}

export function hasAllPermissions(
  permissions:
    readonly string[]
    | null
    | undefined,
  requiredPermissions:
    readonly string[],
) {
  if (
    requiredPermissions.length === 0
  ) {
    return false
  }

  return requiredPermissions.every(
    permission =>
      hasPermission(
        permissions,
        permission,
      ),
  )
}
