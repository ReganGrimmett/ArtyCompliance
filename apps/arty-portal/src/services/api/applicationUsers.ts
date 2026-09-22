import { apiClient } from './client'
import type { AxiosRequestConfig } from 'axios'
import {
  applicationUsersScopeKey, applicationUserQueryParams,
  isApplicationUserId, isDirectoryGuid,
  type ApplicationUsersScope, type ApplicationUserQuery,
} from '../../features/admin/users/applicationUsersModel'

export type ApplicationUserItem = Readonly<{
  userId: string
  displayName: string
  email: string | null
  hasActiveAccess: boolean
  primaryRoleName: string | null
  activeAssignmentCount: number
  hasDirectMembership: boolean
}>

export type ApplicationUserList = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  targetName: string
  readAtUtc: string
  page: number
  pageSize: number
  totalCount: number
  items: readonly ApplicationUserItem[]
}>

export type ApplicationUserAssignment = Readonly<{
  assignmentId: string
  accessPath: string
  roleName: string
  roleId: string
  actorOrganizationName: string | null
  assessmentId: string | null
  designation: string | null
  isActive: boolean
  createdAtUtc: string
  effectiveFromUtc: string | null
  expiresAtUtc: string | null
  revokedAtUtc: string | null
  rolePermissions: readonly Readonly<{ key: string; displayName: string }>[]
}>

export type ApplicationUserDetail = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  targetName: string
  readAtUtc: string
  userId: string
  displayName: string
  email: string | null
  accountActive: boolean
  hasActiveAccess: boolean
  createdAtUtc: string
  assignmentCount: number
  assignmentsTruncated: boolean
  assignments: readonly ApplicationUserAssignment[]
  authenticationLinks: readonly Readonly<{
    provider: string
    authorityOrganizationName: string
    authorityEnabled: boolean
    linkedAtUtc: string
  }>[]
}>

export type ApplicationPrincipalOption = Readonly<{
  kind: 'User' | 'Role'
  id: string
  displayName: string
  detail: string | null
}>
export type ApplicationPrincipalKind = ApplicationPrincipalOption['kind']

function object(value: unknown): value is Record<string, unknown> {
  return !!value && typeof value === 'object' && !Array.isArray(value)
}
function record(value: unknown): Record<string, unknown> {
  if (!object(value)) throw new Error('The application directory response is invalid.')
  return value
}
function string(value: unknown): string {
  if (typeof value !== 'string') throw new Error('The directory returned an invalid text field.')
  return value
}
function optionalString(value: unknown): string | null {
  return value === null ? null : string(value)
}
function boolean(value: unknown): boolean {
  if (typeof value !== 'boolean') throw new Error('The directory returned an invalid status.')
  return value
}
function integer(value: unknown): number {
  if (typeof value !== 'number' || !Number.isSafeInteger(value) || value < 0)
    throw new Error('The directory returned an invalid count.')
  return value
}
function date(value: unknown): string {
  const text = string(value)
  if (!Number.isFinite(Date.parse(text))) throw new Error('The directory returned an invalid date.')
  return text
}
function optionalDate(value: unknown): string | null {
  return value === null ? null : date(value)
}
function id(value: unknown): string {
  if (!isDirectoryGuid(value)) throw new Error('The directory returned an invalid identifier.')
  return value
}
function userId(value: unknown): string {
  if (!isApplicationUserId(value)) throw new Error('The directory returned an invalid user identifier.')
  return value
}
function array(value: unknown, maximum: number): unknown[] {
  if (!Array.isArray(value) || value.length > maximum)
    throw new Error('The directory returned an invalid collection.')
  return value
}
function target(value: Record<string, unknown>, issued: ApplicationUsersScope) {
  if (value.targetKind !== issued.target.kind || value.targetId !== issued.target.id)
    throw new Error('The directory response belongs to a different target.')
  return { targetKind: issued.target.kind, targetId: issued.target.id }
}

