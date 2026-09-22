import { act, type ReactNode } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { createArtyTheme, type ArtyThemeMode } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ApplicationUsersPage from '../../src/features/admin/users/ApplicationUsersPage'
import ApplicationUserAdministrationNavigation from '../../src/features/admin/users/ApplicationUserAdministrationNavigation'
import {
  directoryContext, directorySession, directoryList, directoryDetail, directoryUserId,
  directoryTargetId, directoryRoleId,
} from '../../src/features/admin/users/applicationUsersTestFixtures'

const transport = vi.hoisted(() => ({
  get: vi.fn(),
  post: vi.fn(),
  put: vi.fn(),
}))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))

const sourceId = '11111111-1111-4111-8111-111111111111'
const providerId = '22222222-2222-4222-8222-222222222222'
const applicationId = '33333333-3333-4333-8333-333333333333'
const connectionId = '44444444-4444-4444-8444-444444444444'
const connectionVersionId = '55555555-5555-4555-8555-555555555555'
const sourceVersionId = '66666666-6666-4666-8666-666666666666'
const concurrencyToken = '77777777-7777-4777-8777-777777777777'
const runId = '88888888-8888-4888-8888-888888888888'
const now = '2026-09-22T13:00:00Z'

let root: Root | null = null
let host: HTMLDivElement | null = null
let sourceItems: Record<string, unknown>[] = []

export function DirectoryLocation() {
  const value = useLocation()
  return <output aria-label="Directory route">{value.pathname}{value.search}</output>
}

function body(session: ArtySessionValue, initial = '/admin/users?search=Jordan') {
  return <MemoryRouter initialEntries={[initial]}>
    <ArtySessionContext.Provider value={session}>
      <ApplicationUserAdministrationNavigation collapsed={false} onNavigate={() => undefined} />
      <Routes>
        <Route path="/admin/users" element={<ApplicationUsersPage />} />
        <Route path="/admin/users/:userId" element={<ApplicationUsersPage />} />
      </Routes>
      <DirectoryLocation />
    </ArtySessionContext.Provider>
  </MemoryRouter>
}

async function render(node: ReactNode, mode: ArtyThemeMode) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) {
    host = document.createElement('div')
    document.body.append(host)
    root = createRoot(host)
  }
  await act(async () => {
    root!.render(<ThemeProvider theme={createArtyTheme(mode)}><CssBaseline />{node}</ThemeProvider>)
  })
}

function syncVersion(overrides: Record<string, unknown> = {}) {
  return {
    id: sourceVersionId,
    versionNumber: 1,
    isEnabled: true,
    connectionId,
    connectionVersionId,
    connectionFingerprint: 'server-fingerprint',
    directoryTenantId: 'aaaaaaaa-1111-4111-8111-aaaaaaaaaaaa',
    authorityIssuer: 'https://login.microsoftonline.com/tenant/v2.0',
    servicePrincipalId: 'bbbbbbbb-1111-4111-8111-bbbbbbbbbbbb',
    applicationName: 'Arty enterprise application',
    assignmentRequired: true,
    initialRoleId: directoryRoleId,
    initialRoleName: 'Application reviewer',
    rolePermissionsFingerprint: 'role-fingerprint',
    assignmentPreviewCompletedAtUtc: now,
    approvedByUserId: 'cccccccc-1111-4111-8111-cccccccccccc',
    actorOrganizationId: directoryTargetId,
    accessPath: 'DirectMember',
    designation: null,
    accessGrantId: null,
    reason: 'Approved synchronization source.',
    createdAtUtc: now,
    ...overrides,
  }
}

function syncSource(overrides: Record<string, unknown> = {}) {
  return {
    targetKind: 'Organization',
    targetId: directoryTargetId,
    sourceId,
    identityProviderId: providerId,
    enterpriseApplicationId: applicationId,
    concurrencyToken,
    currentVersionNumber: 1,
    version: syncVersion(),
    configurationStatus: 'Approved',
    provisioningPerformedByThisOperation: false,
    ...overrides,
  }
}

