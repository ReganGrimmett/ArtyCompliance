import { act, useState, type ReactNode } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { createArtyTheme, type ArtyThemeMode } from '../../src/app/theme'
import {
  ComplianceOperationsWorkspaceContext, type ComplianceWorkspaceRuntime,
} from '../../src/features/compliance/context/ComplianceOperationsWorkspaceContext'
import {
  complianceScopeKey, type ComplianceAccess, type ComplianceRequestScope,
} from '../../src/features/compliance/security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../src/features/compliance/security/complianceOperationsPermissions'
import {
  complianceWorkspaceRuntimeStamp, type CompliancePendingChangeAttentionResult,
  type ComplianceWorkspaceSourceHealth, type ComplianceWorkspaceSyncResult,
} from '../../src/services/api/complianceOperationsWorkspaceRuntime'
import { complianceInventoryMetricPath } from '../../src/features/compliance/models/complianceOperationsWorkspaceGuiModel'
import { pendingChangePreferenceKey } from '../../src/features/compliance/models/complianceOperationsAttentionModel'
import ComplianceOperationsPendingChangeBanner from '../../src/features/compliance/components/workspace/ComplianceOperationsPendingChangeBanner'
import ComplianceOperationsSourceHealthPanel from '../../src/features/compliance/components/workspace/ComplianceOperationsSourceHealthPanel'
import ComplianceOperationsSidebarNavigation from '../../src/features/compliance/components/workspace/ComplianceOperationsSidebarNavigation'
import ComplianceOperationsMetricCard from '../../src/features/compliance/components/workspace/ComplianceOperationsMetricCard'
import CompliancePendingChangeBannerPolicyControl from '../../src/features/compliance/components/workspace/CompliancePendingChangeBannerPolicyControl'

const transport = vi.hoisted(() => ({ attention: vi.fn(), health: vi.fn(), sync: vi.fn() }))
vi.mock('../../src/services/api/complianceOperationsWorkspaceRuntime', async importOriginal => {
  const original = await importOriginal<typeof import('../../src/services/api/complianceOperationsWorkspaceRuntime')>()
  return { ...original, getCompliancePendingChangeAttention: transport.attention,
    getComplianceWorkspaceSourceHealth: transport.health, syncComplianceWorkspaceSource: transport.sync }
})

const target = '10000000-0000-0000-0000-000000000001'
const other = '10000000-0000-0000-0000-000000000002'
const user = '20000000-0000-0000-0000-000000000001'
const now = '2026-09-22T12:00:00Z'
const runId = '30000000-0000-0000-0000-000000000001'
const grant = '40000000-0000-0000-0000-000000000001'
let live: ComplianceRequestScope
let root: Root | null = null
let host: HTMLDivElement | null = null

function scope(id = target): ComplianceRequestScope {
  return { sessionKey: `session-${id}`, target: { kind: 'Organization', id },
    targetOrganizationId: id, actorOrganizationId: id, accessPath: 'DirectMember',
    designation: null, accessGrantId: null, permissions: [...Object.values(P), 'work.view', 'finding.view'] }
}
function providerSelfScope(): ComplianceRequestScope {
  const current = scope(target)
  return {
    ...current,
    sessionKey: 'session-provider-self',
    target: {
      kind: 'ProviderSelf',
      id: target,
    },
  }
}

function delegatedScope(): ComplianceRequestScope {
  return {
    ...scope(target),
    sessionKey: 'session-provider-delegated',
    target: {
      kind: 'Organization',
      id: target,
    },
    actorOrganizationId: other,
    accessPath: 'ProviderDelegated',
    designation: 'Consultant',
    accessGrantId: grant,
  }
}