async function read(
  readScope: () => ApplicationUsersScope | null,
  suffix: string,
  signal?: AbortSignal,
) {
  const issued = readScope()
  if (!issued || signal?.aborted) throw new Error('An authorized application directory target is required.')
  const key = applicationUsersScopeKey(issued)
  const response = await apiClient.get<unknown>(
    `/api/admin/targets/${issued.target.kind}/${encodeURIComponent(issued.target.id)}/users${suffix}`,
    {
      signal,
      headers: { Authorization: `Bearer ${issued.context.token}` },
      // The shared client applies its active token in a request interceptor.
      // Validate at dispatch time, after that interceptor, rather than assuming
      // a per-request header will override the established client behavior.
      transformRequest: [(data, headers) => {
        const current = readScope()
        if (!current || signal?.aborted ||
            applicationUsersScopeKey(current) !== key ||
            current.context.token !== issued.context.token ||
            headers.get('Authorization') !== `Bearer ${issued.context.token}`)
          throw new Error('The workspace changed before the application directory request was sent.')
        return data
      }],
    },
  )
  const current = readScope()
  if (!current || signal?.aborted || applicationUsersScopeKey(current) !== key ||
      current.context.token !== issued.context.token)
    throw new Error('The workspace changed while the application directory was loading.')
  const value = record(response.data)
  target(value, issued)
  return { value, issued }
}

export async function getApplicationUsers(
  readScope: () => ApplicationUsersScope | null,
  query: ApplicationUserQuery,
  signal?: AbortSignal,
): Promise<ApplicationUserList> {
  const { value, issued } = await read(readScope, `?${applicationUserQueryParams(query)}`, signal)
  const page = integer(value.page)
  const pageSize = integer(value.pageSize)
  if (page !== query.page || pageSize !== query.pageSize || page < 1 || pageSize < 1 || pageSize > 100)
    throw new Error('The directory returned an unexpected page.')
  const items = array(value.items, pageSize).map(raw => {
    const item = record(raw)
    return {
      userId: userId(item.userId), displayName: string(item.displayName),
      email: optionalString(item.email), hasActiveAccess: boolean(item.hasActiveAccess),
      primaryRoleName: optionalString(item.primaryRoleName),
      activeAssignmentCount: integer(item.activeAssignmentCount),
      hasDirectMembership: boolean(item.hasDirectMembership),
    }
  })
  if (new Set(items.map(item => item.userId)).size !== items.length)
    throw new Error('The directory returned duplicate application users.')
  return {
    ...target(value, issued), targetName: string(value.targetName),
    readAtUtc: date(value.readAtUtc), page, pageSize, totalCount: integer(value.totalCount), items,
  }
}

export async function getApplicationUserDetail(
  readScope: () => ApplicationUsersScope | null,
  selectedUserId: string,
  signal?: AbortSignal,
): Promise<ApplicationUserDetail> {
  if (!isApplicationUserId(selectedUserId)) throw new Error('Invalid application user identifier.')
  const { value, issued } = await read(readScope, `/${encodeURIComponent(selectedUserId)}`, signal)
  if (value.userId !== selectedUserId) throw new Error('The directory returned a different application user.')
  const assignments = array(value.assignments, 200).map(raw => {
    const assignment = record(raw)
    const accessPath = string(assignment.accessPath)
    if (!['DirectMember', 'ProviderDelegated', 'ExternalGrant'].includes(accessPath))
      throw new Error('The directory returned an unknown access path.')
    return {
      assignmentId: id(assignment.assignmentId), accessPath,
      roleName: string(assignment.roleName), roleId: id(assignment.roleId),
      actorOrganizationName: optionalString(assignment.actorOrganizationName),
      assessmentId: assignment.assessmentId === null ? null : id(assignment.assessmentId),
      designation: optionalString(assignment.designation), isActive: boolean(assignment.isActive),
      createdAtUtc: date(assignment.createdAtUtc), effectiveFromUtc: optionalDate(assignment.effectiveFromUtc),
      expiresAtUtc: optionalDate(assignment.expiresAtUtc), revokedAtUtc: optionalDate(assignment.revokedAtUtc),
      rolePermissions: array(assignment.rolePermissions, 10000).map(permission => {
        const item = record(permission)
        return { key: string(item.key), displayName: string(item.displayName) }
      }),
    }
  })
  return {
    ...target(value, issued), targetName: string(value.targetName),
    readAtUtc: date(value.readAtUtc), userId: userId(value.userId),
    displayName: string(value.displayName), email: optionalString(value.email),
    accountActive: boolean(value.accountActive), hasActiveAccess: boolean(value.hasActiveAccess),
    createdAtUtc: date(value.createdAtUtc), assignmentCount: integer(value.assignmentCount),
    assignmentsTruncated: boolean(value.assignmentsTruncated), assignments,
    authenticationLinks: array(value.authenticationLinks, 50).map(raw => {
      const item = record(raw)
      return {
        provider: string(item.provider), authorityOrganizationName: string(item.authorityOrganizationName),
        authorityEnabled: boolean(item.authorityEnabled), linkedAtUtc: date(item.linkedAtUtc),
      }
    }),
  }
}

