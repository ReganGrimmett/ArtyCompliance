import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { downloadReferenceImage, readRecording, readReferenceImages, uploadReferenceImage, type ReferenceImage } from './artimationRecorder'
const image: ReferenceImage = { imageVersionId: 'image', state: 'Uploading', concurrencyToken: 'image-token', expiresAtUtc: '2099-01-01',
  version: { imageVersionId: 'image', recordingSessionId: 'session', ownerOrganizationId: 'owner', recipeDefinitionId: 'recipe', nodeId: 'recorded-0001', width: 1, height: 1, bytes: 1,
    sha256Hex: '2d711642b726b04401627ca9fbac32f5c8530fb1903cc4db02258717921a4881', fingerprint: 'fingerprint' } }
const recording = { sessionId: 'session', concurrencyToken: 'record-token' } as Parameters<typeof uploadReferenceImage>[2]
afterEach(() => vi.restoreAllMocks())
it('rejects foreign recording context and image metadata', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValueOnce({ data: { sessionId: 'session', context: { actorOrganizationId: 'foreign', targetOrganizationId: 'owner', recipeOwnerOrganizationId: 'owner', recipeDefinitionId: 'recipe', sessionId: 'session' } } })
    .mockResolvedValueOnce({ data: [{ ...image, version: { ...image.version, ownerOrganizationId: 'foreign' } }] })
  await expect(readRecording('owner', 'recipe', 'session', new AbortController().signal)).rejects.toThrow()
  await expect(readReferenceImages('owner', 'recipe', new AbortController().signal)).rejects.toThrow()
  expect(get).toHaveBeenCalledTimes(2)
})
it('uploads PNG through a provider authorization with no application credentials and completes using its real ETag', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValueOnce({ data: image }).mockResolvedValueOnce({ data: { uploadUri: 'https://storage.example.test/upload', expiresAtUtc: '2099-01-01', requiredHeaders: { 'Content-Type': 'image/png' } } }).mockResolvedValueOnce({ data: { ...image, state: 'Ready' } })
  const fetch = vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response('', { status: 200, headers: { ETag: 'actual-provider-etag' } }))
  const admitted = vi.fn(); const signal = new AbortController().signal
  await uploadReferenceImage('owner', 'recipe', recording, 'recorded-0001', new Blob(['x'], { type: 'image/png' }), 10, signal, admitted)
  expect(admitted).toHaveBeenCalledWith(image)
  expect(fetch.mock.calls[0][1]).toMatchObject({ credentials: 'omit', redirect: 'error', signal })
  expect(new Headers(fetch.mock.calls[0][1]?.headers).has('Authorization')).toBe(false)
  expect(post.mock.calls[2][1]).toEqual({ expectedConcurrencyToken: 'image-token', providerETag: 'actual-provider-etag' })
})
it('rejects oversized and non-PNG inputs before creating storage admissions', async () => {
  const post = vi.spyOn(apiClient, 'post'); const signal = new AbortController().signal
  await expect(uploadReferenceImage('owner', 'recipe', recording, 'node', new Blob(['xx'], { type: 'image/png' }), 1, signal, vi.fn())).rejects.toThrow()
  await expect(uploadReferenceImage('owner', 'recipe', recording, 'node', new Blob(['x'], { type: 'text/plain' }), 10, signal, vi.fn())).rejects.toThrow()
  expect(post).not.toHaveBeenCalled()
})
it('verifies preview bytes and rejects substitution or oversized storage responses', async () => {
  vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { downloadUri: 'https://storage.example.test/image', expiresAtUtc: '2099-01-01', requiredHeaders: {} } })
  const fetch = vi.spyOn(globalThis, 'fetch').mockResolvedValueOnce(new Response('x')).mockResolvedValueOnce(new Response('y')).mockResolvedValueOnce(new Response('xx'))
  const signal = new AbortController().signal
  expect((await downloadReferenceImage('owner', 'recipe', image, signal)).type).toBe('image/png')
  await expect(downloadReferenceImage('owner', 'recipe', image, signal)).rejects.toThrow('integrity')
  await expect(downloadReferenceImage('owner', 'recipe', image, signal)).rejects.toThrow('bounds')
  expect(fetch.mock.calls[0][1]).toMatchObject({ credentials: 'omit', cache: 'no-store', redirect: 'error' })
})
it('rejects expired storage authorization and prohibited identity headers before external I/O', async () => {
  vi.spyOn(apiClient, 'post').mockResolvedValueOnce({ data: { downloadUri: 'https://storage.example.test/image', expiresAtUtc: '2000-01-01', requiredHeaders: {} } })
    .mockResolvedValueOnce({ data: { downloadUri: 'https://storage.example.test/image', expiresAtUtc: '2099-01-01', requiredHeaders: { Authorization: 'forbidden' } } })
  const fetch = vi.spyOn(globalThis, 'fetch'); const signal = new AbortController().signal
  await expect(downloadReferenceImage('owner', 'recipe', image, signal)).rejects.toThrow()
  await expect(downloadReferenceImage('owner', 'recipe', image, signal)).rejects.toThrow()
  expect(fetch).not.toHaveBeenCalled()
})
it('rejects malformed immutable byte bounds and authorization dates before storage I/O', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { downloadUri: 'https://storage.example.test/image', expiresAtUtc: 'invalid', requiredHeaders: {} } })
  const fetch = vi.spyOn(globalThis, 'fetch'); const signal = new AbortController().signal
  await expect(downloadReferenceImage('owner', 'recipe', { ...image, version: { ...image.version, bytes: NaN } }, signal)).rejects.toThrow()
  expect(post).not.toHaveBeenCalled()
  await expect(downloadReferenceImage('owner', 'recipe', image, signal)).rejects.toThrow()
  expect(fetch).not.toHaveBeenCalled()
})
