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

  frameworkView: 'framework.view',
  assessmentCreate:
    'assessment.create',

  assessmentManage:
    'assessment.manage',

  artifactView:
    'artifact.view',

  artifactUpload:
    'artifact.upload',

  artifactReview:
    'artifact.review',

  artifactApprove:
    'artifact.approve',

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