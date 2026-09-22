import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { ArtySecurityContext } from '../../auth/ArtySessionContext'
import { artyPermissions } from '../../auth/permissions'
import { getComplianceOperationsAccess } from '../../services/api/complianceOperationsAccess'
import {
  complianceScopeKey, type ComplianceAccess,
} from '../compliance/security/complianceOperationsAccess'
import { complianceOperationsRequestScope } from '../compliance/security/complianceOperationsSessionScope'
import { complianceOperationsPermissions as P } from '../compliance/security/complianceOperationsPermissions'
import {
  centralWorkspaceSettingsPath, registerWorkspaceSettings, workspaceSettingsRegistrations,
  workspaceSettingsRegistration, workspaceSettingsSessionIdentity,
  type WorkspaceSettingsSession,
} from './workspaceSettingsRegistry'

vi.mock('../../services/api/complianceOperationsAccess', () => ({
  getComplianceOperationsAccess: vi.fn(),
}))

const target = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'
const actor = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'
const grant = 'cccccccc-cccc-cccc-cccc-cccccccccccc'

function session(overrides: Partial<ArtySecurityContext> = {}): WorkspaceSettingsSession {
  return {
    sessionKey: 'fixture-session',
    context: {
      targetOrganizationId: target, actorOrganizationId: target,
      targetOrganizationName: 'Target organization', actorOrganizationName: 'Target organization',
      accessPath: 'DirectMember', accessGrantId: null, designation: null,
      permissions: [P.workspaceView, P.settingsDataSourcesView],
      ...overrides,
    } as ArtySecurityContext,
  }
}

function assertCompletePermissionRequirements(
  value: Readonly<Record<string, readonly string[]>>,
): asserts value is ComplianceAccess['permissionRequirements'] {
  for (const permission of Object.values(P)) {
    const required = value[permission]
    if (
      !Object.hasOwn(value, permission) ||
      !Array.isArray(required) ||
      !required.includes(P.workspaceView) ||
      !required.includes(permission)
    ) {
      throw new Error(`Incomplete permission requirements fixture: ${permission}`)
    }
  }
}

function access(value: WorkspaceSettingsSession): ComplianceAccess {
  const scope = complianceOperationsRequestScope(value.context, value.sessionKey)
  if (!scope) throw new Error('Invalid test scope')
  const requirements = Object.fromEntries(Object.values(P).map(permission => [
    permission, [...new Set([P.workspaceView, permission])],
  ]))
  assertCompletePermissionRequirements(requirements)
  return {
    scopeKey: complianceScopeKey(scope)!,
    target: scope.target,
    targetName: 'Target organization',
    actorOrganizationName: 'Actor organization',
    userId: 'dddddddd-dddd-dddd-dddd-dddddddddddd',
    evaluatedAtUtc: '2026-09-21T00:00:00Z',
    grantedPermissions: Object.values(P).filter(permission => scope.permissions.includes(permission)),
    permissionRequirements: requirements,
  }
}

const resolve = workspaceSettingsRegistrations[0].resolveAccess
beforeEach(() => vi.resetAllMocks())

