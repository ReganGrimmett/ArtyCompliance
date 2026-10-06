import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { downloadRecipeTestOutput, requireTestOutput, cancelRecipeTest, prepareRecipeTest, queueRecipeTest, queueArtifactRecipeTest, readRecipeTests, readTestConnections, readTestConnectionVersions, type RecipeTestRun } from './artimationRecipeTests'
afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals() })
const signal = new AbortController().signal
const run = { id: 'run', targetOrganizationId: 'target', recipeId: 'recipe', snapshotId: 'snapshot', concurrencyToken: 'run-token', mode: 'Run', nodeId: null } as RecipeTestRun
it('rejects foreign Connection and immutable version responses', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { connectionId: 'connection', items: [{ targetOrganizationId: 'foreign', connectionId: 'connection' }] } })
  await expect(readTestConnections('target', signal)).rejects.toThrow()
  await expect(readTestConnectionVersions('target', 'connection', signal)).rejects.toThrow()
})
it('does not display foreign Recipe test receipts', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: [{ ...run, recipeId: 'foreign' }] })
  await expect(readRecipeTests('target', 'recipe', signal)).rejects.toThrow()
})
it('checks the exact saved token, selected node and scope mode before displaying a plan', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { recipeId: 'recipe', draftConcurrencyToken: 'old-token', scope: { mode: 'Step', nodeId: 'node', nodeIds: ['node'] } } })
  await expect(prepareRecipeTest('target', 'recipe', 'new-token', 'Step', 'node', signal)).rejects.toThrow()
  expect(post.mock.calls[0][1]).toEqual({ expectedConcurrencyToken: 'new-token', mode: 'Step', nodeId: 'node' })
})
it('queues original request and exact Connection identity without frontend actor or outcome authority', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: run })
  const body = { requestId: 'original', expectedConcurrencyToken: 'draft-token', mode: 'Run' as const, nodeId: null, connectionId: 'connection', connectionVersionId: 'version', initialVariables: {}, timeoutSeconds: 120 }
  expect(await queueRecipeTest('target', 'recipe', body, signal)).toBe(run)
  expect(post).toHaveBeenCalledWith('/api/organizations/target/artimation/recipes/recipe/test-runs', body, { signal })
  expect(body).not.toHaveProperty('succeeded'); expect(body).not.toHaveProperty('actorOrganizationId')
})
it('rejects foreign queue receipts and cancellation identity changes', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { ...run, targetOrganizationId: 'other' } })
  await expect(queueRecipeTest('target', 'recipe', { requestId: 'original', expectedConcurrencyToken: 'draft', mode: 'Run', nodeId: null, connectionId: 'c', connectionVersionId: 'v', initialVariables: {}, timeoutSeconds: 120 }, signal)).rejects.toThrow()
  post.mockResolvedValue({ data: { ...run, snapshotId: 'other' } })
  await expect(cancelRecipeTest('target', 'recipe', run, signal)).rejects.toThrow()
})
it('uses only the original server run token to request cancellation', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: run })
  await cancelRecipeTest('target', 'recipe', run, signal)
  expect(post).toHaveBeenCalledWith('/api/organizations/target/artimation/recipes/recipe/test-runs/run/cancel', { expectedConcurrencyToken: 'run-token' }, { signal })
})
const output = { id: 'output', testRunId: 'run', targetOrganizationId: 'target', recipeId: 'recipe', invocationId: 'invocation',
  nodeId: 'capture', outputKey: 'file', fileName: 'test.png', contentType: 'image/png', bytes: 3,
  sha256: '039058c6f2c0cb492c533b0a4d14ef77cc0f78abccced5287d84a1a2011cfb81', capturedAtUtc: '2026-10-05', retainUntilUtc: '2099-01-01' }
it('verifies test-output ownership, file names and byte ceilings before requesting storage', () => {
  for (const change of [{ targetOrganizationId: 'foreign' }, { recipeId: 'foreign' }, { testRunId: 'foreign' },
    { fileName: '../file.png' }, { bytes: 104857601 }, { sha256: 'bad' }]) {
    expect(() => requireTestOutput({ ...output, ...change }, 'target', 'recipe', 'run')).toThrow()
  }
})
it('downloads exact test bytes with no identity headers or cookies and verifies hash before returning a blob', async () => {
  vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { downloadUri: 'https://objects.example.test/output', expiresAtUtc: '2099-01-01', requiredHeaders: { 'x-transfer': 'scoped' } } })
  const fetcher = vi.fn().mockResolvedValue(new Response(new Uint8Array([1,2,3])))
  vi.stubGlobal('fetch', fetcher)
  const blob = await downloadRecipeTestOutput('target', 'recipe', 'run', output, signal)
  expect(blob.size).toBe(3); expect(blob.type).toBe('image/png')
  expect(fetcher.mock.calls[0][1]).toMatchObject({ credentials: 'omit', redirect: 'error', cache: 'no-store' })
  expect(fetcher.mock.calls[0][1].headers.has('Authorization')).toBe(false)
})
it('rejects foreign test output in run read responses', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: [{ ...run, outputs: [{ ...output, targetOrganizationId: 'foreign' }] }] })
  await expect(readRecipeTests('target', 'recipe', signal)).rejects.toThrow()
})
it.each(['identity-header', 'expired', 'redirect-url', 'hash', 'oversized', 'truncated'])('rejects unsafe or corrupt test download: %s', async failure => {
  vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { downloadUri: failure === 'redirect-url' ? 'https://name:password@objects.example.test/output' : 'https://objects.example.test/output',
    expiresAtUtc: failure === 'expired' ? '2000-01-01' : '2099-01-01', requiredHeaders: failure === 'identity-header' ? { Authorization: 'forbidden' } : {} } })
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(new Uint8Array(failure === 'hash' ? [4,5,6] : failure === 'oversized' ? [1,2,3,4] : [1,2]))))
  await expect(downloadRecipeTestOutput('target', 'recipe', 'run', output, signal)).rejects.toThrow()
})
it('uses the Artifact one-click endpoint without Connection or version inputs and rejects foreign receipts', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: run })
  await queueArtifactRecipeTest('target', 'artifact', { requestId: 'original' }, signal, 'recipe')
  expect(post).toHaveBeenCalledWith('/api/organizations/target/artifacts/library/artifact/automation-ui/test-runs', { requestId: 'original' }, { signal })
  post.mockResolvedValue({ data: { ...run, targetOrganizationId: 'foreign' } })
  await expect(queueArtifactRecipeTest('target', 'artifact', { requestId: 'original' }, signal, 'recipe')).rejects.toThrow()
})
