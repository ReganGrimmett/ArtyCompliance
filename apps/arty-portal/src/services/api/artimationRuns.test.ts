import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { admitRun, cancelRun, continueRun, readExecutionAutomation, readRun, readRunEvidence, readRuns, type ArtimationRun } from './artimationRuns'
const run = { id: 'job', executionId: 'execution', targetOrganizationId: 'target', assessmentId: null, idempotencyKey: 'original-key', concurrencyToken: 'token', state: 'Failed' } as ArtimationRun
const body = { artifactDefinitionId: 'artifact', artifactDefinitionVersionId: 'av', connectionId: 'connection', connectionVersionId: 'cv', assessmentId: null, idempotencyKey: 'request-key', initialVariablesJson: '{}' }
afterEach(() => vi.restoreAllMocks())
it('rejects foreign Target run lists and mismatched detail identities', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { items: [{ ...run, targetOrganizationId: 'foreign' }], totalCount: 1 } })
  await expect(readRuns('target', new AbortController().signal)).rejects.toThrow('identity')
  get.mockResolvedValue({ data: { ...run, id: 'other' } })
  await expect(readRun('target', 'job', new AbortController().signal)).rejects.toThrow('identity')
})
it('requires the exact request key and Assessment in an admission receipt', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { admissionId: 'receipt', job: { ...run, idempotencyKey: 'other-key' } } })
  await expect(admitRun('target', body, new AbortController().signal)).rejects.toThrow('receipt')
  post.mockResolvedValue({ data: { admissionId: 'receipt', job: { ...run, idempotencyKey: body.idempotencyKey, assessmentId: 'foreign-assessment' } } })
  await expect(admitRun('target', body, new AbortController().signal)).rejects.toThrow('receipt')
})
it('uses explicit immutable source and Connection selectors without caller Actor/Target authority', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { admissionId: 'receipt', job: { ...run, idempotencyKey: body.idempotencyKey } } })
  const signal = new AbortController().signal
  await admitRun('target', body, signal)
  expect(post).toHaveBeenCalledWith('/api/organizations/target/artimation/jobs/manual', body, { signal })
  expect(body).not.toHaveProperty('actorOrganizationId'); expect(body).not.toHaveProperty('targetOrganizationId')
})
it('rejects a continuation that reuses the original execution identity', async () => {
  vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { admissionId: 'receipt', job: { ...run, id: 'new-job', idempotencyKey: 'key' } } })
  await expect(continueRun('target', run, 'rerun', { expectedConcurrencyToken: 'token', idempotencyKey: 'key' }, new AbortController().signal)).rejects.toThrow('continuation')
})
it('cancels against only the saved concurrency token and rejects a foreign receipt', async () => {
  const signal = new AbortController().signal
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { ...run, targetOrganizationId: 'foreign' } })
  await expect(cancelRun('target', 'job', 'token', signal)).rejects.toThrow('identity')
  expect(post).toHaveBeenCalledWith('/api/organizations/target/artimation/jobs/job/cancel', { expectedConcurrencyToken: 'token' }, { signal })
})
it('rejects mismatched evidence Job and automation versions', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { targetOrganizationId: 'target', jobId: 'foreign', materializationId: 'receipt', outputs: [] } })
  await expect(readRunEvidence('target', 'job', new AbortController().signal)).rejects.toThrow('identity')
  get.mockResolvedValue({ data: { artifactDefinitionId: 'artifact', artifactDefinitionVersionId: 'foreign', recipeVersionId: 'recipe', artifactFingerprint: 'seal' } })
  await expect(readExecutionAutomation('target', 'artifact', 'av', new AbortController().signal)).rejects.toThrow('version')
})
it('reads absence as no recorded materialization and validates Organization Artifact evidence scope', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: null })
  const signal = new AbortController().signal
  await expect(readRunEvidence('target', 'job', signal)).resolves.toBeNull()
  const data = { targetOrganizationId: 'target', jobId: 'job', assessmentId: null, originArtifactId: 'artifact', materializationId: 'receipt', state: 'Quarantined',
    outputCount: 1, completedOutputCount: 1, outputs: [{ outputId: 'output', artifactId: 'artifact', artifactVersionId: 'version', isPrimary: true }] }
  get.mockResolvedValue({ data })
  await expect(readRunEvidence('target', 'job', signal, { assessmentId: null, originArtifactId: 'artifact' })).resolves.toEqual(data)
  await expect(readRunEvidence('target', 'job', signal, { assessmentId: null, originArtifactId: 'foreign' })).rejects.toThrow('scope')
  get.mockResolvedValue({ data: { ...data, outputs: [{ ...data.outputs[0], artifactId: 'foreign' }] } })
  await expect(readRunEvidence('target', 'job', signal)).rejects.toThrow('identity')
  get.mockResolvedValue({ data: { ...data, outputCount: 2 } })
  await expect(readRunEvidence('target', 'job', signal)).rejects.toThrow('identity')
})