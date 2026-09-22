import type { ArtySecurityContext } from '../../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../../auth/permissions'

export type ApplicationUsersTarget = Readonly<{
  kind: 'Organization' | 'ProviderSelf'
  id: string
}>

export type ApplicationUsersScope = Readonly<{
  sessionKey: string
  target: ApplicationUsersTarget
  context: ArtySecurityContext
}>

export type ApplicationUserQuery = Readonly<{
  search: string
  status: 'All' | 'Active' | 'Inactive'
  sort: 'name' | 'email'
  direction: 'asc' | 'desc'
  page: number
  pageSize: number
  roleId: string | null
}>

export const applicationUsersBasePath = '/admin/users'

function isApplicationUserControlCharacter(character: string): boolean {
  const code = character.charCodeAt(0)
  return code < 0x20 || code === 0x7f
}

export const isApplicationUserId = (value: unknown): value is string =>
  typeof value === 'string' && value.trim().length > 0 &&
  value.length <= 450 &&
  !Array.from(value).some(isApplicationUserControlCharacter)

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
export const isDirectoryGuid = (value: unknown): value is string =>
  typeof value === 'string' && guid.test(value) &&
  value.toLowerCase() !== '00000000-0000-0000-0000-000000000000'

export function applicationUsersScope(
  context: ArtySecurityContext | null,
  sessionKey: string | null,
): ApplicationUsersScope | null {
  if (!context || !sessionKey || !isDirectoryGuid(context.targetOrganizationId) ||
      !isDirectoryGuid(context.actorOrganizationId) || !context.token ||
      !context.permissions.includes(P.usersView)) return null
  if (context.accessPath === 'DirectMember') {
    if (context.actorOrganizationId !== context.targetOrganizationId ||
        context.accessGrantId !== null || context.designation !== null) return null
    return {
      sessionKey, context,
      target: {
        kind: context.permissions.includes(P.providerOperationsView) ? 'ProviderSelf' : 'Organization',
        id: context.targetOrganizationId,
      },
    }
  }
  if (context.accessPath !== 'ProviderDelegated' ||
      context.actorOrganizationId === context.targetOrganizationId ||
      !isDirectoryGuid(context.accessGrantId)) return null
  return { sessionKey, context, target: { kind: 'Organization', id: context.targetOrganizationId } }
}

export function applicationUsersScopeKey(scope: ApplicationUsersScope): string {
  return JSON.stringify([
    scope.sessionKey, scope.target.kind, scope.target.id,
    scope.context.actorOrganizationId, scope.context.accessPath,
    scope.context.accessGrantId, scope.context.designation,
    [...scope.context.permissions].sort(),
  ])
}

function boundedInteger(value: string | null, fallback: number, maximum: number) {
  if (!value || !/^[1-9][0-9]*$/.test(value)) return fallback
  const result = Number(value)
  return Number.isSafeInteger(result) && result <= maximum ? result : fallback
}

export function parseApplicationUserQuery(params: URLSearchParams): ApplicationUserQuery {
  const role = params.get('roleId')
  const status = params.get('status')
  return {
    search: Array.from(params.get('search') ?? '')
      .filter(character => !isApplicationUserControlCharacter(character))
      .join('')
      .slice(0, 200),
    status: status === 'Active' || status === 'Inactive' ? status : 'All',
    sort: params.get('sort') === 'email' ? 'email' : 'name',
    direction: params.get('direction') === 'desc' ? 'desc' : 'asc',
    page: boundedInteger(params.get('page'), 1, 100000),
    pageSize: boundedInteger(params.get('pageSize'), 25, 100),
    roleId: isDirectoryGuid(role) ? role : null,
  }
}

export function applicationUserQueryParams(query: ApplicationUserQuery): URLSearchParams {
  const params = new URLSearchParams({
    status: query.status, sort: query.sort, direction: query.direction,
    page: String(query.page), pageSize: String(query.pageSize),
  })
  if (query.search.trim()) params.set('search', query.search.trim())
  if (query.roleId) params.set('roleId', query.roleId)
  return params
}

export function applicationUserDetailPath(userId: string, query?: ApplicationUserQuery): string {
  if (!isApplicationUserId(userId)) throw new Error('Invalid application user identifier.')
  return `${applicationUsersBasePath}/${encodeURIComponent(userId)}${
    query ? `?${applicationUserQueryParams(query)}` : ''
  }`
}

export function applicationAccessPathLabel(value: string) {
  switch (value) {
    case 'DirectMember': return 'Organization membership'
    case 'ProviderDelegated': return 'Provider delegated access'
    case 'ExternalGrant': return 'External access grant'
    default: return 'Unrecognized access path'
  }
}
