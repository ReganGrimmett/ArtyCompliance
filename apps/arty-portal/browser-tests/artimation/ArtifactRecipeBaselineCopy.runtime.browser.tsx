import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtifactRecipeBaselineCopy from '../../src/features/artimation/ArtifactRecipeBaselineCopy'

const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'
const artifactId = '20000000-0000-0000-0000-000000000001'
const recipeId = '30000000-0000-0000-0000-000000000001'
const sourceId = '40000000-0000-0000-0000-000000000001'
const session: ArtySessionValue = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target,
  targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null,
  designation: null, token: 'test-only', permissions: Object.values(P) }, account: null, workspaces: [], workspaceSessionKey: 'baseline-copy', preferredWorkspaceKey: null,
  initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
const reload = vi.fn(); let root: Root | null = null; let host: HTMLDivElement | null = null
async function render() {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host)
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={session}>
    <ArtifactRecipeBaselineCopy artifactId={artifactId} artifactToken="artifact-token" configurationToken="configuration-token"
      recipeId={recipeId} recipeToken="recipe-token" editable reload={reload} />
  </ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(() => {
  transport.get.mockResolvedValue({ data: { skip: 0, take: 25, totalCount: 2, items: [
    { state: { id: recipeId, key: 'artifact.current', sourceType: 'Organization', ownerOrganizationId: target, status: 'Draft', currentPublishedVersionNumber: null, draftBaseVersionNumber: null, concurrencyToken: 'recipe-token' }, name: 'Current Artifact', description: null, runnerType: 'Web', serviceType: 'microsoft.graph', createdAtUtc: new Date().toISOString(), updatedAtUtc: null },
    { state: { id: sourceId, key: 'artifact.baseline', sourceType: 'Organization', ownerOrganizationId: target, status: 'Published', currentPublishedVersionNumber: 1, draftBaseVersionNumber: null, concurrencyToken: 'source-token' }, name: 'Conditional Access baseline', description: null, runnerType: 'Web', serviceType: 'microsoft.graph', createdAtUtc: new Date().toISOString(), updatedAtUtc: null },
  ] } }); transport.post.mockResolvedValue({ data: { id: recipeId, concurrencyToken: 'next-token' } })
})
afterEach(async () => { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks() })

it('copies Builder steps into the Artifact-owned Recipe without binding to the source Recipe', async () => {
  await render()
  await expect.element(page.getByText('The automations remain separate, and later changes do not affect each other.')).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Automation to copy' })))
  await act(async () => userEvent.keyboard('{ArrowDown}{Enter}'))
  await act(async () => (Array.from(document.querySelectorAll('button')).find(button => button.textContent === 'Copy steps') as HTMLButtonElement).click())
  await expect.element(page.getByRole('dialog')).toBeVisible()
  await act(async () => (Array.from(document.querySelectorAll('button')).find(button => button.textContent === 'Copy and replace steps') as HTMLButtonElement).click())
  await expect.poll(() => transport.post.mock.calls.length).toBe(1)
  expect(transport.post.mock.calls[0][0]).toBe(`/api/organizations/${target}/artifacts/library/${artifactId}/automation-ui/recipe/copy-steps`)
  expect(transport.post.mock.calls[0][1]).toEqual({ expectedArtifactConcurrencyToken: 'artifact-token', expectedConfigurationConcurrencyToken: 'configuration-token',
    expectedRecipeConcurrencyToken: 'recipe-token', sourceRecipeId: sourceId, expectedSourceConcurrencyToken: 'source-token' })
  expect(reload).toHaveBeenCalledOnce()
})
