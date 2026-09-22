import type { ArtySecurityContext, ArtySessionValue } from '../../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../../auth/permissions'
import { applicationUsersScope } from './applicationUsersModel'
import type { ApplicationUserList, ApplicationUserDetail } from '../../../services/api/applicationUsers'

export const directoryTargetId = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'
export const directoryOtherId = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'
export const directoryUserId = 'cccccccc-cccc-cccc-cccc-cccccccccccc'
export const directoryRoleId = 'dddddddd-dddd-dddd-dddd-dddddddddddd'
export const directoryAssignmentId = 'eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee'
export const directoryReadTime = '2026-09-21T12:00:00Z'

export function directoryContext(overrides: Partial<ArtySecurityContext> = {}): ArtySecurityContext {
  return {
    organizationId: directoryTargetId, organizationName: 'Example target',
    targetOrganizationId: directoryTargetId, targetOrganizationName: 'Example target',
    actorOrganizationId: directoryTargetId, actorOrganizationName: 'Example target',
    role: 'Directory viewer', accessPath: 'DirectMember', designation: null,
    accessGrantId: null, token: 'fixture-token', permissions: [P.usersView], ...overrides,
  }
}

export function directoryScope(overrides: Partial<ArtySecurityContext> = {}) {
  const value = applicationUsersScope(directoryContext(overrides), 'fixture-session')
  if (!value) throw new Error('Invalid application directory scope fixture.')
  return value
}

export function directorySession(context: ArtySecurityContext | null = directoryContext()): ArtySessionValue {
  return {
    context, account: null, workspaces: [], workspaceSessionKey: 'fixture-session',
    preferredWorkspaceKey: null, initializing: false, busy: false, error: null,
    signIn: async () => undefined, selectWorkspace: async () => undefined,
    chooseWorkspace: () => undefined, signOut: async () => undefined, clearError: () => undefined,
  }
}

export function directoryList(overrides: Partial<ApplicationUserList> = {}): ApplicationUserList {
  return {
    targetKind: 'Organization', targetId: directoryTargetId, targetName: 'Example target',
    readAtUtc: directoryReadTime, page: 1, pageSize: 25, totalCount: 1,
    items: [{ userId: directoryUserId, displayName: 'Jordan Example', email: 'jordan@example.test',
      hasActiveAccess: true, primaryRoleName: 'Application reviewer',
      activeAssignmentCount: 1, hasDirectMembership: true }], ...overrides,
  }
}

export function directoryDetail(overrides: Partial<ApplicationUserDetail> = {}): ApplicationUserDetail {
  return {
    targetKind: 'Organization', targetId: directoryTargetId, targetName: 'Example target',
    readAtUtc: directoryReadTime, userId: directoryUserId, displayName: 'Jordan Example',
    email: 'jordan@example.test', accountActive: true, hasActiveAccess: true,
    createdAtUtc: directoryReadTime, assignmentCount: 1, assignmentsTruncated: false,
    assignments: [{
      assignmentId: directoryAssignmentId, accessPath: 'DirectMember', roleName: 'Application reviewer',
      roleId: directoryRoleId, actorOrganizationName: 'Example target', assessmentId: null,
      designation: null, isActive: true, createdAtUtc: directoryReadTime,
      effectiveFromUtc: null, expiresAtUtc: null, revokedAtUtc: null,
      rolePermissions: [{ key: 'artifact.view', displayName: 'View artifacts' }],
    }],
    authenticationLinks: [{ provider: 'Microsoft Entra ID', authorityOrganizationName: 'Example target',
      authorityEnabled: true, linkedAtUtc: directoryReadTime }], ...overrides,
  }
}
