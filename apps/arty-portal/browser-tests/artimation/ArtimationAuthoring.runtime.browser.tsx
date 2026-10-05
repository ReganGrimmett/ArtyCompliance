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
import ArtimationRecipeInventory from '../../src/features/artimation/ArtimationRecipeInventory'
import ArtimationRecipeDetailPage from '../../src/features/artimation/ArtimationRecipeDetail'
import ArtimationScriptDetailPage from '../../src/features/artimation/ArtimationScriptDetail'
import type { RecipeDraft } from '../../src/services/api/artimationAuthoring'
const transport = vi.hoisted(() => ({ recipes: vi.fn(), recipe: vi.fn(), history: vi.fn(), script: vi.fn(), versions: vi.fn(), runs: vi.fn(), source: vi.fn(), write: vi.fn(), catalog: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: { get: transport.catalog } }))
vi.mock('../../src/services/api/artimationAuthoring', async importOriginal => ({ ...await importOriginal<typeof import('../../src/services/api/artimationAuthoring')>(), readRecipeList: transport.recipes, readRecipeDetail: transport.recipe,
  readRecipeVersions: transport.history, readScriptDetail: transport.script, readScriptVersions: transport.versions,
  readScriptTestRuns: transport.runs, readScriptSource: transport.source, authoringWrite: transport.write }))
const target = '10000000-0000-0000-0000-000000000001'
let host: HTMLDivElement | null = null; let root: Root | null = null
function session(permissions: string[] = Object.values(P), actor = target): ArtySessionValue {
  return { account: null, context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target,
    targetOrganizationName: 'Target', actorOrganizationId: actor, actorOrganizationName: 'Actor', role: 'Member',
    accessPath: actor === target ? 'DirectMember' : 'ProviderDelegated', accessGrantId: actor === target ? null : 'grant',
    designation: null, token: 'test-only', permissions }, workspaceSessionKey: `session-${actor}`, preferredWorkspaceKey: null,
    workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {},
    chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
const draft: RecipeDraft = { name: 'Browser evidence', description: null, runnerType: 'Web', serviceType: 'CustomWeb', schemaVersion: 2,
  recipeJson: '{"schemaVersion":2}', destinationHosts: ['example.test'], supportedCloudEnvironments: ['Commercial'] }
const state = { id: 'recipe-id', key: 'evidence.recipe', sourceType: 'Organization', ownerOrganizationId: target,
  status: 'Draft', currentPublishedVersionNumber: null, draftBaseVersionNumber: null, concurrencyToken: 'server-token' }
async function render(path: string, value = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}>
    <MemoryRouter initialEntries={[path]}><Routes><Route path="/recipes" element={<ArtimationRecipeInventory />} />
      <Route path="/recipes/:recipeId" element={<ArtimationRecipeDetailPage />} /><Route path="/scripts/:scriptId" element={<ArtimationScriptDetailPage />} /></Routes></MemoryRouter>
  </ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(() => {
  transport.catalog.mockResolvedValue({ data: { schemaVersion: 2, maximumNodes: 500, nodes: [], actions: [], runnerTypes: ['Web', 'Windows'], valueTypes: [], failureBehaviors: [] } })
  transport.recipes.mockResolvedValue({ skip: 0, take: 25, totalCount: 1, items: [{ state, name: draft.name, runnerType: 'Web', description: null }] })
  transport.recipe.mockResolvedValue({ recipe: { state, name: draft.name }, draft })
  transport.history.mockResolvedValue({ skip: 0, take: 25, totalCount: 0, items: [] })
  transport.script.mockResolvedValue({ state: { ...state, id: 'script-id', hasDraft: true }, draft: { concurrencyToken: state.concurrencyToken,
    draft: { name: 'Governed Script', description: null, runtimeEngine: 'PowerShell7', content: 'Write-Output "safe"', parameters: [], outputs: [], requiredModules: [], requiredRunnerCapabilities: [] } } })
  transport.versions.mockResolvedValue([]); transport.runs.mockResolvedValue([])
})
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks() } })
it('uses persisted inventory and blocks delegated private authoring reads', async () => {
  await render('/recipes', session(Object.values(P), 'other-actor'))
  await expect.element(page.getByText('Recipe authoring is available in the direct source owner workspace.')).toBeVisible()
  expect(transport.recipes).not.toHaveBeenCalled()
  await render('/recipes', session([P.artimationAutomationView]))
  await expect.element(page.getByRole('link', { name: 'Browser evidence' })).toBeVisible()
  expect(document.body.textContent).not.toContain('Create Recipe')
})
it('saves only the server concurrency token and keeps conflicting edits recoverable', async () => {
  await render('/recipes/recipe-id')
  await expect.element(page.getByRole('textbox', { name: 'Recipe name' })).toBeVisible()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Recipe name' }), 'Changed draft'))
  transport.write.mockRejectedValueOnce(Object.assign(new Error('conflict'), { isAxiosError: true, response: { status: 409 } }))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Save draft', exact: true })))
  await expect.element(page.getByRole('button', { name: 'Reload server version' })).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'Recipe name' })).toHaveValue('Changed draft')
  const body = transport.write.mock.calls[0][4]
  expect(body.expectedConcurrencyToken).toBe('server-token')
  expect(body).not.toHaveProperty('actorOrganizationId')
  expect(body).not.toHaveProperty('targetOrganizationId')
})
it('requires saved Recipe validation before publication and hides forbidden edits', async () => {
  await render('/recipes/recipe-id', session([P.artimationAutomationView]))
  await expect.element(page.getByRole('textbox', { name: 'Recipe name' })).toBeDisabled()
  expect(document.body.textContent).not.toContain('Save draft')
  expect(document.body.textContent).not.toContain('Publish saved draft')
  expect(transport.write).not.toHaveBeenCalled()
})
it('does not publish a Script without a genuine matching successful test receipt', async () => {
  transport.write.mockResolvedValueOnce({ id: 'validation-id', succeeded: true, diagnosticsJson: '[]', draftFingerprint: 'fingerprint' })
  await render('/scripts/script-id')
  await expect.element(page.getByRole('button', { name: 'Publish tested Script' })).toBeDisabled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Validate Script', exact: true })))
  await expect.element(page.getByText('Saved Script passed server validation.')).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'Publish tested Script' })).toBeDisabled()
  transport.runs.mockResolvedValue([{ id: 'foreign-run', state: 'Succeeded', validationSnapshotId: 'validation-id', targetOrganizationId: 'other-target', testSnapshotId: 'foreign-receipt', concurrencyToken: 'run-token' }])
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Refresh test runs' })))
  await expect.element(page.getByRole('button', { name: 'Publish tested Script' })).toBeDisabled()
  transport.runs.mockResolvedValue([{ id: 'run-id', state: 'Succeeded', validationSnapshotId: 'validation-id', targetOrganizationId: target, testSnapshotId: 'real-receipt-id', concurrencyToken: 'run-token' }])
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Refresh test runs' })))
  await expect.element(page.getByRole('button', { name: 'Publish tested Script' })).toBeEnabled()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'PowerShell source' }), 'Write-Output "modified"'))
  await expect.element(page.getByRole('button', { name: 'Publish tested Script' })).toBeDisabled()
})
it('invalidates Script validation when the contract has unsaved edits', async () => {
  await render('/scripts/script-id')
  await expect.element(page.getByRole('button', { name: 'Validate Script' })).toBeEnabled()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Parameter, output and module contract' }), '{}'))
  await expect.element(page.getByRole('button', { name: 'Validate Script' })).toBeDisabled()
})