function syncOptions() {
  return {
    targetKind: 'Organization',
    targetId: directoryTargetId,
    enterpriseApplicationId: applicationId,
    enterpriseApplicationName: 'Arty enterprise application',
    authorities: [{ identityProviderId: providerId, displayName: 'Microsoft Entra ID' }],
    connections: [{
      connectionId,
      connectionVersionId,
      displayName: 'Primary Microsoft Graph Â· Commercial Â· version 3',
      versionNumber: 3,
      cloudEnvironment: 'Commercial',
    }],
    roles: [{
      roleId: directoryRoleId,
      displayName: 'Application reviewer',
      description: 'Application user access',
    }],
  }
}

function syncHealth(source = syncSource()) {
  return {
    targetKind: 'Organization',
    targetId: directoryTargetId,
    sourceId: source.sourceId,
    configurationStatus: source.configurationStatus,
    currentVersionNumber: source.currentVersionNumber,
    sourceConcurrencyToken: source.concurrencyToken,
    runStatus: 'Succeeded',
    lastStartedAtUtc: now,
    lastCompletedAtUtc: now,
    lastSucceededAtUtc: now,
    currentPrincipalCount: 4,
    failureStatusCode: null,
    failureCode: null,
    failureMessage: null,
  }
}

function syncRun(currentSourceId = sourceId) {
  return {
    targetKind: 'Organization',
    targetId: directoryTargetId,
    sourceId: currentSourceId,
    runId,
    sourceVersionId,
    sourceVersionNumber: 1,
    status: 'Succeeded',
    startedAtUtc: now,
    completedAtUtc: now,
    observedUserCount: 4,
    eligibleDirectoryUserCount: 4,
    createdUserCount: 1,
    updatedUserCount: 0,
    createdIdentityCount: 1,
    createdMembershipCount: 1,
    removedMembershipCount: 0,
    preservedMembershipCount: 3,
    canonicalInactiveUserCount: 0,
    disabledDirectoryUserCount: 0,
    currentPrincipalCount: 4,
    pagesRead: 2,
    ignoredServicePrincipalAssignments: 0,
    ignoredNonUserGroupMembers: 0,
    failureStatusCode: null,
    failureCode: null,
    failureMessage: null,
    wasReplay: false,
  }
}

function managerSession() {
  return directorySession(directoryContext({
    permissions: [P.usersView, P.usersManage],
  }))
}

beforeEach(() => {
  sourceItems = [syncSource()]
  transport.get.mockReset()
  transport.post.mockReset()
  transport.put.mockReset()

  transport.get.mockImplementation(async (url: string) => {
    if (url.includes('/selectors/Role')) return { data: {
      targetKind: 'Organization', targetId: directoryTargetId, kind: 'Role',
      items: [{ kind: 'Role', id: directoryRoleId, displayName: 'Application reviewer', detail: 'Assigned role' }],
    } }
    if (url.endsWith('/synchronization/options')) return { data: syncOptions() }
    if (url.includes('/synchronization/sources?')) return { data: {
      targetKind: 'Organization', targetId: directoryTargetId, page: 1, pageSize: 100,
      totalCount: sourceItems.length, items: sourceItems,
    } }
    const selected = sourceItems[0] ?? syncSource()
    if (url.endsWith('/health')) return { data: syncHealth(selected) }
    if (url.includes('/runs?')) return { data: {
      targetKind: 'Organization', targetId: directoryTargetId, sourceId: selected.sourceId,
      items: [syncRun(String(selected.sourceId))],
    } }
    if (url.includes('/versions?')) return { data: {
      targetKind: 'Organization', targetId: directoryTargetId, sourceId: selected.sourceId,
      items: [selected.version], nextBeforeVersion: null,
    } }
    if (url.endsWith(`/${directoryUserId}`)) return { data: directoryDetail() }
    const query = new URL(url, 'http://localhost').searchParams
    return { data: directoryList({ page: Number(query.get('page') ?? 1),
      pageSize: Number(query.get('pageSize') ?? 25) }) }
  })

  transport.post.mockImplementation(async (url: string) => {
    if (url.endsWith('/sync')) return { data: syncRun(String(sourceItems[0]?.sourceId ?? sourceId)) }
    if (url.endsWith('/disable')) {
      const current = sourceItems[0] ?? syncSource()
      const disabled = syncSource({
        ...current,
        concurrencyToken: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa',
        currentVersionNumber: 2,
        configurationStatus: 'Disabled',
        version: syncVersion({
          id: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
          versionNumber: 2,
          isEnabled: false,
        }),
      })
      sourceItems = [disabled]
      return { data: { source: disabled, appliedVersion: disabled.version, wasReplay: false } }
    }
    throw new Error(`Unexpected POST: ${url}`)
  })

  transport.put.mockImplementation(async (url: string, body: Record<string, unknown>) => {
    const match = url.match(/\/sources\/([0-9a-f-]+)$/i)
    if (!match) throw new Error(`Unexpected PUT: ${url}`)
    const created = syncSource({
      sourceId: match[1],
      identityProviderId: body.identityProviderId,
      enterpriseApplicationId: body.enterpriseApplicationId,
      concurrencyToken,
      version: syncVersion({
        connectionId: body.connectionId,
        connectionVersionId: body.connectionVersionId,
        initialRoleId: body.initialRoleId,
        reason: body.reason,
      }),
    })
    sourceItems = [created]
    return { data: { source: created, appliedVersion: created.version, wasReplay: false } }
  })
})

