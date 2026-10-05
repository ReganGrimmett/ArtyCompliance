import { canEnterArtimation } from '../features/artimation/artimationWorkspaceModel'
import {
  artyPermissions,
  hasPermission,
  type ArtyPermission,
} from '../auth/permissions'

import type {
  AccountCapabilities,
} from '../features/shared/enterprise/models/accountCapabilityModel'

export type NavigationAccountType =
  | 'provider'
  | 'organization'


export type AppNavigationItem = {
  label: string
  path: string
  permission: ArtyPermission | null
  requiredCapability?: keyof AccountCapabilities
  icon:
    | 'home'
    | 'assessment'
    | 'organization'
    | 'framework'
    | 'document'
    | 'artifact'
    | 'compliance'
    | 'task'
    | 'finding'
    | 'report'
    | 'agreement'
    | 'calendar'
    | 'automation'
    | 'provider'
    | 'admin'
}


const commonNavigation: readonly AppNavigationItem[] = [
  {
    label: 'Home',
    path: '/dashboard',
    permission: null,
    icon: 'home',
  },
  {
    label: 'Assessments',
    path: '/assessments',
    permission: artyPermissions.assessmentView,
    icon: 'assessment',
  },
  {
    label: 'Frameworks',
    path: '/frameworks',
    permission: artyPermissions.frameworkView,
    icon: 'framework',
  },
  {
    label: 'Documents',
    path: '/documents',
    permission: artyPermissions.assessmentView,
    icon: 'document',
  },
  {
    label: 'Artifacts',
    path: '/artifacts',
    permission: artyPermissions.artifactView,
    icon: 'artifact',
  },
  {
    label: 'Compliance Operations',
    path: '/compliance',
    permission: artyPermissions.complianceWorkspaceView,
    icon: 'compliance',
  },
  {
    label: 'Tasks / My Tasks',
    path: '/tasks',
    permission: artyPermissions.workView,
    icon: 'task',
  },
  {
    label: 'Findings / POA&M',
    path: '/findings',
    permission: artyPermissions.assessmentView,
    icon: 'finding',
  },
  {
    label: 'Reports & Analytics',
    path: '/reports',
    permission: artyPermissions.reportView,
    icon: 'report',
  },
  {
    label: 'Calendar',
    path: '/calendar',
    permission: null,
    icon: 'calendar',
  },
  {
    label: 'Notifications / Automation',
    path: '/notifications',
    permission: null,
    icon: 'automation',
  },
]


export const providerNavigation:
  readonly AppNavigationItem[] = [
    commonNavigation[0],
    commonNavigation[1],
    {
      label: 'Organizations',
      path: '/organizations',
      permission: artyPermissions.organizationManage,
      icon: 'organization',
    },
    commonNavigation[2],
    commonNavigation[3],
    commonNavigation[4],
    commonNavigation[5],
    commonNavigation[6],
    commonNavigation[7],
    commonNavigation[8],
    {
      label: 'Service Agreements',
      path: '/service-agreements',
      permission: artyPermissions.organizationManage,
      icon: 'agreement',
    },
    commonNavigation[9],
    commonNavigation[10],
    {
      label: 'Provider Operations',
      path: '/provider-operations',
      permission: artyPermissions.organizationManage,
      icon: 'provider',
    },
    {
      label: 'Admin',
      path: '/settings',
      permission: artyPermissions.organizationManage,
      icon: 'admin',
    },
  ]


export const organizationNavigation:
  readonly AppNavigationItem[] = [
    ...commonNavigation,
    {
      label: 'Admin',
      path: '/settings',
      permission: artyPermissions.organizationManage,
      icon: 'admin',
    },
  ]


export const primaryNavigation =
  providerNavigation


export const settingsNavigation:
  readonly AppNavigationItem[] = [
    {
      label: 'Settings',
      path: '/settings',
      permission: artyPermissions.organizationManage,
      icon: 'admin',
    },
  ]


export function navigationForAccountType(
  accountType: NavigationAccountType,
) {

  return accountType === 'provider'
    ? providerNavigation
    : organizationNavigation

}


export function navigationForPermissions(
  items:
    readonly AppNavigationItem[],
  permissions:
    readonly string[] | null | undefined,
  capabilities?: AccountCapabilities,
) {
  return items.filter(
    item => {

      const hasPermissionAccess =
        (item.path === '/compliance' && canEnterArtimation(permissions)) ||
        item.permission === null ||
        hasPermission(
          permissions,
          item.permission,
        )


      const hasCapabilityAccess =
        !item.requiredCapability ||
        capabilities?.[item.requiredCapability] !== false


      return (
        hasPermissionAccess &&
        hasCapabilityAccess
      )

    },
  )
}
