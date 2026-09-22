import { describe, expect, it } from 'vitest'
import { artyPermissions as P } from '../../../auth/permissions'
import {
  applicationUsersScope, applicationUsersScopeKey, parseApplicationUserQuery,
  applicationUserQueryParams, applicationUserDetailPath, applicationAccessPathLabel,
} from './applicationUsersModel'
import {
  directoryContext, directoryScope, directoryTargetId, directoryOtherId, directoryUserId, directoryRoleId,
} from './applicationUsersTestFixtures'

describe('Application user directory target and query model', () => {
  it('uses a direct authorized organization without requiring inventory access', () => {
    expect(applicationUsersScope(directoryContext(), 'session')?.target)
      .toEqual({ kind: 'Organization', id: directoryTargetId })
  })
  it('does not treat discovered user inventory permission as admin access', () => {
    expect(applicationUsersScope(directoryContext({ permissions: ['compliance.operations.inventory.users.view'] }), 'session'))
      .toBeNull()
  })
  it('requires an active session', () => {
    expect(applicationUsersScope(directoryContext(), null)).toBeNull()
    expect(applicationUsersScope(null, 'session')).toBeNull()
  })
  it('keeps ProviderSelf on the provider own membership', () => {
    expect(directoryScope({ permissions: [P.usersView, P.providerOperationsView] }).target.kind).toBe('ProviderSelf')
  })
  it('keeps a delegated customer separate from ProviderSelf', () => {
    expect(directoryScope({ actorOrganizationId: directoryOtherId, accessPath: 'ProviderDelegated',
      accessGrantId: directoryRoleId, permissions: [P.usersView, P.providerOperationsView] }).target)
      .toEqual({ kind: 'Organization', id: directoryTargetId })
  })
  it('rejects a mismatched direct actor', () => {
    expect(applicationUsersScope(directoryContext({ actorOrganizationId: directoryOtherId }), 'session')).toBeNull()
  })
  it('rejects a delegated target without a grant', () => {
    expect(applicationUsersScope(directoryContext({ actorOrganizationId: directoryOtherId,
      accessPath: 'ProviderDelegated' }), 'session')).toBeNull()
  })
  it('rejects external grants and unknown access paths', () => {
    for (const accessPath of ['ExternalGrant', 'Provider', 'administrator'])
      expect(applicationUsersScope(directoryContext({ accessPath }), 'session')).toBeNull()
  })
  it('changes the response boundary when permissions change without exposing a token in the key', () => {
    const initial = directoryScope()
    const changed = directoryScope({ permissions: [P.usersView, P.usersManage] })
    expect(applicationUsersScopeKey(initial)).not.toBe(applicationUsersScopeKey(changed))
    expect(applicationUsersScopeKey(initial)).not.toContain('fixture-token')
  })
  it('normalizes unsupported query fields and unbounded page sizes', () => {
    expect(parseApplicationUserQuery(new URLSearchParams(
      'status=admin&sort=Role.Permissions&direction=random&page=0&pageSize=10000&roleId=not-an-id')))
      .toEqual({ search: '', status: 'All', sort: 'name', direction: 'asc', page: 1, pageSize: 25, roleId: null })
  })
  it('round trips the supported URL filter and sort state', () => {
    const input = parseApplicationUserQuery(new URLSearchParams(
      `search=Jordan&status=Active&sort=email&direction=desc&page=3&pageSize=50&roleId=${directoryRoleId}`))
    expect(parseApplicationUserQuery(applicationUserQueryParams(input))).toEqual(input)
  })
  it('bounds search text and removes control characters', () => {
    expect(parseApplicationUserQuery(new URLSearchParams({ search: '\n' + 'a'.repeat(250) })).search).toHaveLength(200)

    const controls = Array.from(
      { length: 32 }, (_, code) => String.fromCharCode(code),
    ).join('') + String.fromCharCode(127)

    expect(parseApplicationUserQuery(new URLSearchParams({
      search: controls + 'Alpha' + controls + ' Beta' + controls,
    })).search).toBe('Alpha Beta')

    expect(parseApplicationUserQuery(new URLSearchParams({
      search: controls,
    })).search).toBe('')

    const permitted = ' \u0021\u007e\u0080\u009f\u00a0\u00e9\u6f22\u{1f600}'
    expect(parseApplicationUserQuery(new URLSearchParams({
      search: permitted,
    })).search).toBe(permitted)

    expect(parseApplicationUserQuery(new URLSearchParams({
      search: controls + 'a'.repeat(201),
    })).search).toBe('a'.repeat(200))
  })
  it('encodes detail identities and preserves list filters on drilldown', () => {
    const query = parseApplicationUserQuery(new URLSearchParams('search=Jordan&status=Active'))
    expect(applicationUserDetailPath(directoryUserId, query)).toContain(`/admin/users/${directoryUserId}?`)
    expect(applicationUserDetailPath('user/with space')).toBe('/admin/users/user%2Fwith%20space')
  })
  it('rejects invalid detail identities before navigation', () => {
    expect(() => applicationUserDetailPath('')).toThrow()
    expect(() => applicationUserDetailPath('bad\nidentity')).toThrow()

    const controlCodes = [
      ...Array.from({ length: 32 }, (_, code) => code),
      127,
    ]

    for (const code of controlCodes) {
      expect(() => applicationUserDetailPath(
        `user${String.fromCharCode(code)}suffix`,
      )).toThrow('Invalid application user identifier.')
    }

    expect(() => applicationUserDetailPath('   ')).toThrow()
    expect(() => applicationUserDetailPath('a'.repeat(451))).toThrow()
    expect(applicationUserDetailPath('a'.repeat(450)))
      .toBe(`/admin/users/${'a'.repeat(450)}`)

    const permitted = 'user \u007e\u0080\u009f\u00e9\u6f22\u{1f600}'
    expect(applicationUserDetailPath(permitted))
      .toBe(`/admin/users/${encodeURIComponent(permitted)}`)
  })
  it('uses readable access labels without inventing unknown meanings', () => {
    expect(applicationAccessPathLabel('DirectMember')).toBe('Organization membership')
    expect(applicationAccessPathLabel('ProviderDelegated')).toBe('Provider delegated access')
    expect(applicationAccessPathLabel('ExternalGrant')).toBe('External access grant')
    expect(applicationAccessPathLabel('unrecognized')).toBe('Unrecognized access path')
  })
})
