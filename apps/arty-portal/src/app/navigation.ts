import {
  artyPermissions,
  hasPermission,
  type ArtyPermission,
} from '../auth/permissions'

export type AppNavigationItem = {
  label: string
  path: string
  permission: ArtyPermission | null
}

export const primaryNavigation:
  readonly AppNavigationItem[] = [
    {
      label: 'Dashboard',
      path: '/dashboard',
      permission: null,
    },
    {
      label: 'Assessments',
      path: '/assessments',
      permission:
        artyPermissions.assessmentView,
    },
    {
      label: 'Frameworks',
      path: '/frameworks',
      permission:
        artyPermissions.frameworkView,
    },
    {
      label: 'Artifacts',
      path: '/artifacts',
      permission:
        artyPermissions.artifactView,
    },
    {
      label: 'Evidence',
      path: '/evidence',
      permission:
        artyPermissions.artifactView,
    },
    {
      label: 'Findings',
      path: '/findings',
      permission:
        artyPermissions.assessmentView,
    },
    {
      label: 'POA&M',
      path: '/poam',
      permission:
        artyPermissions.assessmentView,
    },
    {
      label: 'SSP',
      path: '/ssp',
      permission:
        artyPermissions.assessmentView,
    },
    {
      label: 'Applicability',
      path: '/applicability',
      permission:
        artyPermissions.applicabilityView,
    },
    {
      label: 'Reports',
      path: '/reports',
      permission:
        artyPermissions.reportView,
    },
  ]
export const settingsNavigation:
  readonly AppNavigationItem[] = [
    {
      label: 'Settings',
      path: '/settings',
      permission:
        artyPermissions.organizationManage,
    },
  ]

export function navigationForPermissions(
  items:
    readonly AppNavigationItem[],
  permissions:
    readonly string[]
    | null
    | undefined,
) {
  return items.filter(
    item =>
      item.permission === null ||
      hasPermission(
        permissions,
        item.permission,
      ),
  )
}
