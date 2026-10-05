import { assertArtimationAccessibility } from './accessibility'
import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { ThemeProvider, CssBaseline } from '@mui/material'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationAutomationDrafts from '../../src/features/artimation/ArtimationAutomationDrafts'
import ArtimationAutomationDraftDetail from '../../src/features/artimation/ArtimationAutomationDraftDetail'
import { newAutomationDraft } from '../../src/services/api/artimationAutomationAuthoring'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn(), put: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
let host: HTMLDivElement | null = null; let root: Root | null = null
function session(actor = 'target', permissions: string[] = Object.values(P)): ArtySessionValue {
  return { account: null, context: { organizationId: 'target', organizationName: 'Target', targetOrganizationId: 'target', targetOrganizationName: 'Target',
    actorOrganizationId: actor, actorOrganizationName: 'Actor', role: 'Member', accessPath: actor === 'target' ? 'DirectMember' : 'ProviderDelegated', accessGrantId: actor === 'target' ? null : 'grant', designation: null, token: 'test-only', permissions },
    workspaceSessionKey: `session-${actor}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null,
    signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
const draft = { ...newAutomationDraft(), name: 'Artifact collection', artifactType: 'Evidence', artimationDefinitionId: 'recipe-id', artimationVersionId: 'recipe-version',
  frameworkMappings: [{ frameworkId: 'framework', frameworkVersionId: 'framework-version', logicalNodeId: 'node', mappingScope: 'Node' }] }
const item = { id: 'draft-id', key: 'collection.evidence', sourceType: 'Customer', sourceOrganizationId: 'target', status: 'Draft', concurrencyToken: 'server-token', currentPublishedVersionNumber: null, draftBaseVersionNumber: null, draft }
async function render(path: string, value = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}>
    <MemoryRouter initialEntries={[path]}><Routes><Route path="/drafts" element={<ArtimationAutomationDrafts />} />
    <Route path="/drafts/new" element={<ArtimationAutomationDraftDetail />} /><Route path="/drafts/:definitionId" element={<ArtimationAutomationDraftDetail />} />
    <Route path="/compliance/artimation/automations/drafts/:definitionId" element={<ArtimationAutomationDraftDetail />} /></Routes></MemoryRouter>
  </ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(() => { transport.get.mockResolvedValue({ data: item }) })
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks() } })
it('preserves exact Recipe and framework bindings on a conflict and keeps edits visible', async () => {
  await render('/drafts/draft-id')
  await expect.element(page.getByRole('button', { name: 'Publish saved automation' })).toBeEnabled()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Automation name' }), 'Changed automation'))
  await expect.element(page.getByRole('button', { name: 'Publish saved automation' })).toBeDisabled()
  transport.put.mockRejectedValue(Object.assign(new Error('conflict'), { isAxiosError: true, response: { status: 409 } }))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Save automation draft' })))
  await expect.element(page.getByRole('button', { name: 'Reload server version' })).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'Automation name' })).toHaveValue('Changed automation')
  const [path, body] = transport.put.mock.calls[0]
  expect(path).toBe('/api/organizations/target/artimation/automations/draft-id/draft')
  expect(body.expectedConcurrencyToken).toBe('server-token'); expect(body.draft.artimationVersionId).toBe('recipe-version')
  expect(body.draft.frameworkMappings).toEqual(draft.frameworkMappings); expect(body).not.toHaveProperty('actorOrganizationId')
})
it('blocks malformed advanced edits and permission-denied private reads', async () => {
  await render('/drafts/draft-id')
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Advanced evidence and applicability configuration' }), '{'))
  await expect.element(page.getByRole('button', { name: 'Publish saved automation' })).toBeDisabled()
  await expect.element(page.getByRole('button', { name: 'Save automation draft' })).toBeDisabled()
  const calls = transport.get.mock.calls.length
  await render('/drafts/draft-id', session('target', [P.artimationAutomationView]))
  await expect.element(page.getByText('Automation draft authoring requires an authorized owner context and automation/definition management permissions.')).toBeVisible()
  expect(transport.get).toHaveBeenCalledTimes(calls)
})
it('creates a delegated Provider automation through server-owned source selection', async () => {
  transport.post.mockResolvedValue({ data: { ...item, sourceType: 'Provider', sourceOrganizationId: 'provider' } })
  transport.get.mockResolvedValue({ data: { ...item, sourceType: 'Provider', sourceOrganizationId: 'provider' } })
  await render('/drafts/new', session('provider'))
  await act(async () => { await userEvent.fill(page.getByRole('textbox', { name: 'Automation key' }), 'provider.collection'); await userEvent.fill(page.getByRole('textbox', { name: 'Automation name' }), 'Provider evidence')
    await userEvent.fill(page.getByRole('textbox', { name: 'Artifact type' }), 'Evidence'); await userEvent.fill(page.getByRole('textbox', { name: 'Published Recipe ID', exact: true }), 'recipe-id')
    await userEvent.fill(page.getByRole('textbox', { name: 'Exact published Recipe version ID' }), 'recipe-version') })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Create automation draft' })))
  await expect.element(page.getByRole('textbox', { name: 'Automation name' })).toHaveValue('Artifact collection')
  const body = transport.post.mock.calls[0][1]; expect(body.sourceType).toBe('Provider'); expect(body).not.toHaveProperty('sourceOrganizationId')
})
it('aborts pending draft mutations when owner authority is lost', async () => {
  transport.put.mockImplementation(() => new Promise(() => {}))
  await render('/drafts/draft-id')
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Automation name' }), 'Pending changes'))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Save automation draft' })))
  const signal = transport.put.mock.calls[0][2].signal as AbortSignal
  await render('/drafts/draft-id', session('target', [P.artimationAutomationView]))
  expect(signal.aborted).toBe(true)
  expect(document.body.textContent).not.toContain('Pending changes')
})
