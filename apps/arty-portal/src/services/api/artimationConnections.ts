import { apiClient } from './client'
import type { ArtimationPage } from './artimationWorkspace'
import type { TestConnectionVersion } from './artimationRecipeTests'
export type Connection = { id: string; targetOrganizationId: string; key: string; serviceType: string; status: string; currentPublishedVersionNumber: number | null; concurrencyToken: string }
export type ConnectionVersion = TestConnectionVersion & { authenticationMode: string; approvedHosts: string[]; approvedScopes: string[]; approvedFileRoots: string[]; approvedRegistryRoots: string[] }
export type ConnectionSource = { sourceId: string; sourceVersionId: string; sourceVersionNumber: number; applicationName: string; directoryTenantId: string; cloudEnvironment: string }
export type ConnectionCapabilities = { targetOrganizationId: string; cloudEnvironments: string[]; publicAuthenticationMode: string; statuses: string[]; microsoftBrowserProfileAvailable?: boolean }
export type PublicConfiguration = { cloudEnvironment: string; authenticationMode: string; approvedHosts: string[]; approvedScopes: string[]; approvedFileRoots: string[]; approvedRegistryRoots: string[]; metadataJson: string }
export type ConnectionValidation = { connectionId: string; fingerprint: string; configurationValid: boolean; connectivityStatus: string; sourceId?: string; sourceVersionId?: string }
const path = (target: string, suffix = '') => `/api/organizations/${encodeURIComponent(target)}/artimation/connections${suffix}`
const itemPath = (id: string, suffix = '') => `/${encodeURIComponent(id)}${suffix}`
function scoped<T extends { targetOrganizationId: string }>(value: T, target: string) { if (!value || value.targetOrganizationId !== target) throw new Error('Unexpected Connection owner.'); return value }
function page<T>(value: ArtimationPage<T>) { if (!value || !Array.isArray(value.items) || !Number.isInteger(value.totalCount) || value.totalCount < 0) throw new Error('Unexpected Connection page.'); return value }
export async function readConnections(target: string, signal: AbortSignal, skip = 0, query = '', status = '') {
  const { data } = await apiClient.get<ArtimationPage<Connection>>(path(target), { signal, params: { skip, take: 25, query, status: status || undefined } })
  page(data); data.items.forEach(item => scoped(item, target)); return data
}
export async function readConnection(target: string, id: string, signal: AbortSignal) {
  const { data } = await apiClient.get<Connection>(path(target, itemPath(id)), { signal }); scoped(data, target)
  if (data.id !== id || !data.concurrencyToken) throw new Error('Unexpected Connection identity.'); return data
}
export async function readConnectionCapabilities(target: string, signal: AbortSignal) {
  const { data } = await apiClient.get<ConnectionCapabilities>(path(target, '/capabilities'), { signal }); scoped(data, target)
  if (!Array.isArray(data.cloudEnvironments) || !Array.isArray(data.statuses) || !data.publicAuthenticationMode) throw new Error('Unexpected Connection capabilities.'); return data
}
export async function readConnectionVersions(target: string, id: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ArtimationPage<ConnectionVersion> & { connectionId: string }>(path(target, itemPath(id, '/versions')), { signal, params: { skip, take: 25 } })
  page(data); if (data.connectionId !== id) throw new Error('Unexpected Connection history.'); data.items.forEach(item => { scoped(item, target); if (item.connectionId !== id) throw new Error('Unexpected Connection version.'); }); return data
}
export async function readConnectionSources(target: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ArtimationPage<ConnectionSource>>(path(target, '/sources'), { signal, params: { skip, take: 25 } }); return page(data)
}
export async function createConnection(target: string, body: { key: string; serviceType: string }, signal: AbortSignal) {
  const { data } = await apiClient.post<Connection>(path(target), body, { signal }); return scoped(data, target)
}
export async function changeConnectionStatus(target: string, id: string, operation: 'activate' | 'disable' | 'retire', token: string, signal: AbortSignal) {
  const { data } = await apiClient.post<Connection>(path(target, itemPath(id, `/${operation}`)), { expectedConcurrencyToken: token }, { signal }); scoped(data, target)
  if (data.id !== id) throw new Error('Unexpected Connection status receipt.'); return data
}
export async function validateConnection(target: string, id: string, configuration: PublicConfiguration | { sourceId: string; sourceVersionId: string }, signal: AbortSignal) {
  const source = 'sourceId' in configuration
  const { data } = await apiClient.post<ConnectionValidation>(path(target, itemPath(id, source ? '/validate-source' : '/validate')), configuration, { signal })
  if (data.connectionId !== id || !data.fingerprint || source && (data.sourceId !== configuration.sourceId || data.sourceVersionId !== configuration.sourceVersionId)) throw new Error('Unexpected Connection validation receipt.'); return data
}
export async function publishConnection(target: string, id: string, token: string, configuration: PublicConfiguration | { sourceId: string; sourceVersionId: string }, signal: AbortSignal) {
  const source = 'sourceId' in configuration
  const body = source ? { expectedConcurrencyToken: token, ...configuration } : { expectedConcurrencyToken: token, draft: configuration }
  const { data } = await apiClient.post<ConnectionVersion>(path(target, itemPath(id, source ? '/versions/from-source' : '/versions')), body, { signal }); scoped(data, target)
  if (data.connectionId !== id || !data.connectionVersionId || !data.fingerprint) throw new Error('Unexpected Connection publication receipt.'); return data
}
export async function validateMicrosoftBrowserConnection(target: string, id: string, signal: AbortSignal) {
  const { data } = await apiClient.post<ConnectionValidation & { targetOrganizationId: string }>(path(target,itemPath(id,'/validate-microsoft-browser')),{}, {signal})
  scoped(data,target)
  if(data.connectionId!==id || !data.fingerprint || typeof data.configurationValid!=='boolean')throw new Error('Unexpected Microsoft browser validation receipt.')
  return data
}
export async function publishMicrosoftBrowserConnection(target: string,id: string,token: string,fingerprint: string,signal: AbortSignal) {
  const { data } = await apiClient.post<ConnectionVersion>(path(target,itemPath(id,'/versions/microsoft-browser')),
    {expectedConcurrencyToken:token,validatedConfigurationFingerprint:fingerprint},{signal})
  scoped(data,target)
  if(data.connectionId!==id || !data.connectionVersionId || !data.fingerprint || data.authenticationMode!=='Interactive')throw new Error('Unexpected Microsoft browser publication receipt.')
  return data
}