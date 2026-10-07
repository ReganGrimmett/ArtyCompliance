import { apiClient } from './client'
import type { ArtimationPage } from './artimationWorkspace'
export type WorkspaceRunner = { runnerInstanceId: string; runnerType: string; scopeType: string; isEnabled: boolean; workloadEnrolled: boolean; applicationVersion: string; protocolVersion: number; maxConcurrentJobs: number; lastHeartbeatAtUtc: string; concurrencyToken: string }
export type OperationalSettings = { targetOrganizationId: string; protocolVersion: number; scheduleSweepIntervalSeconds: number; scheduleCandidateTimeoutSeconds: number; hasConfiguredApplicabilityPolicy: boolean; requireTechnologyAssociations: boolean | null; requireServiceAgreementAssociations: boolean | null; applicabilityConcurrencyToken: string | null; actions: { actionType: string; version: number; label: string; category: string; requiredPermission: string | null; supportedRunnerTypes: string[]; riskClassification: string; enabledForPublication: boolean; availabilityReason: string | null }[] }
export type EvidenceGovernanceSettings = { requireArtifactQaApproval: boolean; holdArtimationEvidenceForSecurityClearance: boolean; defaultRetentionDays: number | null; isPersisted: boolean; concurrencyToken: string | null; updatedAtUtc: string | null }
export type UpdateEvidenceGovernanceSettings = { requireArtifactQaApproval: boolean; holdArtimationEvidenceForSecurityClearance: boolean; defaultRetentionDays: number | null; expectedConcurrencyToken: string | null }
export async function readWorkspaceRunners(target: string, signal: AbortSignal, skip = 0, runnerType = '', enabled?: boolean) {
  const { data } = await apiClient.get<ArtimationPage<WorkspaceRunner>>(`/api/organizations/${encodeURIComponent(target)}/artimation/runners`, { signal, params: { skip, take: 25, runnerType: runnerType || undefined, enabled } })
  if (!Array.isArray(data.items) || data.items.some(item => !item.runnerInstanceId || !item.concurrencyToken || !['Organization', 'Provider'].includes(item.scopeType))) throw new Error('Unexpected Runner inventory.')
  return data
}
export async function readOperationalSettings(target: string, signal: AbortSignal) {
  const { data } = await apiClient.get<OperationalSettings>(`/api/organizations/${encodeURIComponent(target)}/artimation/settings`, { signal })
  if (data.targetOrganizationId !== target || !Array.isArray(data.actions)) throw new Error('Unexpected operational Settings scope.')
  return data
}
export type WorkspaceAudit = { id: string; kind: string; eventType: string; objectId: string | null; versionId: string | null; assessmentId: string | null; userId: string | null; actorOrganizationId: string | null; occurredAtUtc: string }
export async function readEvidenceGovernanceSettings(target: string, signal: AbortSignal) {
  const { data } = await apiClient.get<EvidenceGovernanceSettings>(`/api/organizations/${encodeURIComponent(target)}/evidence-governance/settings`, { signal })
  if (typeof data.requireArtifactQaApproval !== 'boolean' || typeof data.holdArtimationEvidenceForSecurityClearance !== 'boolean' || typeof data.isPersisted !== 'boolean') throw new Error('Unexpected evidence governance Settings.')
  return data
}
export async function updateEvidenceGovernanceSettings(target: string, request: UpdateEvidenceGovernanceSettings) {
  const { data } = await apiClient.put<EvidenceGovernanceSettings>(`/api/organizations/${encodeURIComponent(target)}/evidence-governance/settings`, request)
  if (typeof data.requireArtifactQaApproval !== 'boolean' || typeof data.holdArtimationEvidenceForSecurityClearance !== 'boolean' || !data.isPersisted || !data.concurrencyToken) throw new Error('Unexpected evidence governance Settings update.')
  return data
}
export async function readWorkspaceAudit(target: string, signal: AbortSignal, skip = 0, kind = '') {
  const { data } = await apiClient.get<ArtimationPage<WorkspaceAudit>>(`/api/organizations/${encodeURIComponent(target)}/artimation/audit`,
    { signal, params: { skip, take: 25, kind: kind || undefined } })
  if (!Array.isArray(data.items) || !Number.isInteger(data.totalCount) || data.items.some(item => !item.id || !item.eventType)) throw new Error('Unexpected Audit inventory.')
  return data
}
