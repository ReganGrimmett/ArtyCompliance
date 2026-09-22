import { describe, expect, it } from 'vitest'
import page from './ApplicationUsersPage.tsx?raw'
import panel from './ApplicationUserSynchronizationPanel.tsx?raw'
import api from '../../../services/api/applicationUsers.ts?raw'

describe('Admin Users Enterprise Application synchronization management', () => {
  it('renders management only when the active application-user scope includes users.manage', () => {
    expect(page).toContain('context.permissions.includes(P.usersManage)')
    expect(page).toContain('canManageUsers && directory.scopeKey')
    expect(panel).toContain("scope.context.permissions.includes(P.usersManage)")
  })

  it('keeps Refresh local and Sync Users semantically distinct', () => {
    expect(page).toContain('Reload application access and synchronization state already stored in Arty. This does not synchronize Microsoft assignments or contact Microsoft.')
    expect(panel).toContain('Refresh reloads persisted Arty state; Sync Users contacts the approved Microsoft source')
    expect(panel).toContain('intent="sync"')
    expect(panel).toContain('Sync Users')
  })

  it('loads approved sources, health, runs, configuration history, and friendly options', () => {
    for (const call of [
      'getApplicationUserSyncConfigurationOptions',
      'getApplicationUserSyncSources',
      'getApplicationUserSyncHealth',
      'getApplicationUserSyncRuns',
      'getApplicationUserSyncSourceHistory',
    ]) expect(panel).toContain(call)
  })

  it('configures sources through friendly authority, connection, and role selectors', () => {
    expect(panel).toContain('label="Identity authority"')
    expect(panel).toContain('label="Microsoft Graph connection"')
    expect(panel).toContain('label="Initial Arty role"')
    expect(panel).toContain('label="Enterprise application"')
    expect(panel).toContain('disabled={Boolean(selectedSource)}')
    expect(panel).not.toContain('Enter connection ID')
    expect(panel).not.toContain('Enter identity provider ID')
  })

  it('requires bounded human reasons for configuration, synchronization, and disable', () => {
    expect(panel).toContain('trimmed.length <= 400')
    expect(panel).toContain('!hasControlCharacter(value)')
    expect(panel).toContain('Reason for configuration change')
    expect(panel).toContain('Reason for synchronization')
    expect(panel).toContain('Reason for disabling synchronization')
  })

  it('uses fresh idempotency identities and current concurrency tokens for writes', () => {
    expect(panel).toContain('idempotencyKey: crypto.randomUUID()')
    expect(panel).toContain('expectedConcurrencyToken: selectedSource?.concurrencyToken ?? null')
    expect(panel).toContain('expectedSourceConcurrencyToken: selectedSource.concurrencyToken')
    expect(api).toContain('mutateApplicationUsers')
    expect(api).toContain("current.context.token !== issued.context.token")
  })

  it('refreshes the canonical application-user directory only after successful synchronization', () => {
    expect(panel).toContain('onDirectoryRefresh()')
    expect(panel).toContain('await synchronizeApplicationUsers')
    expect(page).toContain('onDirectoryRefresh={directory.refresh}')
  })

  it('states role and disable semantics without conflating Microsoft roles with Arty permissions', () => {
    expect(panel).toContain('Microsoft application roles remain provenance and do not become Arty permissions.')
    expect(panel).toContain('Existing/manual memberships and role changes are preserved.')
    expect(panel).toContain('This operation does not revoke existing memberships by itself.')
  })
})