export async function getApplicationPrincipalOptions(
  readScope: () => ApplicationUsersScope | null,
  kind: ApplicationPrincipalKind,
  search: string,
  signal?: AbortSignal,
): Promise<readonly ApplicationPrincipalOption[]> {
  const params = new URLSearchParams({ search: search.slice(0, 200), take: '25' })
  const { value } = await read(readScope, `/selectors/${kind}?${params}`, signal)
  if (value.kind !== kind) throw new Error('The directory returned the wrong principal type.')
  return array(value.items, 25).map(raw => {
    const item = record(raw)
    if (item.kind !== kind) throw new Error('The directory returned a mixed principal type.')
    return { kind, id: kind === 'Role' ? id(item.id) : userId(item.id),
      displayName: string(item.displayName), detail: optionalString(item.detail) }
  })
}

export type ApplicationUserSyncAuthorityOption = Readonly<{
  identityProviderId: string
  displayName: string
}>

export type ApplicationUserSyncConnectionOption = Readonly<{
  connectionId: string
  connectionVersionId: string
  displayName: string
  versionNumber: number
  cloudEnvironment: string
}>

export type ApplicationUserSyncRoleOption = Readonly<{
  roleId: string
  displayName: string
  description: string | null
}>

export type ApplicationUserSyncConfigurationOptions = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  enterpriseApplicationId: string
  enterpriseApplicationName: string
  authorities: readonly ApplicationUserSyncAuthorityOption[]
  connections: readonly ApplicationUserSyncConnectionOption[]
  roles: readonly ApplicationUserSyncRoleOption[]
}>

export type ApplicationUserSyncSourceVersion = Readonly<{
  id: string
  versionNumber: number
  isEnabled: boolean
  connectionId: string
  connectionVersionId: string
  connectionFingerprint: string
  directoryTenantId: string
  authorityIssuer: string
  servicePrincipalId: string
  applicationName: string
  assignmentRequired: boolean
  initialRoleId: string
  initialRoleName: string
  rolePermissionsFingerprint: string
  assignmentPreviewCompletedAtUtc: string
  approvedByUserId: string
  actorOrganizationId: string | null
  accessPath: string
  designation: string | null
  accessGrantId: string | null
  reason: string
  createdAtUtc: string
}>

export type ApplicationUserSyncSource = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  sourceId: string
  identityProviderId: string
  enterpriseApplicationId: string
  concurrencyToken: string
  currentVersionNumber: number
  version: ApplicationUserSyncSourceVersion
  configurationStatus: 'Approved' | 'Disabled'
  provisioningPerformedByThisOperation: boolean
}>

export type ApplicationUserSyncSources = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  page: number
  pageSize: number
  totalCount: number
  items: readonly ApplicationUserSyncSource[]
}>

