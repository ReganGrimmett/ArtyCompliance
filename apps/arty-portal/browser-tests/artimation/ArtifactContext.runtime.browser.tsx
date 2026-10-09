import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import type { OrganizationArtifactDetail } from '../../src/services/api/organizationArtifacts'
import ArtifactAutomationExperience from '../../src/features/artifacts/components/workspace/ArtifactAutomationExperience'
import ArtimationAutomationWorkspacePage from '../../src/features/artimation/ArtimationAutomationWorkspacePage'
const transport = vi.hoisted(() => ({ get: vi.fn(), put: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'
const artifactId = '20000000-0000-0000-0000-000000000001'
const recipeId = '30000000-0000-0000-0000-000000000001'
const session: ArtySessionValue = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions: Object.values(P) }, account: null, workspaces: [], workspaceSessionKey: 'artifact-acceptance', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
const detail = { artifact: { artifactId, ownerOrganizationId: target, name: 'Existing Artifact', artifactType: 'Windows', collectionMethod: 'Automatic', isArchived: false, isDeleted: false, concurrencyToken: 'artifact-token', objectiveMappingCount: 2, assessmentUseCount: 1 }, applicability: [], objectiveMappings: [], configuration: null } as unknown as OrganizationArtifactDetail
let root: Root | null = null; let host: HTMLDivElement | null = null
let checkpoint = { targetOrganizationId: target, artifactId, concurrencyToken: null as string | null, draft: { recipeId: null as string | null, wizardStep: 0 } }
function tree(current: ArtySessionValue, content: React.ReactNode) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter>{content}</MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(current = session, content = <ArtifactAutomationExperience detail={detail} />) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host)
  await act(async () => root!.render(tree(current, content)))
}
beforeEach(() => {
  checkpoint = { targetOrganizationId: target, artifactId, concurrencyToken: null, draft: { recipeId: null, wizardStep: 0 } }
  transport.get.mockImplementation(async (url: string) => {
    if (url.endsWith('/automation-ui')) return { data: checkpoint }
    if (url.endsWith('/automation-ui/runtime')) return { data: { targetOrganizationId: target, artifactId, activeRunCount: 0, runs: { skip: 0, take: 25, totalCount: 0, items: [] } } }
    if (url.endsWith('/artifact-automations')) return { data: { items: [{ artifactId, artifactName: 'Existing Artifact', targetOrganizationId: target, recipeId, recipeVersionId: null, state: 'Draft', scheduleExpression: null }], totalCount: 1, skip: 0, take: 25 } }
    if (url.endsWith('/recipes')) return { data: { items: [{ state: { id: recipeId, key: 'owned', status: 'Draft' }, name: 'Owned Recipe' }], totalCount: 1, skip: 0, take: 25 } }
    if (url.endsWith(`/recipes/${recipeId}`)) return { data: { recipe: { name: 'Owned Recipe', state: { id: recipeId, key: 'owned', ownerOrganizationId: target, sourceType: 'Organization', status: 'Draft', concurrencyToken: 'recipe-token' } }, draft: { name: 'Owned Recipe', description: 'Collection goal', runnerType: 'Web', serviceType: 'browser.test', schemaVersion: 2, recipeJson: '{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"sequence","children":[]}]}', supportedCloudEnvironments: ['Commercial'], destinationHosts: ['example.com'] } } }
    if (url.endsWith('/capabilities')) return { data: { schemaVersion: 2, maximumNodes: 10, failureBehaviors: ['Stop'], nodes: [{ type: 'sequence', ports: [{ name: 'children', kind: 'list' }] }], actions: [], runnerTypes: ['Web'], valueTypes: ['string'] } }
    if (url.endsWith('/schedules')) return { data: { artifactId, items: [], totalCount: 0, skip: 0, take: 25 } }
    if (url.endsWith('/test-runs')) return { data: [] }
    throw new Error(`Unexpected test request: ${url}`)
  })
  transport.put.mockImplementation(async (_url: string, body: { draft: typeof checkpoint.draft }) => { checkpoint = { ...checkpoint, concurrencyToken: 'configuration-token', draft: body.draft }; return { data: checkpoint } })
  transport.post.mockImplementation(async (url: string) => {
    if (!url.endsWith('/automation-ui/recipe')) throw new Error(`Unexpected test mutation: ${url}`)
    checkpoint = { ...checkpoint, concurrencyToken: 'configuration-token', draft: { recipeId, wizardStep: 0 } }
    return { data: checkpoint }
  })
})
afterEach(async () => { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks(); await page.viewport(1440, 900) })
it('shows the approved Artifact setup hierarchy without fake active or successful state', async () => {
  await render(); await expect.element(page.getByRole('heading', { name: 'Automation Setup', exact: true })).toBeVisible()
  await expect.element(page.getByRole('heading', { name: 'Automation Setup Roadmap' })).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'Configure Automation', exact: true })).toBeVisible()
  expect(document.body.textContent).not.toContain('Automation Active'); expect(document.body.textContent).not.toContain('Validation Passed')
  expect(transport.post).not.toHaveBeenCalled()
})
it('creates an Artifact-owned Recipe and keeps the four-step authoring workflow within the existing Artifact', async () => {
  await render(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Configure Automation', exact: true })))
  await expect.element(page.getByRole('button', { name: 'Create this Artifact automation', exact: true })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Create this Artifact automation', exact: true })))
  await expect.element(page.getByRole('heading', { name: 'Automation Details' })).toBeVisible()
  expect(transport.post.mock.calls[0][0]).toBe(`/api/organizations/${target}/artifacts/library/${artifactId}/automation-ui/recipe`)
  expect(transport.post.mock.calls[0][1]).toEqual({ expectedArtifactConcurrencyToken: 'artifact-token', expectedConcurrencyToken: null })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Continue to Builder' })))
  await expect.element(page.getByRole('heading', { name: 'Available Steps' })).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'Advanced Recipe JSON' })).not.toBeInTheDocument()
  expect(checkpoint.draft.wizardStep).toBe(1)
})
it('hides editing without server-granted authoring permissions and suppresses old Target data immediately', async () => {
  const readOnly = { ...session, context: { ...session.context!, permissions: [P.artifactView, P.artimationAutomationView] } }
  await render(readOnly); await expect.element(page.getByRole('heading', { name: 'Automation Setup', exact: true })).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'Configure Automation', exact: true })).not.toBeInTheDocument()
  const other = { ...session, workspaceSessionKey: 'other-target', context: { ...session.context!, targetOrganizationId: '10000000-0000-0000-0000-000000000002' } }
  await act(async () => root!.render(tree(other, <ArtifactAutomationExperience detail={detail} />)))
  await expect.element(page.getByRole('heading', { name: 'Automation Setup', exact: true })).not.toBeInTheDocument()
  expect(document.body.textContent).not.toContain('Existing Artifact')
})
it('renders setup at laptop, wide, ultrawide, split and mobile widths without page overflow', async () => {
  await render(); await expect.element(page.getByRole('heading', { name: 'Automation Setup', exact: true })).toBeVisible()
  for (const width of [1366, 1920, 2560, 900, 390]) { await act(async () => { await page.viewport(width, 900); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) }); expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1) }
})
it('global oversight links to the originating Artifact and exposes no competing create workflow', async () => {
  await render(session, <ArtimationAutomationWorkspacePage />)
  await expect.element(page.getByRole('link', { name: 'Open Artifact Automation' })).toBeVisible()
  expect(document.querySelector('a[href="/artifacts/' + artifactId + '?tab=automation"]')).not.toBeNull()
  await expect.element(page.getByRole('button', { name: 'Create Recipe' })).not.toBeInTheDocument()
  expect(transport.post).not.toHaveBeenCalled()
})
it('locks Artifact automation edits while its published version is pending review', async () => {
  await render(session, <ArtifactAutomationExperience detail={detail} pendingReview />)
  await expect.element(page.getByRole('heading', { name: 'Automation Setup', exact: true })).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'Configure Automation', exact: true })).not.toBeInTheDocument()
  await expect.element(page.getByText('The Artifact is pending approval. Complete its review before editing automation configuration.')).toBeVisible()
  expect(transport.put).not.toHaveBeenCalled(); expect(transport.post).not.toHaveBeenCalled()
})
it('read-only configured Artifact inspection navigates locally without submitting a checkpoint mutation', async () => {
  checkpoint = { targetOrganizationId: target, artifactId, concurrencyToken: 'config-token', draft: { recipeId, wizardStep: 0 } }
  const readOnly = { ...session, context: { ...session.context!, permissions: [P.artifactView, P.artimationAutomationView] } }
  await render(readOnly)
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Configure Last Test Run' })))
  await expect.element(page.getByRole('heading', { name: 'Validation Settings', exact: true })).toBeVisible()
  await act(async () => userEvent.click(page.getByText('Details', { exact: true })))
  await expect.element(page.getByRole('heading', { name: 'Automation Details', exact: true })).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'Automation Name' })).toBeDisabled()
  expect(transport.put).not.toHaveBeenCalled(); expect(transport.post).not.toHaveBeenCalled()
})
it('recovers an exact published Recipe in the Artifact review without replacing it with an empty draft', async () => {
  checkpoint = { targetOrganizationId: target, artifactId, concurrencyToken: 'config-token', draft: { recipeId, wizardStep: 3 } }
  const previous = transport.get.getMockImplementation()!
  transport.get.mockImplementation(async (url: string) => {
    if (url.endsWith(`/recipes/${recipeId}`)) return { data: { recipe: { name: 'Published Recipe', state: { id: recipeId, key: 'owned', ownerOrganizationId: target, sourceType: 'Organization', status: 'Published', currentPublishedVersionNumber: 1, concurrencyToken: 'published-token' } }, draft: null } }
    if (url.endsWith('/versions')) return { data: { items: [{ version: { artimationDefinitionId: recipeId, artimationVersionId: 'published-version', versionNumber: 1 }, recipe: { name: 'Preserved published workflow', description: 'Published collection goal', runnerType: 'Web', serviceType: 'browser.test', schemaVersion: 2, recipeJson: '{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"sequence","children":[]}]}', supportedCloudEnvironments: ['Commercial'], destinationHosts: ['example.com'] } }], totalCount: 1, skip: 0, take: 25 } }
    return previous(url)
  })
  await render(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Configure Automation', exact: true })))
  await expect.element(page.getByText('Automation: Preserved published workflow', { exact: true })).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'Create Working Draft', exact: true })).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'Publish automation', exact: true })).toBeDisabled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Activate Automation', exact: true })))
  await expect.element(page.getByText(/pins this Artifact automation’s current immutable version automatically/)).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Activate Automation', exact: true })))
  await expect.element(page.getByRole('heading', { name: 'Activate this Artifact automation?' })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Cancel', exact: true })))
  await expect.element(page.getByText('Automation: Preserved published workflow', { exact: true })).toBeVisible()
  expect(transport.post).not.toHaveBeenCalled(); expect(transport.put.mock.calls.every(call => call[0].endsWith('/automation-ui'))).toBe(true)
})
