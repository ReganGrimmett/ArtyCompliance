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
import ArtimationRecorderPage from '../../src/features/artimation/ArtimationRecorderPage'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn(), put: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
let host: HTMLDivElement | null = null; let root: Root | null = null
function session(actor = 'owner'): ArtySessionValue {
  return { account: null, context: { organizationId: 'owner', organizationName: 'Owner', targetOrganizationId: 'owner', targetOrganizationName: 'Owner', actorOrganizationId: actor,
    actorOrganizationName: 'Actor', role: 'Member', accessPath: actor === 'owner' ? 'DirectMember' : 'ProviderDelegated', accessGrantId: actor === 'owner' ? null : 'grant', designation: null, token: 'test-only', permissions: Object.values(P) },
    workspaceSessionKey: `session-${actor}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
const draft = { name: 'Web evidence', runnerType: 'Web', serviceType: 'CustomWeb', description: null, schemaVersion: 2, recipeJson: '{}', destinationHosts: ['example.test'], supportedCloudEnvironments: ['Commercial'] }
const recording = { sessionId: 'session', state: 'Recording', concurrencyToken: 'record-token', actionCount: 1, compiledRecipeJson: null,
  context: { sessionId: 'session', actorOrganizationId: 'owner', targetOrganizationId: 'owner', recipeOwnerOrganizationId: 'owner', recipeDefinitionId: 'recipe', draftConcurrencyToken: 'draft-token', connectionId: 'connection', connectionVersionId: 'version', serviceType: 'CustomWeb', cloudEnvironment: 'Commercial', allowedHosts: ['example.test'], expiresAtUtc: '2099-01-01' },
  snapshot: { entries: [{ action: { clientEventId: 'event', sequence: 1, actionType: 'browser.navigate', inputsJson: '{"url":"https://example.test"}' }, receipt: { nodeId: 'recorded-0001', eventFingerprint: 'fingerprint' } }] } }
async function render(path: string, value = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}>
    <MemoryRouter initialEntries={[path]}><Routes><Route path="/recipes/:recipeId/recording" element={<ArtimationRecorderPage />} /></Routes></MemoryRouter>
  </ArtySessionContext.Provider></ThemeProvider>))
}
async function chooseRecordingConnection() {
  await expect.element(page.getByRole('combobox', { name: 'Recording Connection', exact: true })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Recording Connection', exact: true })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Approved Web · CustomWeb' })))
  await act(async () => new Promise(resolve => setTimeout(resolve, 400)))
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Recording Connection version' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Version 1 · Commercial' })))
  await act(async () => new Promise(resolve => setTimeout(resolve, 400)))
}
beforeEach(() => {
  transport.get.mockImplementation(async (path: string) => ({ data: path.endsWith('/connections') ? { items: [{ id: 'connection', targetOrganizationId: 'owner', key: 'Approved Web', serviceType: 'CustomWeb', status: 'Active', currentPublishedVersionNumber: 1 }], totalCount: 1 }
    : path.endsWith('/connections/connection/versions') ? { connectionId: 'connection', items: [{ connectionId: 'connection', connectionVersionId: 'version', targetOrganizationId: 'owner', versionNumber: 1, cloudEnvironment: 'Commercial' }], totalCount: 1 }
    : path.endsWith('/capabilities') ? { recordingActions: [{ actionType: 'browser.fill', label: 'Fill field', requiredPermission: null, inputs: [{ name: 'selector', required: true }, { name: 'value', required: true }] }], maximumRecordingActions: 200, maximumReferenceImageBytes: 4194304 }
    : path.endsWith('/reference-images') ? [] : path.includes('/recordings/') ? recording : { recipe: { state: { id: 'recipe', ownerOrganizationId: 'owner', concurrencyToken: 'draft-token', status: 'Draft' } }, draft } }))
})
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks() } })
it('recovers the server timeline and appends only variable references for fill actions', async () => {
  await render('/recipes/recipe/recording?recording=session')
  await expect.element(page.getByText('Recording · 1 recorded actions')).toBeVisible()
  transport.post.mockResolvedValue({ data: { ...recording, actionCount: 2, concurrencyToken: 'next-token' } })
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Recorded action' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Fill field' })))
  await act(async () => new Promise(resolve => setTimeout(resolve, 400)))
  await act(async () => { await userEvent.fill(page.getByRole('textbox', { name: 'Recorded selector' }), '#account'); await userEvent.fill(page.getByRole('textbox', { name: 'Recorded value' }), 'accountName') })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Record action', exact: true })))
  await expect.element(page.getByText('Recording · 2 recorded actions')).toBeVisible()
  const body = transport.post.mock.calls[0][1]
  expect(body.expectedConcurrencyToken).toBe('record-token'); expect(body.action.sequence).toBe(2)
  expect(JSON.parse(body.action.inputsJson)).toEqual({ selector: '#account', value: { $ref: 'variables.accountName' } })
  expect(body).not.toHaveProperty('targetOrganizationId')
})
it('starts from the exact saved Recipe token and approved Connection version', async () => {
  transport.post.mockResolvedValue({ data: recording })
  await render('/recipes/recipe/recording')
  await chooseRecordingConnection()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Start recording session' })))
  await expect.element(page.getByText('Recording · 1 recorded actions')).toBeVisible()
  expect(transport.post.mock.calls[0][1]).toMatchObject({ expectedRecipeConcurrencyToken: 'draft-token', connectionId: 'connection', connectionVersionId: 'version' })
})
it('applies only a completed server graph while preserving saved Recipe metadata', async () => {
  const get = transport.get.getMockImplementation()!
  transport.get.mockImplementation(async (path: string, options: unknown) => path.includes('/recordings/') ? { data: { ...recording, state: 'Completed', compiledRecipeJson: '{"graphVersion":2}' } } : get(path, options))
  transport.put.mockResolvedValue({ data: { concurrencyToken: 'next' } })
  await render('/recipes/recipe/recording?recording=session')
  await expect.element(page.getByRole('button', { name: 'Use recorded graph in Recipe' })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Use recorded graph in Recipe' })))
  await expect.element(page.getByText('The completed recording is saved in the Recipe draft. Validate it before publication.')).toBeVisible()
  expect(transport.put.mock.calls[0][1]).toEqual({ expectedConcurrencyToken: 'draft-token', draft: { ...draft, recipeJson: '{"graphVersion":2}' } })
})
it('blocks delegated private recording reads and aborts owner work on context loss', async () => {
  await render('/recipes/recipe/recording', session('provider'))
  await expect.element(page.getByText('Recording requires the direct Recipe owner workspace.')).toBeVisible()
  expect(transport.get).not.toHaveBeenCalled()
  await render('/recipes/recipe/recording')
  await chooseRecordingConnection()
  transport.post.mockImplementation(() => new Promise(() => {}))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Start recording session' })))
  const signal = transport.post.mock.calls[0][2].signal as AbortSignal
  await render('/recipes/recipe/recording', session('provider'))
  expect(signal.aborted).toBe(true)
})

it('revokes verified reference previews when the owner workspace changes', async () => {
  const original = transport.get.getMockImplementation()!
  const image = { imageVersionId: 'image', state: 'Ready', concurrencyToken: 'image-token', expiresAtUtc: '2099-01-01', version: { imageVersionId: 'image', recordingSessionId: 'session', ownerOrganizationId: 'owner', recipeDefinitionId: 'recipe', nodeId: 'recorded-0001', width: 1, height: 1, bytes: 1, sha256Hex: '2d711642b726b04401627ca9fbac32f5c8530fb1903cc4db02258717921a4881', fingerprint: 'fingerprint' } }
  transport.get.mockImplementation(async (path: string, options: unknown) => path.endsWith('/reference-images') ? { data: [image] } : original(path, options))
  transport.post.mockResolvedValue({ data: { downloadUri: 'https://storage.example.test/image', expiresAtUtc: '2099-01-01', requiredHeaders: {} } })
  const fetch = vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response('x'))
  const revoke = vi.spyOn(URL, 'revokeObjectURL')
  try {
    await render('/recipes/recipe/recording?recording=session')
    await expect.element(page.getByRole('button', { name: 'Preview verified reference' })).toBeVisible()
    await act(async () => userEvent.click(page.getByRole('button', { name: 'Preview verified reference' })))
    await expect.element(page.getByRole('img', { name: 'Reference for recorded-0001' })).toBeVisible()
    const src = document.querySelector('img')!.getAttribute('src')!
    expect(src.startsWith('blob:')).toBe(true)
    await render('/recipes/recipe/recording', session('provider'))
    expect(revoke).toHaveBeenCalledWith(src)
    expect(document.querySelector('img')).toBeNull()
  } finally { fetch.mockRestore(); revoke.mockRestore() }
})

it('queues a live fill as a named variable and waits for actual runner success', async () => {
  let state = { ...recording, liveRequested: true, actionCount: 0, snapshot: { entries: [] as typeof recording.snapshot.entries } }
  let command: { commandId: string; sessionId: string; state: string; action: typeof recording.snapshot.entries[0]['action']; recordingConcurrencyToken: string; frameBase64: null } | null = null
  const get = transport.get.getMockImplementation()!
  transport.get.mockImplementation(async (path: string, options: unknown) => path.endsWith('/live') ? { data: command }
    : path.includes('/recordings/') ? { data: state } : get(path, options))
  transport.post.mockImplementation(async (path: string, body: { action: typeof recording.snapshot.entries[0]['action'] }) => {
    expect(path).toContain('/recordings/session/live/commands')
    command = { commandId: body.action.clientEventId, sessionId: 'session', state: 'Queued', action: body.action, recordingConcurrencyToken: 'record-token', frameBase64: null }
    return { data: command }
  })
  await render('/recipes/recipe/recording?recording=session')
  await expect.element(page.getByRole('heading', { name: 'Live Visual Recorder' })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Live browser action' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Fill field' })))
  await act(async () => new Promise(resolve => setTimeout(resolve, 400)))
  await act(async () => { await userEvent.fill(page.getByRole('textbox', { name: 'Live selector' }), '#name'); await userEvent.fill(page.getByRole('textbox', { name: 'Live value', exact: true }), 'accountName'); await userEvent.fill(page.getByRole('textbox', { name: 'Temporary non-secret form value' }), 'synthetic input') })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Execute and record action' })))
  await expect.element(page.getByText('Browser action: Queued')).toBeVisible()
  await expect.element(page.getByText('Recording · 0 recorded actions')).toBeVisible()
  const body = transport.post.mock.calls[0][1]
  expect(JSON.parse(body.action.inputsJson)).toEqual({ selector: '#name', value: { $ref: 'variables.accountName' } })
  expect(JSON.parse(body.variablesJson)).toEqual({ accountName: 'synthetic input' }); expect(body).not.toHaveProperty('runnerInstanceId')
  command = { ...command!, state: 'Succeeded', recordingConcurrencyToken: 'runner-token' }
  state = { ...state, actionCount: 1, concurrencyToken: 'runner-token', snapshot: { entries: [{ action: body.action, receipt: { nodeId: 'recorded-0001', eventFingerprint: 'recorded-fingerprint' } }] } }
  await act(async () => new Promise(resolve => setTimeout(resolve, 2200)))
  await expect.element(page.getByText('Browser action: Succeeded')).toBeVisible()
  await expect.element(page.getByText('Recording · 1 recorded actions')).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'Temporary non-secret form value' })).toHaveValue('')
})
it('rejects a foreign live-session response and prevents sending another browser action', async () => {
  const get = transport.get.getMockImplementation()!
  transport.get.mockImplementation(async (path: string, options: unknown) => path.endsWith('/live') ? { data: { sessionId: 'foreign', commandId: 'event', action: recording.snapshot.entries[0].action, state: 'Succeeded', recordingConcurrencyToken: 'token' } }
    : path.includes('/recordings/') ? { data: { ...recording, liveRequested: true } } : get(path, options))
  await render('/recipes/recipe/recording?recording=session')
  await expect.element(page.getByText('Live recorder status is unavailable. Refresh before sending another action.')).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'Execute and record action' })).toBeDisabled()
  expect(transport.post).not.toHaveBeenCalled()
})
it('clears an already displayed private preview when live authority reads fail', async () => {
  const canvas = document.createElement('canvas'); canvas.width = 2; canvas.height = 2
  const frame = canvas.toDataURL('image/png').split(',')[1]
  let revoked = false
  const get = transport.get.getMockImplementation()!
  transport.get.mockImplementation(async (path: string, options: unknown) => {
    if (path.endsWith('/live')) {
      if (revoked) throw new Error('synthetic authority loss')
      return { data: { sessionId: 'session', commandId: 'event', action: recording.snapshot.entries[0].action, state: 'Succeeded', recordingConcurrencyToken: 'record-token', frameBase64: frame } }
    }
    return path.includes('/recordings/') ? { data: { ...recording, liveRequested: true } } : get(path, options)
  })
  await render('/recipes/recipe/recording?recording=session')
  await expect.element(page.getByAltText('Masked live browser preview')).toBeVisible()
  revoked = true
  await act(async () => new Promise(resolve => setTimeout(resolve, 2200)))
  await expect.element(page.getByText('Live recorder status is unavailable. Refresh before sending another action.')).toBeVisible()
  await expect.element(page.getByAltText('Masked live browser preview')).not.toBeInTheDocument()
})