export type ApplicationUserSyncHealth = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  sourceId: string
  configurationStatus: 'Approved' | 'Disabled'
  currentVersionNumber: number
  sourceConcurrencyToken: string
  runStatus: 'NeverRun' | 'Running' | 'Succeeded' | 'Failed'
  lastStartedAtUtc: string | null
  lastCompletedAtUtc: string | null
  lastSucceededAtUtc: string | null
  currentPrincipalCount: number
  failureStatusCode: number | null
  failureCode: string | null
  failureMessage: string | null
}>

export type ApplicationUserSyncRun = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  sourceId: string
  runId: string
  sourceVersionId: string
  sourceVersionNumber: number
  status: 'Running' | 'Succeeded' | 'Failed'
  startedAtUtc: string
  completedAtUtc: string | null
  observedUserCount: number
  eligibleDirectoryUserCount: number
  createdUserCount: number
  updatedUserCount: number
  createdIdentityCount: number
  createdMembershipCount: number
  removedMembershipCount: number
  preservedMembershipCount: number
  canonicalInactiveUserCount: number
  disabledDirectoryUserCount: number
  currentPrincipalCount: number
  pagesRead: number
  ignoredServicePrincipalAssignments: number
  ignoredNonUserGroupMembers: number
  failureStatusCode: number | null
  failureCode: string | null
  failureMessage: string | null
  wasReplay: boolean
}>

export type ApplicationUserSyncRuns = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  sourceId: string
  items: readonly ApplicationUserSyncRun[]
}>

export type ApplicationUserSyncSourceHistory = Readonly<{
  targetKind: 'ProviderSelf' | 'Organization'
  targetId: string
  sourceId: string
  items: readonly ApplicationUserSyncSourceVersion[]
  nextBeforeVersion: number | null
}>

function positiveInteger(value: unknown): number {
  const result = integer(value)
  if (result < 1) throw new Error('The synchronization response returned an invalid version.')
  return result
}

function nullableInteger(value: unknown): number | null {
  return value === null ? null : integer(value)
}

function optionalId(value: unknown): string | null {
  return value === null ? null : id(value)
}

function oneOf<T extends string>(value: unknown, allowed: readonly T[], label: string): T {
  const result = string(value)
  if (!allowed.includes(result as T))
    throw new Error(`The synchronization response returned an invalid ${label}.`)
  return result as T
}

function parseSyncVersion(value: unknown): ApplicationUserSyncSourceVersion {
  const item = record(value)
  return {
    id: id(item.id),
    versionNumber: positiveInteger(item.versionNumber),
    isEnabled: boolean(item.isEnabled),
    connectionId: id(item.connectionId),
    connectionVersionId: id(item.connectionVersionId),
    connectionFingerprint: string(item.connectionFingerprint),
    directoryTenantId: id(item.directoryTenantId),
    authorityIssuer: string(item.authorityIssuer),
    servicePrincipalId: id(item.servicePrincipalId),
    applicationName: string(item.applicationName),
    assignmentRequired: boolean(item.assignmentRequired),
    initialRoleId: id(item.initialRoleId),
    initialRoleName: string(item.initialRoleName),
    rolePermissionsFingerprint: string(item.rolePermissionsFingerprint),
    assignmentPreviewCompletedAtUtc: date(item.assignmentPreviewCompletedAtUtc),
    approvedByUserId: userId(item.approvedByUserId),
    actorOrganizationId: optionalId(item.actorOrganizationId),
    accessPath: string(item.accessPath),
    designation: optionalString(item.designation),
    accessGrantId: optionalId(item.accessGrantId),
    reason: string(item.reason),
    createdAtUtc: date(item.createdAtUtc),
  }
}

function parseSyncSource(
  value: unknown,
  issued: ApplicationUsersScope,
): ApplicationUserSyncSource {
  const item = record(value)
  target(item, issued)
  const sourceId = id(item.sourceId)
  const version = parseSyncVersion(item.version)
  const currentVersionNumber = positiveInteger(item.currentVersionNumber)
  if (version.versionNumber !== currentVersionNumber)
    throw new Error('The synchronization source returned a stale current version.')
  return {
    ...target(item, issued),
    sourceId,
    identityProviderId: id(item.identityProviderId),
    enterpriseApplicationId: id(item.enterpriseApplicationId),
    concurrencyToken: id(item.concurrencyToken),
    currentVersionNumber,
    version,
    configurationStatus: oneOf(item.configurationStatus, ['Approved', 'Disabled'] as const, 'configuration status'),
    provisioningPerformedByThisOperation: boolean(item.provisioningPerformedByThisOperation),
  }
}

