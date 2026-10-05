import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { authoringWrite, readRecipeDetail, readScriptDetail } from './artimationAuthoring'
afterEach(() => vi.restoreAllMocks())
it('rejects foreign owner Recipe data', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { recipe: { state: { ownerOrganizationId: 'foreign', id: 'recipe' } } } })
  await expect(readRecipeDetail('target', 'recipe', new AbortController().signal)).rejects.toThrow('Unexpected Recipe owner')
})
it('does not fetch protected Script content after foreign owner metadata', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { ownerOrganizationId: 'other', id: 'script', hasDraft: true } })
  await expect(readScriptDetail('target', 'script', new AbortController().signal)).rejects.toThrow()
  expect(get).toHaveBeenCalledTimes(1)
})
it('retains server concurrency and exact action routing without adding frontend authority', async () => {
  const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: { concurrencyToken: 'next' } })
  const signal = new AbortController().signal
  const body = { expectedConcurrencyToken: 'previous', draft: { name: 'Draft' } }
  await authoringWrite('target', 'recipes', 'recipe', 'draft', body, signal, 'put')
  expect(put).toHaveBeenCalledWith('/api/organizations/target/artimation/recipes/recipe/draft', body, { signal })
})
