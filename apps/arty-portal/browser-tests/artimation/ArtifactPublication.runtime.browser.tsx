import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtifactAutomationPublication from '../../src/features/artimation/ArtifactAutomationPublication'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'; const artifactId = '20000000-0000-0000-0000-000000000001'
const recipeId = '30000000-0000-0000-0000-000000000001'; const versionId = '40000000-0000-0000-0000-000000000001'
const session: ArtySessionValue = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target,
  targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null,
  designation: null, token: 'test-only', permissions: Object.values(P) }, account: null, workspaces: [], workspaceSessionKey: 'artifact-publication', preferredWorkspaceKey: null,
  initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
const receipt = { checkpoint: { targetOrganizationId: target, artifactId, concurrencyToken: 'next-config-token', draft: { recipeId, wizardStep: 3 } },
  artifactConcurrencyToken: 'next-artifact-token', artifactDefinitionId: 'definition-id', artifactDefinitionVersionId: 'definition-version', recipeId, recipeVersionId: versionId }
const published = vi.fn(); let root: Root | null = null; let host: HTMLDivElement | null = null
function tree(current = session, disabled = false) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter><ArtifactAutomationPublication artifactId={artifactId} artifactToken="artifact-token" configurationToken="config-token" recipeId={recipeId} boundVersionId={null} disabled={disabled} onPublished={published} /></MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(current = session, disabled = false) { Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host); await act(async () => root!.render(tree(current, disabled))) }
beforeEach(() => { transport.post.mockResolvedValue({ data: receipt }) })
afterEach(async () => { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks() })
it('activates the Artifact-owned automation without exposing Recipe version selection', async () => {
  await render(); await expect.element(page.getByRole('combobox', { name: 'Published Recipe version' })).not.toBeInTheDocument()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Activate Automation', exact: true })))
  await expect.element(page.getByRole('dialog')).toBeVisible(); expect(transport.post).not.toHaveBeenCalled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm Activation' })))
  await expect.poll(() => published.mock.calls.length).toBe(1)
  expect(transport.get).not.toHaveBeenCalled()
  expect(transport.post.mock.calls[0][0]).toBe(`/api/organizations/${target}/artifacts/library/${artifactId}/automation-ui/publish`)
  expect(transport.post.mock.calls[0][1]).toEqual({ expectedArtifactConcurrencyToken: 'artifact-token', expectedConcurrencyToken: 'config-token' })
  expect(transport.post.mock.calls[0][1]).not.toHaveProperty('recipeVersionId')
})
it('locks activation without Definition permission or while the Artifact cannot be edited', async () => {
  await render({ ...session, context: { ...session.context!, permissions: session.context!.permissions.filter(permission => permission !== P.frameworkPublish) } })
  await expect.element(page.getByRole('button', { name: 'Activate Automation', exact: true })).toBeDisabled()
  await act(async () => root!.render(tree(session, true)))
  await expect.element(page.getByRole('button', { name: 'Activate Automation', exact: true })).toBeDisabled(); expect(transport.post).not.toHaveBeenCalled()
})
it('rejects a foreign Target activation receipt and preserves the current review', async () => {
  transport.post.mockResolvedValue({ data: { ...receipt, checkpoint: { ...receipt.checkpoint, targetOrganizationId: 'foreign-target' } } })
  await render(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Activate Automation', exact: true })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm Activation' })))
  await expect.element(page.getByText('The operation could not be verified. Your edits remain in this workspace; review them and retry.')).toBeVisible()
  expect(published).not.toHaveBeenCalled(); await expect.element(page.getByRole('dialog')).toBeVisible()
})
it('suppresses a late activation receipt after the workspace unmounts', async () => {
  let finish!: (value: { data: typeof receipt }) => void
  transport.post.mockImplementation(() => new Promise(resolve => { finish = resolve }))
  await render(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Activate Automation', exact: true })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm Activation' })))
  await expect.poll(() => transport.post.mock.calls.length).toBe(1)
  await act(async () => root!.render(<div>Other workspace</div>)); await act(async () => finish({ data: receipt }))
  expect(published).not.toHaveBeenCalled(); expect((transport.post.mock.calls[0][2] as { signal: AbortSignal }).signal.aborted).toBe(true)
})