function parseSyncRun(
  value: unknown,
  issued: ApplicationUsersScope,
  expectedSourceId: string,
): ApplicationUserSyncRun {
  const item = record(value)
  target(item, issued)
  if (id(item.sourceId) !== expectedSourceId)
    throw new Error('The synchronization result belongs to a different source.')
  return {
    ...target(item, issued),
    sourceId: expectedSourceId,
    runId: id(item.runId),
    sourceVersionId: id(item.sourceVersionId),
    sourceVersionNumber: positiveInteger(item.sourceVersionNumber),
    status: oneOf(item.status, ['Running', 'Succeeded', 'Failed'] as const, 'run status'),
    startedAtUtc: date(item.startedAtUtc),
    completedAtUtc: optionalDate(item.completedAtUtc),
    observedUserCount: integer(item.observedUserCount),
    eligibleDirectoryUserCount: integer(item.eligibleDirectoryUserCount),
    createdUserCount: integer(item.createdUserCount),
    updatedUserCount: integer(item.updatedUserCount),
    createdIdentityCount: integer(item.createdIdentityCount),
    createdMembershipCount: integer(item.createdMembershipCount),
    removedMembershipCount: integer(item.removedMembershipCount),
    preservedMembershipCount: integer(item.preservedMembershipCount),
    canonicalInactiveUserCount: integer(item.canonicalInactiveUserCount),
    disabledDirectoryUserCount: integer(item.disabledDirectoryUserCount),
    currentPrincipalCount: integer(item.currentPrincipalCount),
    pagesRead: integer(item.pagesRead),
    ignoredServicePrincipalAssignments: integer(item.ignoredServicePrincipalAssignments),
    ignoredNonUserGroupMembers: integer(item.ignoredNonUserGroupMembers),
    failureStatusCode: nullableInteger(item.failureStatusCode),
    failureCode: optionalString(item.failureCode),
    failureMessage: optionalString(item.failureMessage),
    wasReplay: boolean(item.wasReplay),
  }
}

function mutationConfig(
  readScope: () => ApplicationUsersScope | null,
  issued: ApplicationUsersScope,
  key: string,
  signal?: AbortSignal,
): AxiosRequestConfig {
  return {
    signal,
    headers: { Authorization: `Bearer ${issued.context.token}` },
    transformRequest: [(data, headers) => {
      const current = readScope()
      if (!current || signal?.aborted ||
          applicationUsersScopeKey(current) !== key ||
          current.context.token !== issued.context.token ||
          headers.get('Authorization') !== `Bearer ${issued.context.token}`)
        throw new Error('The workspace changed before the application-user management request was sent.')
      return data
    }],
  }
}

async function mutateApplicationUsers(
  readScope: () => ApplicationUsersScope | null,
  method: 'post' | 'put',
  suffix: string,
  payload: unknown,
  signal?: AbortSignal,
) {
  const issued = readScope()
  if (!issued || signal?.aborted)
    throw new Error('An authorized application-user management target is required.')
  if (!issued.context.permissions.includes('users.manage'))
    throw new Error('Application-user management permission is required.')
  const key = applicationUsersScopeKey(issued)
  const url = `/api/admin/targets/${issued.target.kind}/${encodeURIComponent(issued.target.id)}/users${suffix}`
  const config = mutationConfig(readScope, issued, key, signal)
  const response = method === 'put'
    ? await apiClient.put<unknown>(url, payload, config)
    : await apiClient.post<unknown>(url, payload, config)
  const current = readScope()
  if (!current || signal?.aborted ||
      applicationUsersScopeKey(current) !== key ||
      current.context.token !== issued.context.token)
    throw new Error('The workspace changed while the application-user management request was running.')
  return { value: record(response.data), issued }
}

