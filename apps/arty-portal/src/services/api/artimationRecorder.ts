import { apiClient } from './client'
import { authoringPath } from './artimationAuthoring'
import type { AuthoringCapabilities, AuthoringAction } from '../../features/artimation/artimationGraphModel'
import { putAuthorizedRichTextImagePart, sha256Hex } from '../../features/artifacts/services/organizationArtifactRichTextImageUpload'
export type RecorderCapabilities = AuthoringCapabilities & { recordingActions: AuthoringAction[]; maximumRecordingActions: number; maximumReferenceImageBytes: number }
export type RecordingContext = { sessionId: string; actorOrganizationId: string; targetOrganizationId: string; recipeOwnerOrganizationId: string; recipeDefinitionId: string; draftConcurrencyToken: string; connectionId: string; connectionVersionId: string; serviceType: string; cloudEnvironment: string; allowedHosts: string[]; expiresAtUtc: string }
export type RecordedEntry = { action: { clientEventId: string; sequence: number; actionType: string; actionVersion: number; inputsJson: string }; receipt: { nodeId: string; eventFingerprint: string } }
export type RecordingState = { sessionId: string; state: string; concurrencyToken: string; actionCount: number; context: RecordingContext; snapshot: { entries: RecordedEntry[] }; compiledRecipeJson: string | null; liveRequested?: boolean }
export type ReferenceImage = { imageVersionId: string; state: string; concurrencyToken: string; expiresAtUtc: string; version: { imageVersionId: string; recordingSessionId: string; ownerOrganizationId: string; recipeDefinitionId: string; nodeId: string; width: number; height: number; bytes: number; sha256Hex: string; fingerprint: string } }
export function recipeAssetPath(target: string, recipe: string, suffix: string) { return `${authoringPath(target, 'recipes', recipe)}${suffix}` }
export function verifyRecording(state: RecordingState, target: string, recipe: string) {
  const context = state.context
  if (context.actorOrganizationId !== target || context.targetOrganizationId !== target || context.recipeOwnerOrganizationId !== target ||
    context.recipeDefinitionId !== recipe || context.sessionId !== state.sessionId) throw new Error('Unexpected recording context.')
  return state
}
export async function readRecording(target: string, recipe: string, session: string, signal: AbortSignal) {
  const { data } = await apiClient.get<RecordingState>(recipeAssetPath(target, recipe, `/recordings/${encodeURIComponent(session)}`), { signal })
  return verifyRecording(data, target, recipe)
}
export async function writeRecording(target: string, recipe: string, session: string | null, action: string, body: unknown, signal: AbortSignal) {
  const { data } = await apiClient.post<RecordingState>(recipeAssetPath(target, recipe, `/recordings${session ? `/${encodeURIComponent(session)}` : ''}${action ? `/${action}` : ''}`), body, { signal })
  return verifyRecording(data, target, recipe)
}
export function verifyReference(image: ReferenceImage, target: string, recipe: string) {
  if (image.version.ownerOrganizationId !== target || image.version.recipeDefinitionId !== recipe || image.imageVersionId !== image.version.imageVersionId || !Number.isInteger(image.version.bytes) || image.version.bytes < 1 || image.version.bytes > 4 * 1024 * 1024 || !/^[a-f0-9]{64}$/i.test(image.version.sha256Hex)) throw new Error('Unexpected reference owner.')
  return image
}
export async function readReferenceImages(target: string, recipe: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ReferenceImage[]>(recipeAssetPath(target, recipe, '/reference-images'), { signal, params: { skip, take: 50 } })
  data.forEach(image => verifyReference(image, target, recipe)); return data
}
export async function uploadReferenceImage(target: string, recipe: string, recording: RecordingState, node: string, png: Blob, maximumBytes: number, signal: AbortSignal,
  admitted: (image: ReferenceImage) => void) {
  if (png.type !== 'image/png' || png.size < 1 || png.size > maximumBytes) throw new Error('Bounded PNG required.')
  const { data: image } = await apiClient.post<ReferenceImage>(recipeAssetPath(target, recipe, `/recordings/${encodeURIComponent(recording.sessionId)}/reference-images/${encodeURIComponent(node)}`), png,
    { signal, params: { requestId: crypto.randomUUID(), expectedRecordingToken: recording.concurrencyToken }, headers: { 'Content-Type': 'image/png' } })
  verifyReference(image, target, recipe)
  if (image.version.recordingSessionId !== recording.sessionId || image.version.nodeId !== node || image.version.bytes !== png.size || image.version.sha256Hex !== await sha256Hex(png)) throw new Error('Unexpected reference admission.')
  if (signal.aborted) return
  admitted(image)
  const path = recipeAssetPath(target, recipe, `/reference-images/${encodeURIComponent(image.imageVersionId)}`)
  const { data: destination } = await apiClient.post<{ uploadUri: string; expiresAtUtc: string; requiredHeaders: Record<string, string> }>(`${path}/upload-part`, { expectedConcurrencyToken: image.concurrencyToken }, { signal })
  if (!Number.isFinite(Date.parse(destination.expiresAtUtc)) || Date.parse(destination.expiresAtUtc) <= Date.now()) throw new Error('Upload authorization expired.')
  const etag = await putAuthorizedRichTextImagePart(destination, png, signal)
  const { data: ready } = await apiClient.post<ReferenceImage>(`${path}/complete`, { expectedConcurrencyToken: image.concurrencyToken, providerETag: etag }, { signal })
  return verifyReference(ready, target, recipe)
}
export async function downloadReferenceImage(target: string, recipe: string, image: ReferenceImage, signal: AbortSignal) {
  verifyReference(image, target, recipe)
  const { data: destination } = await apiClient.post<{ downloadUri: string; expiresAtUtc: string; requiredHeaders: Record<string, string> }>(
    recipeAssetPath(target, recipe, `/reference-images/${encodeURIComponent(image.imageVersionId)}/download`), {}, { signal })
  const url = new URL(destination.downloadUri)
  if ((url.protocol !== 'https:' && !(url.protocol === 'http:' && ['localhost','127.0.0.1','[::1]'].includes(url.hostname))) || url.username || url.password || !Number.isFinite(Date.parse(destination.expiresAtUtc)) || Date.parse(destination.expiresAtUtc) <= Date.now()) throw new Error('Invalid storage authorization.')
  const headers = new Headers()
  for (const [name, value] of Object.entries(destination.requiredHeaders)) {
    if (['authorization','cookie','proxy-authorization'].includes(name.trim().toLowerCase())) throw new Error('Invalid storage header.')
    headers.set(name, value)
  }
  const response = await fetch(url, { signal, method: 'GET', headers, credentials: 'omit', redirect: 'error', cache: 'no-store' })
  if (!response.ok) throw new Error('Reference image download failed.')
  if (!response.body || image.version.bytes < 1 || image.version.bytes > 4 * 1024 * 1024) throw new Error('Invalid reference bounds.')
  const reader = response.body.getReader(); const chunks: BlobPart[] = []; let bytes = 0
  try {
    while (true) {
      const part = await reader.read(); if (part.done) break
      bytes += part.value.byteLength
      if (bytes > image.version.bytes || signal.aborted) { await reader.cancel(); throw new Error('Reference image exceeds its immutable bounds.') }
      chunks.push(new Uint8Array(part.value))
    }
  } finally { reader.releaseLock() }
  const blob = new Blob(chunks, { type: 'image/png' })
  if (blob.size !== image.version.bytes || await sha256Hex(blob) !== image.version.sha256Hex || signal.aborted) throw new Error('Reference image integrity check failed.')
  return new Blob([blob], { type: 'image/png' })
}