function access(current: ComplianceRequestScope): ComplianceAccess {
  return { scopeKey: complianceScopeKey(current)!, target: current.target,
    targetName: current.target.id === target ? 'Test organization' : 'Other organization',
    actorOrganizationName: 'Actor', userId: user, evaluatedAtUtc: now,
    grantedPermissions: Object.values(P).filter(permission => current.permissions.includes(permission)),
    permissionRequirements: Object.fromEntries(Object.values(P).map(permission =>
      [permission, [...new Set([P.workspaceView, permission])]])) as ComplianceAccess['permissionRequirements'] }
}
function attention(current = live, count = 3): CompliancePendingChangeAttentionResult {
  return { targetKind: current.target.kind, targetId: current.target.id, userId: user,
    attention: { evaluatedAtUtc: now, bannerScope: 'Workspace', pendingCount: count,
      oldestPendingAtUtc: count > 0 ? now : null,
      categories: count > 0 ? [
        { categoryKey: 'Groups', displayName: 'Groups', pendingCount: 1 },
        { categoryKey: 'ServiceAccounts', displayName: 'Service Accounts', pendingCount: count - 1 },
      ] : [] } }
}
function health(): ComplianceWorkspaceSourceHealth {
  return { targetKind: live.target.kind, targetId: live.target.id, evaluatedAtUtc: now, canSync: true,
    items: [{ sourceKey: 'Entra', isVisible: true, isConfigured: true, status: 'Healthy',
      lastSuccessfulSyncAtUtc: now, lastEventReceivedAtUtc: null, lastAttemptAtUtc: now,
      lastFailureAtUtc: null, lastReconciliationAtUtc: now, effectiveStaleAfterHours: 48,
      reconciliationEveryHours: 24, nextReconciliationAtUtc: '2026-09-23T12:00:00Z',
      consecutiveFailures: 0, isReconciliationDue: false, capabilityLimitationCodes: [] }] }
}
function receipt(): ComplianceWorkspaceSyncResult {
  return { targetKind: live.target.kind, targetId: live.target.id,
    result: { sourceKey: 'Entra', requestedMode: 'Manual', effectiveMode: 'Full',
      runs: [{ syncRunId: runId, scopeKey: 'users', mode: 'Full', status: 'Succeeded',
        wasReplay: false, capabilityLimitationCode: null }] } }
}
function runtime(): ComplianceWorkspaceRuntime {
  return { scope: live, stamp: complianceWorkspaceRuntimeStamp(live), readScope: () => live,
    access: access(live), loading: false, error: null, refreshVersion: 0, refresh: () => undefined }
}

export function Location() {
  const value = useLocation()
  return <output aria-label="Current route">{value.pathname}{value.search}</output>
}
export function Harness({ children, value }: { children: ReactNode; value: ComplianceWorkspaceRuntime }) {
  const [revision, setRevision] = useState(0)
  return <ComplianceOperationsWorkspaceContext.Provider value={{
    ...value, refreshVersion: revision, refresh: () => setRevision(current => current + 1),
  }}>{children}<Location /></ComplianceOperationsWorkspaceContext.Provider>
}
async function render(node: ReactNode, mode: ArtyThemeMode, path = '/compliance/inventory') {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) {
    host = document.createElement('div')
    document.body.append(host)
    root = createRoot(host)
  }
  const value = runtime()
  await act(async () => {
    root!.render(<ThemeProvider theme={createArtyTheme(mode)}><CssBaseline />
      <MemoryRouter key={path} initialEntries={[path]}>
        <Harness value={value}>{node}</Harness>
      </MemoryRouter>
    </ThemeProvider>)
  })
}
async function settleMuiTransitions() {
  await new Promise<void>(
    resolve => {
      window.setTimeout(
        resolve,
        350,
      )
    },
  )
}

async function click(name: string) {
  await act(async () => {
    await userEvent.click(
      page.getByRole(
        'button',
        {
          name,
          exact: true,
        },
      ),
    )
    await settleMuiTransitions()
  })
}
beforeEach(() => {
  vi.resetAllMocks()
  window.localStorage.clear()
  window.sessionStorage.clear()
  live = scope()
  transport.attention.mockImplementation(async () => attention())
  transport.health.mockImplementation(async () => health())
  transport.sync.mockImplementation(async () => receipt())
})
afterEach(async () => {
  await act(async () => root?.unmount())
  host?.remove()
  root = null
  host = null
  window.localStorage.clear()
  window.sessionStorage.clear()
})