export async function getApplicationUserSyncConfigurationOptions(
  readScope: () => ApplicationUsersScope | null,
  signal?: AbortSignal,
): Promise<ApplicationUserSyncConfigurationOptions> {
  const { value, issued } = await read(readScope, '/synchronization/options', signal)
  const authorities = array(value.authorities, 10).map(raw => {
    const item = record(raw)
    return { identityProviderId: id(item.identityProviderId), displayName: string(item.displayName) }
  })
  const connections = array(value.connections, 100).map(raw => {
    const item = record(raw)
    return {
      connectionId: id(item.connectionId),
      connectionVersionId: id(item.connectionVersionId),
      displayName: string(item.displayName),
      versionNumber: positiveInteger(item.versionNumber),
      cloudEnvironment: string(item.cloudEnvironment),
    }
  })
  const roles = array(value.roles, 100).map(raw => {
    const item = record(raw)
    return { roleId: id(item.roleId), displayName: string(item.displayName), description: optionalString(item.description) }
  })
  for (const values of [
    authorities.map(item => item.identityProviderId),
    connections.map(item => `${item.connectionId}:${item.connectionVersionId}`),
    roles.map(item => item.roleId),
  ]) {
    if (new Set(values).size !== values.length)
      throw new Error('The synchronization options returned duplicate identities.')
  }
  return {
    ...target(value, issued),
    enterpriseApplicationId: id(value.enterpriseApplicationId),
    enterpriseApplicationName: string(value.enterpriseApplicationName),
    authorities,
    connections,
    roles,
  }
}

export async function getApplicationUserSyncSources(
  readScope: () => ApplicationUsersScope | null,
  signal?: AbortSignal,
): Promise<ApplicationUserSyncSources> {
  const { value, issued } = await read(
    readScope,
    '/synchronization/sources?page=1&pageSize=100',
    signal,
  )
  const items = array(value.items, 100).map(raw => parseSyncSource(raw, issued))
  if (new Set(items.map(item => item.sourceId)).size !== items.length)
    throw new Error('The synchronization source list returned duplicate sources.')
  const page = positiveInteger(value.page)
  const pageSize = positiveInteger(value.pageSize)
  if (page !== 1 || pageSize !== 100)
    throw new Error('The synchronization source list returned unexpected paging.')
  return {
    ...target(value, issued),
    page,
    pageSize,
    totalCount: integer(value.totalCount),
    items,
  }
}

export async function getApplicationUserSyncHealth(
  readScope: () => ApplicationUsersScope | null,
  sourceId: string,
  signal?: AbortSignal,
): Promise<ApplicationUserSyncHealth> {
  if (!isDirectoryGuid(sourceId)) throw new Error('Invalid synchronization source identifier.')
  const { value, issued } = await read(
    readScope,
    `/synchronization/sources/${encodeURIComponent(sourceId)}/health`,
    signal,
  )
  if (id(value.sourceId) !== sourceId)
    throw new Error('The synchronization health belongs to another source.')
  return {
    ...target(value, issued),
    sourceId,
    configurationStatus: oneOf(value.configurationStatus, ['Approved', 'Disabled'] as const, 'configuration status'),
    currentVersionNumber: positiveInteger(value.currentVersionNumber),
    sourceConcurrencyToken: id(value.sourceConcurrencyToken),
    runStatus: oneOf(value.runStatus, ['NeverRun', 'Running', 'Succeeded', 'Failed'] as const, 'run status'),
    lastStartedAtUtc: optionalDate(value.lastStartedAtUtc),
    lastCompletedAtUtc: optionalDate(value.lastCompletedAtUtc),
    lastSucceededAtUtc: optionalDate(value.lastSucceededAtUtc),
    currentPrincipalCount: integer(value.currentPrincipalCount),
    failureStatusCode: nullableInteger(value.failureStatusCode),
    failureCode: optionalString(value.failureCode),
    failureMessage: optionalString(value.failureMessage),
  }
}

