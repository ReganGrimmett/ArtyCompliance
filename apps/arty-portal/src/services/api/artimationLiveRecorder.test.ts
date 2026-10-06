import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { queueLiveRecording, readLiveRecording } from './artimationRecorder'
afterEach(() => vi.restoreAllMocks())
const signal = new AbortController().signal
const body = { expectedConcurrencyToken: 'recording-token', action: { clientEventId: 'event', sequence: 1, actionType: 'browser.navigate', actionVersion: 2, inputsJson: '{"destination":"Microsoft Entra"}' }, variablesJson: '{}' }
const receipt = { commandId: 'event', sessionId: 'session', state: 'Queued', action: body.action, recordingConcurrencyToken: 'recording-token', frameBase64: null }
it('queues exact original command identity without frontend runner or success authority', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: receipt })
  expect(await queueLiveRecording('owner', 'recipe', 'session', body, signal)).toBe(receipt)
  expect(post).toHaveBeenCalledWith('/api/organizations/owner/artimation/recipes/recipe/recordings/session/live/commands', body, { signal })
  expect(body).not.toHaveProperty('runnerInstanceId'); expect(body).not.toHaveProperty('succeeded')
})
it('rejects foreign recording or command receipts and malformed frame previews', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { ...receipt, sessionId: 'foreign' } })
  await expect(readLiveRecording('owner', 'recipe', 'session', signal)).rejects.toThrow()
  get.mockResolvedValue({ data: { ...receipt, frameBase64: 'not-a-PNG' } })
  await expect(readLiveRecording('owner', 'recipe', 'session', signal)).rejects.toThrow()
  vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { ...receipt, commandId: 'other', action: { ...body.action, clientEventId: 'other' } } })
  await expect(queueLiveRecording('owner', 'recipe', 'session', body, signal)).rejects.toThrow()
})
it('keeps absent server work absent rather than fabricating a recording receipt', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: null })
  expect(await readLiveRecording('owner', 'recipe', 'session', signal)).toBeNull()
})