describe('Workspace settings registration and access', () => {
  it('registers only the inspected configurable workspace', () => {
    expect(workspaceSettingsRegistrations.map(entry => entry.key)).toEqual(['compliance-operations'])
    expect(workspaceSettingsRegistrations[0].canonicalPath).toBe('/compliance/settings')
  })
  it('rejects duplicate workspace keys', () => {
    expect(() => registerWorkspaceSettings([
      workspaceSettingsRegistrations[0], { ...workspaceSettingsRegistrations[0], canonicalPath: '/other/settings' },
    ])).toThrow()
  })
  it('rejects duplicate canonical configuration routes', () => {
    expect(() => registerWorkspaceSettings([
      workspaceSettingsRegistrations[0], { ...workspaceSettingsRegistrations[0], key: 'other' },
    ])).toThrow()
  })
  it('rejects nonlocal routes', () => {
    expect(() => registerWorkspaceSettings([
      { ...workspaceSettingsRegistrations[0], canonicalPath: '//other.example/settings' },
    ])).toThrow()
  })
  it('builds central section links without exposing target identifiers', () => {
    expect(centralWorkspaceSettingsPath('compliance-operations', 'data-sources'))
      .toBe('/settings/workspaces/compliance-operations?section=data-sources')
    expect(() => centralWorkspaceSettingsPath('unregistered')).toThrow()
    expect(workspaceSettingsRegistration('unregistered')).toBeNull()
  })
  it('does not request settings access without a session', async () => {
    expect(await resolve(() => ({ context: null, sessionKey: null }), new AbortController().signal)).toBeNull()
    expect(getComplianceOperationsAccess).not.toHaveBeenCalled()
  })
  it('does not request settings access without workspace permission', async () => {
    const value = session({ permissions: [P.settingsDataSourcesView] })
    expect(await resolve(() => value, new AbortController().signal)).toBeNull()
    expect(getComplianceOperationsAccess).not.toHaveBeenCalled()
  })
  it('does not request settings access when no section view permission exists', async () => {
    const value = session({ permissions: [P.workspaceView] })
    expect(await resolve(() => value, new AbortController().signal)).toBeNull()
    expect(getComplianceOperationsAccess).not.toHaveBeenCalled()
  })
  it('requires the server to grant section access', async () => {
    const value = session()
    vi.mocked(getComplianceOperationsAccess).mockResolvedValue({ ...access(value), grantedPermissions: [P.workspaceView] })
    expect(await resolve(() => value, new AbortController().signal)).toBeNull()
  })
  it('does not turn section view into manage authority', async () => {
    const value = session()
    vi.mocked(getComplianceOperationsAccess).mockResolvedValue(access(value))
    const result = await resolve(() => value, new AbortController().signal)
    expect(result?.sections.map(section => [section.key, section.canManage])).toEqual([['data-sources', false]])
  })
  it('requires both live permissions and server authority for management', async () => {
    const value = session()
    const returned = access(value)
    vi.mocked(getComplianceOperationsAccess).mockResolvedValue({
      ...returned, grantedPermissions: [...returned.grantedPermissions, P.settingsDataSourcesManage],
    })
    expect((await resolve(() => value, new AbortController().signal))?.sections[0].canManage).toBe(false)
  })
  it('allows management only when the current actor has the complete grant', async () => {
    const value = session({ permissions: [P.workspaceView, P.settingsDataSourcesView, P.settingsDataSourcesManage] })
    vi.mocked(getComplianceOperationsAccess).mockResolvedValue(access(value))
    expect((await resolve(() => value, new AbortController().signal))?.sections[0].canManage).toBe(true)
  })
  it('preserves Organization target authority', async () => {
    const value = session()
    vi.mocked(getComplianceOperationsAccess).mockResolvedValue(access(value))
    expect(await resolve(() => value, new AbortController().signal)).toMatchObject({
      targetKind: 'Organization', targetId: target,
    })
  })
  it('keeps ProviderSelf separate', async () => {
    const value = session({ permissions: [
      P.workspaceView, P.workspaceViewProviderSelf, P.settingsDataSourcesView, artyPermissions.providerOperationsView,
    ] })
    vi.mocked(getComplianceOperationsAccess).mockResolvedValue(access(value))
    expect(await resolve(() => value, new AbortController().signal)).toMatchObject({
      targetKind: 'ProviderSelf', targetId: target,
    })
  })
  it('keeps a delegated customer as the target rather than the provider actor', async () => {
    const value = session({ actorOrganizationId: actor, accessPath: 'ProviderDelegated', accessGrantId: grant })
    vi.mocked(getComplianceOperationsAccess).mockResolvedValue(access(value))
    expect(await resolve(() => value, new AbortController().signal)).toMatchObject({
      targetKind: 'Organization', targetId: target,
    })
  })
  it('rejects a delegated context with no access grant', async () => {
    const value = session({ actorOrganizationId: actor, accessPath: 'ProviderDelegated', accessGrantId: null })
    expect(await resolve(() => value, new AbortController().signal)).toBeNull()
    expect(getComplianceOperationsAccess).not.toHaveBeenCalled()
  })
  it('drops responses when the session changes during authorization', async () => {
    let current = session()
    const prior = access(current)
    vi.mocked(getComplianceOperationsAccess).mockImplementation(async () => {
      current = { ...current, sessionKey: 'another-session' }
      return prior
    })
    expect(await resolve(() => current, new AbortController().signal)).toBeNull()
  })
  it('drops responses when permissions change without a target switch', async () => {
    let current = session()
    const prior = access(current)
    vi.mocked(getComplianceOperationsAccess).mockImplementation(async () => {
      current = session({ permissions: [P.workspaceView] })
      return prior
    })
    expect(await resolve(() => current, new AbortController().signal)).toBeNull()
  })
  it('drops responses after a delegated grant is revoked', async () => {
    let current = session({ actorOrganizationId: actor, accessPath: 'ProviderDelegated', accessGrantId: grant })
    const prior = access(current)
    vi.mocked(getComplianceOperationsAccess).mockImplementation(async () => {
      current = session({ actorOrganizationId: actor, accessPath: 'ProviderDelegated', accessGrantId: null })
      return prior
    })
    expect(await resolve(() => current, new AbortController().signal)).toBeNull()
  })
  it('does not publish an aborted authorization result', async () => {
    const current = session()
    const controller = new AbortController()
    vi.mocked(getComplianceOperationsAccess).mockImplementation(async () => {
      controller.abort()
      return access(current)
    })
    expect(await resolve(() => current, controller.signal)).toBeNull()
  })
  it('does not turn an authorization error into allowed access', async () => {
    vi.mocked(getComplianceOperationsAccess).mockRejectedValue(new Error('denied'))
    await expect(resolve(() => session(), new AbortController().signal)).rejects.toThrow('denied')
  })
  it('includes permissions and grants in the presentation-cache identity', () => {
    expect(workspaceSettingsSessionIdentity(session()))
      .not.toBe(workspaceSettingsSessionIdentity(session({ permissions: [P.workspaceView] })))
    expect(workspaceSettingsSessionIdentity({ context: null, sessionKey: null })).toBeNull()
  })
})