export async function getApplicationUserSyncRuns(
  readScope: () => ApplicationUsersScope | null,
  sourceId: string,
  signal?: AbortSignal,
): Promise<ApplicationUserSyncRuns> {
  if (!isDirectoryGuid(sourceId)) throw new Error('Invalid synchronization source identifier.')
  const { value, issued } = await read(
    readScope,
    `/synchronization/sources/${encodeURIComponent(sourceId)}/runs?take=25`,
    signal,
  )
  if (id(value.sourceId) !== sourceId)
    throw new Error('The synchronization history belongs to another source.')
  const items = array(value.items, 25).map(raw => parseSyncRun(raw, issued, sourceId))
  if (new Set(items.map(item => item.runId)).size !== items.length)
    throw new Error('The synchronization run history returned duplicate runs.')
  return { ...target(value, issued), sourceId, items }
}

export async function getApplicationUserSyncSourceHistory(
  readScope: () => ApplicationUsersScope | null,
  sourceId: string,
  signal?: AbortSignal,
): Promise<ApplicationUserSyncSourceHistory> {
  if (!isDirectoryGuid(sourceId)) throw new Error('Invalid synchronization source identifier.')
  const { value, issued } = await read(
    readScope,
    `/synchronization/sources/${encodeURIComponent(sourceId)}/versions?take=25`,
    signal,
  )
  if (id(value.sourceId) !== sourceId)
    throw new Error('The synchronization configuration history belongs to another source.')
  const items = array(value.items, 25).map(parseSyncVersion)
  const nextBeforeVersion = value.nextBeforeVersion === null ? null : positiveInteger(value.nextBeforeVersion)
  return { ...target(value, issued), sourceId, items, nextBeforeVersion }
}

export async function approveApplicationUserSyncSource(
  readScope: () => ApplicationUsersScope | null,
  sourceId: string,
  request: Readonly<{
    idempotencyKey: string
    expectedConcurrencyToken: string | null
    identityProviderId: string
    enterpriseApplicationId: string
    connectionId: string
    connectionVersionId: string
    initialRoleId: string
    reason: string
  }>,
  signal?: AbortSignal,
): Promise<ApplicationUserSyncSource> {
  if (!isDirectoryGuid(sourceId)) throw new Error('Invalid synchronization source identifier.')
  const { value, issued } = await mutateApplicationUsers(
    readScope,
    'put',
    `/synchronization/sources/${encodeURIComponent(sourceId)}`,
    request,
    signal,
  )
  const source = parseSyncSource(value.source, issued)
  if (source.sourceId !== sourceId)
    throw new Error('The synchronization source update returned another source.')
  return source
}

export async function disableApplicationUserSyncSource(
  readScope: () => ApplicationUsersScope | null,
  sourceId: string,
  request: Readonly<{
    idempotencyKey: string
    expectedConcurrencyToken: string
    reason: string
  }>,
  signal?: AbortSignal,
): Promise<ApplicationUserSyncSource> {
  if (!isDirectoryGuid(sourceId)) throw new Error('Invalid synchronization source identifier.')
  const { value, issued } = await mutateApplicationUsers(
    readScope,
    'post',
    `/synchronization/sources/${encodeURIComponent(sourceId)}/disable`,
    request,
    signal,
  )
  const source = parseSyncSource(value.source, issued)
  if (source.sourceId !== sourceId)
    throw new Error('The synchronization source disable returned another source.')
  return source
}

export async function synchronizeApplicationUsers(
  readScope: () => ApplicationUsersScope | null,
  sourceId: string,
  request: Readonly<{
    idempotencyKey: string
    expectedSourceConcurrencyToken: string
    reason: string
  }>,
  signal?: AbortSignal,
): Promise<ApplicationUserSyncRun> {
  if (!isDirectoryGuid(sourceId)) throw new Error('Invalid synchronization source identifier.')
  const { value, issued } = await mutateApplicationUsers(
    readScope,
    'post',
    `/synchronization/sources/${encodeURIComponent(sourceId)}/sync`,
    request,
    signal,
  )
  return parseSyncRun(value, issued, sourceId)
}
