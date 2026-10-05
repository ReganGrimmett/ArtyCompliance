import { apiClient } from './client'
export type InfrastructureIntent = { browser: boolean; powerShell: boolean; evidenceStorage: boolean }
export type InfrastructurePlan = { targetOrganizationId: string; profile: string; canDeploy: boolean; requirements: { name: string; state: 'READY' | 'BLOCKED' | 'ACTION REQUIRED'; detail: string }[] }
export type InfrastructureDeployment = { targetOrganizationId: string; deploymentId: string; state: 'Requested' | 'Validating' | 'Provisioning' | 'Initializing' | 'Active' | 'Failed' | 'Cancelled'; failureCode: string | null; updatedAtUtc: string }
const root = (target: string) => `/api/organizations/${encodeURIComponent(target)}/artimation/infrastructure`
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