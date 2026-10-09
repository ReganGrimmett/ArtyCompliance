import { assertArtimationAccessibility } from './accessibility'
import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationConnectionsPage, { ArtimationConnectionDetailPage } from '../../src/features/artimation/ArtimationConnectionsPage'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'
const connection = { id: 'connection-id', targetOrganizationId: target, key: 'governed.portal', serviceType: 'portal', status: 'Active', concurrencyToken: 'server-token', currentPublishedVersionNumber: 1 }
let host: HTMLDivElement | null = null; let root: Root | null = null
function session(permissions = Object.values(P), owner = target): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: 'Target', targetOrganizationId: owner, targetOrganizationName: 'Target', actorOrganizationId: owner, actorOrganizationName: 'Actor', role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions }, workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(path: string, value = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}><MemoryRouter initialEntries={[path]}><Routes>
    <Route path="/connections" element={<ArtimationConnectionsPage />} /><Route path="/connections/:connectionId" element={<ArtimationConnectionDetailPage />} />
  </Routes></MemoryRouter></ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(() => {
  transport.get.mockImplementation(async (url: string) => {
    if (url.endsWith('/capabilities')) return { data: { targetOrganizationId: target, cloudEnvironments: ['Commercial', 'GCCHigh'], publicAuthenticationMode: 'None', statuses: ['Draft', 'Active', 'Disabled', 'Retired'] } }
    if (url.endsWith('/sources')) return { data: { skip: 0, take: 25, totalCount: 1, items: [{ sourceId: 'source-id', sourceVersionId: 'source-version', sourceVersionNumber: 3, applicationName: 'Approved enterprise app', directoryTenantId: 'directory-id', cloudEnvironment: 'Commercial' }] } }
    if (url.endsWith('/versions')) return { data: { connectionId: connection.id, skip: 0, take: 25, totalCount: 1, items: [{ connectionId: connection.id, connectionVersionId: 'version-id', targetOrganizationId: target, versionNumber: 1, serviceType: 'portal', cloudEnvironment: 'Commercial', authenticationMode: 'ApplicationOAuth', fingerprint: 'original-seal', approvedHosts: ['example.test'], approvedScopes: ['read'], approvedFileRoots: [], approvedRegistryRoots: [] }] } }
    if (url.endsWith('/connection-id')) return { data: connection }
    return { data: { skip: 0, take: 25, totalCount: 1, items: [connection] } }
  })
  transport.post.mockImplementation(async (url: string) => ({ data: url.endsWith('/validate-source') ? { connectionId: connection.id, sourceId: 'source-id', sourceVersionId: 'source-version', configurationValid: true, connectivityStatus: 'NotTested', fingerprint: 'source-seal' } : { ...connection, status: 'Disabled', concurrencyToken: 'new-token' } }))
})
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks() } })
it('shows persisted Authentication Source inventory and hides mutations without granular permission', async () => {
  await render('/connections', session([P.artimationConnectionView]))
  await expect.element(page.getByRole('link', { name: 'governed.portal' })).toBeVisible()
  expect(document.body.textContent).toContain('1 Authentication Sources')
  expect(document.body.textContent).not.toContain('Create Authentication Source')
  expect(transport.post).not.toHaveBeenCalled()
})
it('requires approved source validation and publishes exact source/version pins', async () => {
  await render('/connections/connection-id')
  await expect.element(page.getByRole('button', { name: 'Publish and activate version' })).toBeDisabled()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Approved application source version' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: /Approved enterprise app/ })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Validate configuration' })))
  await expect.element(page.getByText(/Connectivity: NotTested/)).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Publish and activate version' })))
  transport.post.mockResolvedValueOnce({ data: { connectionId: connection.id, connectionVersionId: 'v2', targetOrganizationId: target, fingerprint: 'new-seal' } })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  const call = transport.post.mock.calls.find(([url]) => url.endsWith('/versions/from-source'))
  expect(call?.[1]).toEqual({ expectedConcurrencyToken: 'server-token', sourceId: 'source-id', sourceVersionId: 'source-version' })
  expect(JSON.stringify(call?.[1])).not.toContain('directory-id')
})
it('confirms lifecycle changes with the exact server concurrency token', async () => {
  await render('/connections/connection-id')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Disable Connection' })))
  expect(transport.post).not.toHaveBeenCalled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  expect(transport.post).toHaveBeenCalledWith(expect.stringContaining('/connection-id/disable'), { expectedConcurrencyToken: 'server-token' }, expect.objectContaining({ signal: expect.any(AbortSignal) }))
})
it('retains history while read-only permissions suppress source and status edits', async () => {
  await render('/connections/connection-id', session([P.artimationConnectionView]))
  await expect.element(page.getByText('Version 1', { exact: true })).toBeVisible()
  expect(document.body.textContent).not.toContain('Disable Connection')
  expect(document.body.textContent).not.toContain('New immutable configuration')
  expect(transport.post).not.toHaveBeenCalled()
})
it('suppresses a late response after organization switch and aborts the original request', async () => {
  let resolve!: (value: unknown) => void; let originalSignal: AbortSignal | undefined
  transport.get.mockImplementationOnce((_url: string, options: { signal: AbortSignal }) => { originalSignal = options.signal; return new Promise(value => { resolve = value }) })
  await render('/connections')
  await render('/connections', session([P.artimationConnectionView], 'other-target'))
  await act(async () => resolve({ data: { items: [connection], totalCount: 1 } }))
  expect(originalSignal?.aborted).toBe(true)
  expect(document.body.textContent).not.toContain('governed.portal')
})
it('invalidates validation when public configuration changes and never sends credentials', async () => {
  await render('/connections/connection-id')
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Configuration origin' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Public configuration without credentials' })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Approved hosts' }), 'example.test'))
  transport.post.mockResolvedValueOnce({ data: { connectionId: connection.id, configurationValid: true, connectivityStatus: 'NotTested', fingerprint: 'public-seal' } })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Validate configuration' })))
  await expect.element(page.getByRole('button', { name: 'Publish and activate version' })).toBeEnabled()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Approved hosts' }), 'changed.example.test'))
  await expect.element(page.getByRole('button', { name: 'Publish and activate version' })).toBeDisabled()
  expect(transport.post.mock.calls[0][1]).toEqual({ cloudEnvironment: 'Commercial', authenticationMode: 'None', approvedHosts: ['example.test'], approvedScopes: [], approvedFileRoots: [], approvedRegistryRoots: [], metadataJson: '{}' })
})
it('aborts a pending lifecycle mutation on workspace loss and suppresses its late receipt', async () => {
  let resolve!: (value: unknown) => void; let signal: AbortSignal | undefined
  transport.post.mockImplementationOnce((_url: string, _body: unknown, options: { signal: AbortSignal }) => { signal = options.signal; return new Promise(done => { resolve = done }) })
  await render('/connections/connection-id')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Disable Connection' })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await render('/connections/connection-id', session([], 'other-target'))
  await act(async () => resolve({ data: { ...connection, status: 'Disabled' } }))
  expect(signal?.aborted).toBe(true)
  expect(document.body.textContent).not.toContain('governed.portal')
  await expect.element(page.getByText(/Authentication Source viewing permission is required/)).toBeVisible()
})
it('does not retry a conflicting lifecycle mutation automatically', async () => {
  transport.post.mockRejectedValueOnce(Object.assign(new Error('conflict'), { isAxiosError: true, response: { status: 409 } }))
  await render('/connections/connection-id')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Disable Connection' })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await expect.element(page.getByText(/This item changed or cannot be modified/)).toBeVisible()
  expect(transport.post).toHaveBeenCalledTimes(1)
})
it('derives Microsoft browser identity from the server and publishes only the validated profile receipt', async () => {
  const fallback=transport.get.getMockImplementation()!
  transport.get.mockImplementation(async(url:string,...args:unknown[])=>url.endsWith('/capabilities')?{data:{targetOrganizationId:target,cloudEnvironments:['Commercial'],publicAuthenticationMode:'None',statuses:['Draft','Active','Disabled','Retired'],microsoftBrowserProfileAvailable:true}}:url.endsWith('/connection-id')?{data:{...connection,serviceType:'browser.microsoft-entra'}}:fallback(url,...args))
  const fingerprint='a'.repeat(64)
  transport.post.mockImplementation(async(url:string)=>({data:url.endsWith('/validate-microsoft-browser')?{targetOrganizationId:target,connectionId:connection.id,configurationValid:true,connectivityStatus:'HumanAuthenticationRequired',fingerprint}:{targetOrganizationId:target,connectionId:connection.id,connectionVersionId:'published-browser',fingerprint,authenticationMode:'Interactive'}}))
  await render('/connections/connection-id')
  await expect.element(page.getByText(/ARTY supplies the destination and identity settings/)).toBeVisible()
  expect(document.body.textContent).not.toContain('Approved application source version');expect(document.body.textContent).not.toContain('Approved hosts')
  await expect.element(page.getByRole('button',{name:'Publish and activate version'})).toBeDisabled()
  await act(async()=>userEvent.click(page.getByRole('button',{name:'Validate configuration'})))
  await expect.element(page.getByText(/Connectivity: HumanAuthenticationRequired/)).toBeVisible()
  expect(transport.post.mock.calls[0][1]).toEqual({})
  await act(async()=>userEvent.click(page.getByRole('button',{name:'Publish and activate version'})))
  expect(transport.post).toHaveBeenCalledTimes(1)
  await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm',exact:true})))
  expect(transport.post.mock.calls[1][1]).toEqual({expectedConcurrencyToken:'server-token',validatedConfigurationFingerprint:fingerprint})
  expect(JSON.stringify(transport.post.mock.calls)).not.toMatch(/directoryTenantId|credentialReference|approvedHosts|issuer/)
})
it('rejects a Microsoft profile validation receipt from another Target before enabling publication', async()=>{
  const fallback=transport.get.getMockImplementation()!
  transport.get.mockImplementation(async(url:string,...args:unknown[])=>url.endsWith('/capabilities')?{data:{targetOrganizationId:target,cloudEnvironments:['Commercial'],publicAuthenticationMode:'None',statuses:['Draft','Active','Disabled','Retired'],microsoftBrowserProfileAvailable:true}}:url.endsWith('/connection-id')?{data:{...connection,serviceType:'browser.microsoft-entra'}}:fallback(url,...args))
  transport.post.mockResolvedValueOnce({data:{targetOrganizationId:'foreign',connectionId:connection.id,configurationValid:true,connectivityStatus:'HumanAuthenticationRequired',fingerprint:'a'.repeat(64)}})
  await render('/connections/connection-id');await expect.element(page.getByText(/ARTY supplies the destination/)).toBeVisible()
  await act(async()=>userEvent.click(page.getByRole('button',{name:'Validate configuration'})))
  await expect.element(page.getByRole('button',{name:'Publish and activate version'})).toBeDisabled()
  expect(transport.post).toHaveBeenCalledTimes(1)
})