export type LiveRecordingCommand = { commandId: string; sessionId: string; state: 'Queued' | 'Executing' | 'Succeeded' | 'Failed'; action: RecordedEntry['action']; recordingConcurrencyToken: string; frameBase64: string | null }
function verifyLive(data: LiveRecordingCommand, session: string) {
  if (data.sessionId !== session || data.commandId !== data.action.clientEventId || !['Queued', 'Executing', 'Succeeded', 'Failed'].includes(data.state) || !data.recordingConcurrencyToken ||
    data.frameBase64 && (data.frameBase64.length > 6 * 1024 * 1024 || !data.frameBase64.startsWith('iVBORw0KGgo'))) throw new Error('Unexpected live recording response.')
  return data
}
export async function readLiveRecording(target: string, recipe: string, session: string, signal: AbortSignal) {
  const { data } = await apiClient.get<LiveRecordingCommand | null>(recipeAssetPath(target, recipe, `/recordings/${encodeURIComponent(session)}/live`), { signal })
  return data === null ? null : verifyLive(data, session)
}
export async function queueLiveRecording(target: string, recipe: string, session: string, body: { expectedConcurrencyToken: string; action: RecordedEntry['action']; variablesJson: string }, signal: AbortSignal) {
  const { data } = await apiClient.post<LiveRecordingCommand>(recipeAssetPath(target, recipe, `/recordings/${encodeURIComponent(session)}/live/commands`), body, { signal })
  const command = verifyLive(data, session)
  if (command.commandId !== body.action.clientEventId) throw new Error('Unexpected live command receipt.')
  return command
}