it('serializes autosave checkpoints and carries forward only server-issued tokens', async () => {
  let finish!: (value: { concurrencyToken: string }) => void
  transport.write.mockImplementationOnce(() => new Promise(resolve => { finish = resolve }))
    .mockResolvedValue({ concurrencyToken: 'checkpoint-two' })
  await render('/recipes/recipe-id')
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Recipe name' }), 'First autosave'))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 1000)))
  await expect.poll(() => transport.write.mock.calls.length).toBe(1)
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Recipe name' }), 'Latest autosave'))
  expect(transport.write).toHaveBeenCalledTimes(1)
  await act(async () => finish({ concurrencyToken: 'checkpoint-one' }))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 1000)))
  await expect.poll(() => transport.write.mock.calls.length).toBe(2)
  expect(transport.write.mock.calls[0][3]).toBe('draft/checkpoint')
  expect(transport.write.mock.calls[0][4].expectedConcurrencyToken).toBe('server-token')
  expect(transport.write.mock.calls[1][4]).toMatchObject({ expectedConcurrencyToken: 'checkpoint-one', draft: { name: 'Latest autosave' } })
  await expect.element(page.getByText('Server checkpoint saved')).toBeVisible()
})
it('aborts a pending private checkpoint when owner authority is lost', async () => {
  let finish!: (value: { concurrencyToken: string }) => void
  transport.write.mockImplementationOnce(() => new Promise(resolve => { finish = resolve }))
  await render('/recipes/recipe-id')
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Recipe name' }), 'Private owner changes'))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 1000)))
  await expect.poll(() => transport.write.mock.calls.length).toBe(1)
  const signal = transport.write.mock.calls[0][5] as AbortSignal
  await render('/recipes/recipe-id', session(Object.values(P), 'other-actor'))
  expect(signal.aborted).toBe(true)
  expect(document.body.textContent).not.toContain('Private owner changes')
  await act(async () => finish({ concurrencyToken: 'late-owner-result' }))
  expect(transport.write).toHaveBeenCalledTimes(1)
})