for (const mode of ['light', 'dark'] as const) {
  describe(`Batch C workspace GUI in ${mode}`, () => {
    it('binds ProviderSelf browser requests to the provider-owned target', async () => {
      live = providerSelfScope()

      expect(
        complianceScopeKey(live),
      ).not.toBeNull()

      await render(
        <ComplianceOperationsSourceHealthPanel />,
        mode,
      )

      await expect.element(
        page.getByText(
          'Microsoft Entra',
          {
            exact: true,
          },
        ),
      ).toBeVisible()

      const requested =
        (
          transport.health.mock.calls[0][0] as
            () => ComplianceRequestScope | null
        )()!

      expect(
        requested.target.kind,
      ).toBe(
        'ProviderSelf',
      )

      expect(
        requested.target.id,
      ).toBe(
        target,
      )

      expect(
        requested.actorOrganizationId,
      ).toBe(
        target,
      )

      expect(
        requested.accessPath,
      ).toBe(
        'DirectMember',
      )

      expect(
        requested.accessGrantId,
      ).toBeNull()
    })

    it('binds delegated browser requests to the target while preserving actor and grant identity', async () => {
      live = delegatedScope()

      expect(
        complianceScopeKey(live),
      ).not.toBeNull()

      await render(
        <ComplianceOperationsPendingChangeBanner />,
        mode,
      )

      await expect.element(
        page.getByText(
          '3 changes requiring review',
          {
            exact: true,
          },
        ),
      ).toBeVisible()

      const requested =
        (
          transport.attention.mock.calls[0][0] as
            () => ComplianceRequestScope | null
        )()!

      expect(
        requested.target.kind,
      ).toBe(
        'Organization',
      )

      expect(
        requested.target.id,
      ).toBe(
        target,
      )

      expect(
        requested.actorOrganizationId,
      ).toBe(
        other,
      )

      expect(
        requested.accessPath,
      ).toBe(
        'ProviderDelegated',
      )

      expect(
        requested.designation,
      ).toBe(
        'Consultant',
      )

      expect(
        requested.accessGrantId,
      ).toBe(
        grant,
      )
    })

    it('shows expanded pending category counts including Groups and Service Accounts', async () => {
      await render(<ComplianceOperationsPendingChangeBanner />, mode)
      await expect.element(page.getByText('3 changes requiring review', { exact: true })).toBeVisible()
      await expect.element(page.getByRole('button', { name: 'Review Groups: 1 pending' })).toBeVisible()
      await expect.element(page.getByRole('button', { name: 'Review Service Accounts: 2 pending' })).toBeVisible()
      expect(transport.sync).not.toHaveBeenCalled()
    })
    it('retains the compact ribbon preference and links a category to canonical Pending reviews', async () => {
      await render(<ComplianceOperationsPendingChangeBanner />, mode)
      await click('Collapse pending change details')
      await expect.element(page.getByText('3 changes requiring review', { exact: true })).toBeVisible()
      expect(JSON.parse(window.localStorage.getItem(pendingChangePreferenceKey(user, live))!).collapsed).toBe(true)
      await render(<ComplianceOperationsPendingChangeBanner />, mode, '/compliance/change-reviews')
      await expect.element(page.getByRole('button', { name: 'Expand pending change details' })).toBeVisible()
      await click('Expand pending change details')
      await click('Review Groups: 1 pending')
      const route = host!.querySelector('output')!.textContent!
      expect(route).toContain('/compliance/change-reviews?')
      const params = new URLSearchParams(route.split('?')[1])
      expect(params.get('categories')).toBe('Groups')
      expect(params.get('statuses')).toBe('Pending')
    })
    it('respects OverviewOnly and suppresses an empty alert rather than fabricating pending changes', async () => {
      transport.attention.mockImplementation(async () => {
        const result = attention()
        return { ...result, attention: { ...result.attention, bannerScope: 'OverviewOnly' } }
      })
      await render(<ComplianceOperationsPendingChangeBanner />, mode)
      await expect.poll(() => transport.attention.mock.calls.length).toBe(1)
      expect(host!.querySelector('[data-testid="pending-change-banner"]')).toBeNull()
      transport.attention.mockImplementation(async () => attention(live, 0))
      await render(<ComplianceOperationsPendingChangeBanner />, mode, '/compliance')
      await expect.poll(() => transport.attention.mock.calls.length).toBe(2)
      expect(host!.querySelector('[data-testid="pending-change-banner"]')).toBeNull()
    })
    it('discards an in-flight response from a previous target', async () => {
      const previous = attention(live, 3)
      let release: ((value: CompliancePendingChangeAttentionResult) => void) | undefined
      transport.attention.mockImplementationOnce(() => new Promise<CompliancePendingChangeAttentionResult>(resolve => { release = resolve }))
      await render(<ComplianceOperationsPendingChangeBanner />, mode)
      live = scope(other)
      transport.attention.mockImplementation(async () => attention(live, 7))
      await render(<ComplianceOperationsPendingChangeBanner />, mode)
      await expect.element(page.getByText('7 changes requiring review', { exact: true })).toBeVisible()
      await act(async () => { release!(previous) })
      expect(host!.textContent).not.toContain('3 changes requiring review')
      expect(host!.textContent).toContain('7 changes requiring review')
    })
    it('removes pending data immediately when review visibility is revoked', async () => {
      await render(<ComplianceOperationsPendingChangeBanner />, mode)
      await expect.element(page.getByText('3 changes requiring review', { exact: true })).toBeVisible()
      live = { ...live, permissions: live.permissions.filter(permission => permission !== P.changeReviewsView) }
      await render(<ComplianceOperationsPendingChangeBanner />, mode)
      expect(host!.querySelector('[data-testid="pending-change-banner"]')).toBeNull()
      expect(transport.sync).not.toHaveBeenCalled()
    })
    it('refreshes source health without a Sync and hides Sync from a read-only actor', async () => {
      live = { ...live, permissions: live.permissions.filter(permission => permission !== P.sourcesSync) }
      await render(<ComplianceOperationsSourceHealthPanel />, mode)
      await expect.element(page.getByText('Microsoft Entra', { exact: true })).toBeVisible()
      await click('Refresh source health')
      await expect.poll(() => transport.health.mock.calls.length).toBeGreaterThanOrEqual(2)
      expect(host!.querySelector('button[aria-label="Sync Microsoft Entra"]')).toBeNull()
      expect(transport.sync).not.toHaveBeenCalled()
    })
    it('requires confirmation and blocks a double dispatch while a request is in flight', async () => {
      let finish: ((value: ComplianceWorkspaceSyncResult) => void) | undefined
      transport.sync.mockImplementation(() => new Promise<ComplianceWorkspaceSyncResult>(resolve => { finish = resolve }))
      await render(<ComplianceOperationsSourceHealthPanel />, mode)
      await expect.element(page.getByRole('button', { name: 'Sync Microsoft Entra', exact: true })).toBeEnabled()
      await click('Sync Microsoft Entra')
      await expect.element(page.getByRole('dialog')).toBeVisible()
      expect(transport.sync).not.toHaveBeenCalled()
      await click('Cancel')
      await expect.poll(() => document.querySelector('[role="dialog"]')).toBeNull()
      expect(transport.sync).not.toHaveBeenCalled()
      await expect.element(page.getByRole('button', { name: 'Sync Microsoft Entra', exact: true })).toBeEnabled()
      await click('Sync Microsoft Entra')
      await expect.element(page.getByRole('dialog')).toBeVisible()
      const start = document.querySelector<HTMLButtonElement>('[role="dialog"] button[data-action-intent="sync"]')!
      await act(async () => {
        start.click()
        start.click()
        await settleMuiTransitions()
      })
      expect(transport.sync).toHaveBeenCalledTimes(1)
      expect(window.sessionStorage.length).toBe(1)
      await act(async () => {
        finish!(receipt())
        await settleMuiTransitions()
      })
      await expect.poll(() => window.sessionStorage.length).toBe(0)
    })
    it('retains the same request identity for an explicit retry after an uncertain response', async () => {
      transport.sync.mockRejectedValueOnce(new Error('Transport interrupted'))
      await render(<ComplianceOperationsSourceHealthPanel />, mode)
      await expect.element(page.getByRole('button', { name: 'Sync Microsoft Entra', exact: true })).toBeEnabled()
      await click('Sync Microsoft Entra')
      await expect.element(page.getByRole('dialog')).toBeVisible()
      await click('Start Sync')
      await expect.element(page.getByText(/outcome could not be confirmed/)).toBeVisible()
      await expect.poll(() => document.querySelector('[role="dialog"]')).toBeNull()
      expect(transport.sync).toHaveBeenCalledTimes(1)
      const originalKey = transport.sync.mock.calls[0][2]
      await expect.element(page.getByRole('button', { name: 'Sync Microsoft Entra', exact: true })).toBeEnabled()
      await click('Sync Microsoft Entra')
      await expect.element(page.getByRole('dialog')).toBeVisible()
      await click('Retry same request')
      await expect.poll(() => transport.sync.mock.calls.length).toBe(2)
      expect(transport.sync.mock.calls[1][2]).toBe(originalKey)
      await expect.poll(() => window.sessionStorage.length).toBe(0)
    })
    it('keeps metric help separate from keyboard-activated inventory navigation', async () => {
      const metadata = { name: 'Devices', description: 'Canonical devices.', controls: 'Inventory navigation',
        scope: 'Current target', expectedBehavior: 'Source-backed count', example: 'Open the device view.' }
      await render(<ComplianceOperationsMetricCard label="Devices" value={12}
        path={complianceInventoryMetricPath('devices')} help={metadata} />, mode, '/compliance')
      await click('About Devices')
      await expect.element(page.getByRole('dialog')).toBeVisible()
      expect(host!.querySelector('output')!.textContent).toBe('/compliance')
      await act(async () => {
        await userEvent.keyboard(
          '{Escape}',
        )
        await settleMuiTransitions()
      })
      await expect.poll(() => document.querySelector('[role="dialog"]')).toBeNull()
      const action = host!.querySelector<HTMLButtonElement>('button[aria-label="Open Devices inventory"]')!
      await act(async () => { action.focus(); await userEvent.keyboard('{Enter}') })
      expect(host!.querySelector('output')!.textContent).toContain('/compliance/inventory?area=devices')
    })
    it('opens readable nested navigation from the collapsed sidebar without inventing another inventory object', async () => {
      const navigated = vi.fn()
      await render(<ul><ComplianceOperationsSidebarNavigation collapsed onNavigate={navigated} /></ul>, mode)
      await click('Compliance Operations navigation')
      await expect.element(page.getByRole('menuitem', { name: 'Asset Inventory', exact: true })).toBeVisible()
      await act(async () => { await userEvent.click(page.getByRole('menuitem', { name: 'Asset Inventory', exact: true })) })
      expect(host!.querySelector('output')!.textContent).toBe('/compliance/inventory?area=overview')
      expect(navigated).toHaveBeenCalledTimes(1)
    })
    it('makes the banner policy read-only when management is denied', async () => {
      const changed = vi.fn()
      await render(<CompliancePendingChangeBannerPolicyControl value="Workspace" disabled onChange={changed} />, mode)
      await expect.element(page.getByRole('combobox', { name: 'Pending change banner location' })).toHaveAttribute('aria-disabled', 'true')
      expect(changed).not.toHaveBeenCalled()
      await render(<CompliancePendingChangeBannerPolicyControl value="Workspace" disabled={false} onChange={changed} />, mode)
      await act(async () => { await userEvent.click(page.getByRole('combobox', { name: 'Pending change banner location' })) })
      await act(async () => { await userEvent.click(page.getByRole('option', { name: 'Overview only' })) })
      expect(changed).toHaveBeenCalledWith('OverviewOnly')
    })
  })
}