afterEach(async () => {
  await act(async () => { root?.unmount() })
  host?.remove()
  host = null
  root = null
})

for (const mode of ['light', 'dark'] as const) {
  describe(`Application user directory interactions in ${mode}`, () => {
    it('hides unauthorized Admin Users without sending a directory request', async () => {
      await render(body(directorySession(directoryContext({ permissions: [] }))), mode)
      expect(host!.querySelector('[aria-label="Admin Users"]')).toBeNull()
      expect(transport.get).not.toHaveBeenCalled()
      await render(body(directorySession()), mode)
      await expect.element(page.getByRole('link', { name: 'Jordan Example' })).toBeVisible()
      expect(host!.textContent).not.toContain(directoryTargetId)
      expect(host!.textContent).not.toContain(directoryRoleId)
    })

    it('opens the user and readable Arty role permissions with filter-preserving back navigation', async () => {
      await render(body(directorySession()), mode)
      await expect.element(page.getByRole('link', { name: 'Jordan Example' })).toBeVisible()
      await act(async () => {
        await userEvent.click(page.getByRole('link', { name: 'Jordan Example' }))
      })
      await expect.element(page.getByRole('heading', { name: 'Arty role assignments' })).toBeVisible()
      await act(async () => {
        await userEvent.click(page.getByRole('button', {
          name: 'Application reviewer, Organization membership, active',
        }))
      })
      await expect.element(page.getByText('View artifacts', { exact: true })).toBeVisible()
      await act(async () => { await userEvent.click(page.getByRole('button', { name: 'Back to Users' })) })
      await expect.element(page.getByRole('link', { name: 'Jordan Example' })).toBeVisible()
      expect(host!.querySelector('output')?.textContent).toContain('search=Jordan')
    })

    it('uses a searchable typed role picker and sends the selected canonical role filter', async () => {
      await render(body(directorySession()), mode)
      const input = page.getByRole('combobox', { name: 'Arty role assignment' })
      await act(async () => {
        await userEvent.click(input)
        await userEvent.fill(input, 'review')
      })
      await expect.element(page.getByRole('option', { name: /Application reviewer/ })).toBeVisible()
      await act(async () => {
        await userEvent.click(page.getByRole('option', { name: /Application reviewer/ }))
      })
      await expect.poll(() => transport.get.mock.calls.some(([url]) =>
        typeof url === 'string' && url.includes(`/users?`) && url.includes(`roleId=${directoryRoleId}`)))
        .toBe(true)
      expect(transport.get.mock.calls.some(([url]) =>
        typeof url === 'string' && url.includes('/selectors/Role?search=review'))).toBe(true)
      await expect.element(page.getByText(/Active filters:/)).toBeVisible()
    })

    it('removes previously loaded target data immediately when directory permission is withdrawn', async () => {
      await render(body(directorySession()), mode)
      await expect.element(page.getByRole('link', { name: 'Jordan Example' })).toBeVisible()
      await render(body(directorySession(directoryContext({ permissions: [] }))), mode)
      expect(host!.textContent).not.toContain('Jordan Example')
      expect(host!.querySelector('[aria-label="Application users table"]')).toBeNull()
      await expect.element(page.getByText('Application user access is not available in the active workspace.')).toBeVisible()
    })

    it('does not expose synchronization management or send management reads to a users.view-only caller', async () => {
      await render(body(directorySession()), mode)
      await expect.element(page.getByRole('link', { name: 'Jordan Example' })).toBeVisible()
      expect(host!.querySelector('[aria-label="Enterprise Application synchronization"]')).toBeNull()
      expect(transport.get.mock.calls.some(([url]) =>
        typeof url === 'string' && url.includes('/synchronization/'))).toBe(false)
    })

    it('shows synchronization health and performs Sync Users only after an explicit reason', async () => {
      await render(body(managerSession()), mode)
      await expect.element(page.getByRole('heading', { name: 'Enterprise Application synchronization' })).toBeVisible()
      await expect.element(page.getByText('Last successful sync:', { exact: false })).toBeVisible()
      expect(host!.textContent).not.toContain(sourceId)
      expect(host!.textContent).not.toContain(connectionId)

      await act(async () => {
        await userEvent.click(page.getByRole('button', { name: 'Sync Users' }))
      })
      await expect.element(page.getByRole('heading', { name: 'Synchronize application users' })).toBeVisible()
      await act(async () => {
        await userEvent.fill(page.getByRole('textbox', { name: 'Reason for synchronization' }),
          'Reconcile current Enterprise Application assignments.')
        await userEvent.click(page.getByRole('button', { name: 'Confirm Sync Users' }))
      })
      await expect.poll(() => transport.post.mock.calls.some(([url]) =>
        typeof url === 'string' && url.endsWith(`/sources/${sourceId}/sync`))).toBe(true)
      await expect.element(page.getByText(/Synchronization completed:/)).toBeVisible()
      expect(transport.post.mock.calls.find(([url]) =>
        typeof url === 'string' && url.endsWith('/sync'))?.[1]).toEqual(expect.objectContaining({
          expectedSourceConcurrencyToken: concurrencyToken,
          reason: 'Reconcile current Enterprise Application assignments.',
        }))
    })

    it('configures the first synchronization source through friendly selectors without typing internal ids', async () => {
      sourceItems = []
      await render(body(managerSession()), mode)
      await expect.element(page.getByText(/No approved Enterprise Application synchronization source exists/)).toBeVisible()
      await act(async () => {
        await userEvent.click(page.getByRole('button', { name: 'Configure synchronization' }))
      })

      await act(async () => {
        await userEvent.click(page.getByRole('combobox', { name: 'Identity authority' }))
        await userEvent.click(page.getByRole('option', { name: 'Microsoft Entra ID' }))
      })
      await expect.element(
        page.getByRole('option', { name: 'Microsoft Entra ID' }),
      ).not.toBeInTheDocument()

      await act(async () => {
        await userEvent.click(page.getByRole('combobox', { name: 'Microsoft Graph connection' }))
        await userEvent.click(page.getByRole('option', { name: /Primary Microsoft Graph/ }))
      })
      await expect.element(
        page.getByRole('option', { name: /Primary Microsoft Graph/ }),
      ).not.toBeInTheDocument()

      await act(async () => {
        await userEvent.click(page.getByRole('combobox', { name: 'Initial Arty role' }))
        await userEvent.click(page.getByRole('option', { name: /Application reviewer/ }))
      })
      await expect.element(
        page.getByRole('option', { name: /Application reviewer/ }),
      ).not.toBeInTheDocument()

      await act(async () => {
        await userEvent.fill(page.getByRole('textbox', { name: 'Reason for configuration change' }),
          'Approve the current Enterprise Application assignment source.')
        await userEvent.click(page.getByRole('button', { name: 'Approve source' }))
      })

      await expect.poll(() => transport.put.mock.calls.length).toBe(1)
      await expect.element(page.getByText('Synchronization source approved.')).toBeVisible()
      expect(host!.textContent).not.toContain(providerId)
      expect(host!.textContent).not.toContain(connectionId)
      expect(transport.put.mock.calls[0][1]).toEqual(expect.objectContaining({
        identityProviderId: providerId,
        enterpriseApplicationId: applicationId,
        connectionId,
        connectionVersionId,
        initialRoleId: directoryRoleId,
      }))
    })
  })
}
