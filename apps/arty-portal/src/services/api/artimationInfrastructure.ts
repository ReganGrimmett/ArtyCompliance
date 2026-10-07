import { apiClient } from './client'
export type InfrastructureIntent = { browser: boolean; powerShell: boolean; evidenceStorage: boolean }
export type InfrastructurePlan = { targetOrganizationId: string; profile: string; canDeploy: boolean; requirements: { name: string; state: 'READY' | 'BLOCKED' | 'ACTION REQUIRED'; detail: string }[] }
export type InfrastructureDeployment = { targetOrganizationId: string; deploymentId: string; state: 'Requested' | 'Validating' | 'Provisioning' | 'Initializing' | 'Active' | 'Failed' | 'Cancelled'; failureCode: string | null; updatedAtUtc: string; requiresConfigurationVerification?: boolean }
const root = (target: string) => `/api/organizations/${encodeURIComponent(target)}/artimation/infrastructure`
export type InfrastructureIdentity = { kind: 'CollectorConnection' | 'RunnerWorkload'; name: string; directoryTenantId: string; applicationId: string | null; servicePrincipalObjectId: string; status: string }
export type InfrastructureIdentityInventory = { targetOrganizationId: string; hasCollision: boolean; summary: string; items: InfrastructureIdentity[] }
export async function readInfrastructureIdentityInventory(target: string, signal: AbortSignal) {
  const { data } = await apiClient.get<InfrastructureIdentityInventory>(`${root(target)}/identity-inventory`, { signal })
  if (data.targetOrganizationId !== target || typeof data.hasCollision !== 'boolean' || !data.summary || !Array.isArray(data.items) || data.items.some(item => !['CollectorConnection', 'RunnerWorkload'].includes(item.kind) || !item.name || !item.directoryTenantId || !item.servicePrincipalObjectId || !item.status)) throw new Error('Unexpected infrastructure identity scope.')
  return data
}
function verifyDeployment(data: InfrastructureDeployment, target: string) {
  if (data.targetOrganizationId !== target || !data.deploymentId || !['Requested', 'Validating', 'Provisioning', 'Initializing', 'Active', 'Failed', 'Cancelled'].includes(data.state)) throw new Error('Unexpected infrastructure deployment scope.')
  return data
}
export async function planInfrastructure(target: string, intent: InfrastructureIntent, signal: AbortSignal) {
  const { data } = await apiClient.post<InfrastructurePlan>(`${root(target)}/plan`, intent, { signal })
  if (data.targetOrganizationId !== target || !data.profile || typeof data.canDeploy !== 'boolean' || !Array.isArray(data.requirements) || data.requirements.some(item => !item.name || !item.detail || !['READY', 'BLOCKED', 'ACTION REQUIRED'].includes(item.state))) throw new Error('Unexpected infrastructure readiness scope.')
  return data
}
export async function deployInfrastructure(target: string, intent: InfrastructureIntent, signal: AbortSignal) {
  const { data } = await apiClient.post<InfrastructureDeployment>(`${root(target)}/deployments`, intent, { signal, timeout: 300000 })
  return verifyDeployment(data, target)
}
export async function latestInfrastructure(target: string, signal: AbortSignal) {
  const { data, status } = await apiClient.get<InfrastructureDeployment>(`${root(target)}/deployments/latest`, { signal })
  return status === 204 ? null : verifyDeployment(data, target)
}
export async function testInfrastructure(target: string, id: string, signal: AbortSignal) {
  const { data } = await apiClient.post<InfrastructureDeployment>(`${root(target)}/deployments/${encodeURIComponent(id)}/test`, {}, { signal, timeout: 60000 })
  const result = verifyDeployment(data, target)
  if (result.deploymentId !== id) throw new Error('Unexpected infrastructure test receipt.')
  return result
}
export type RunnerReleasePlan = { targetOrganizationId: string; deploymentId: string; runnerType: 'Web' | 'Windows'; runnerCount: number; currentVersion: string; releaseVersion: string; canUpdate: boolean; reviewFingerprint: string; requirements: InfrastructurePlan['requirements'] }
export async function planRunnerRelease(target: string, id: string, type: RunnerReleasePlan['runnerType'], signal: AbortSignal) {
  const { data } = await apiClient.post<RunnerReleasePlan>(`${root(target)}/deployments/${encodeURIComponent(id)}/runner-release/plan`, { runnerType: type }, { signal })
  if (data.targetOrganizationId !== target || data.deploymentId !== id || data.runnerType !== type || !Number.isSafeInteger(data.runnerCount) || data.runnerCount < 1 || data.runnerCount > 10 || typeof data.canUpdate !== 'boolean' || !/^[a-f0-9]{64}$/.test(data.reviewFingerprint) || !data.currentVersion || !data.releaseVersion || !Array.isArray(data.requirements) || data.requirements.some(item => !item.name || !item.detail || !['READY', 'BLOCKED', 'ACTION REQUIRED'].includes(item.state))) throw new Error('Unexpected runner release scope.')
  return data
}
export async function updateRunnerRelease(target: string, plan: RunnerReleasePlan, signal: AbortSignal) {
  if (plan.targetOrganizationId !== target || !plan.canUpdate) throw new Error('Runner release review is unavailable.')
  const { data } = await apiClient.post<InfrastructureDeployment>(`${root(target)}/deployments/${encodeURIComponent(plan.deploymentId)}/runner-release`, { runnerType: plan.runnerType, reviewFingerprint: plan.reviewFingerprint }, { signal, timeout: 60000 })
  const result = verifyDeployment(data, target)
  if (result.deploymentId !== plan.deploymentId) throw new Error('Unexpected runner release receipt.')
  return result
}
