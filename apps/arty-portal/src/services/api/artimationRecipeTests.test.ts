import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { cancelRecipeTest, prepareRecipeTest, queueRecipeTest, readRecipeTests, readTestConnections, readTestConnectionVersions, type RecipeTestRun } from './artimationRecipeTests'
afterEach(() => vi.restoreAllMocks())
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