import { apiClient } from './client'
import type { ArtySecurityContext } from '../../auth/ArtySessionContext'
import { artyPermissions as P, hasAllPermissions } from '../../auth/permissions'
import type { ArtifactDefinitionDraft, ArtifactDefinitionRegistryState } from './artifactDefinitions'
import type { ArtimationPage } from './artimationWorkspace'
export type AutomationDraftItem = ArtifactDefinitionRegistryState & { draft: ArtifactDefinitionDraft | null }
export function canEditAutomation(context: ArtySecurityContext | null, permission: string = P.artimationAutomationEdit) {
  return Boolean(context && context.actorOrganizationId && hasAllPermissions(context.permissions, [permission, P.frameworkManage,
    ...(permission === P.artimationAutomationPublish ? [P.frameworkPublish] : [])]) &&
    ((context.accessPath === 'DirectMember' && context.actorOrganizationId === context.targetOrganizationId && !context.accessGrantId) ||
    (context.accessPath === 'ProviderDelegated' && context.actorOrganizationId !== context.targetOrganizationId)))
}
export function automationSource(context: ArtySecurityContext) { return context.accessPath === 'ProviderDelegated' ? 'Provider' : 'Customer' }
export function verifyAutomationDraft(item: AutomationDraftItem, context: ArtySecurityContext, id?: string) {
  if (item.sourceOrganizationId !== context.actorOrganizationId || item.sourceType !== automationSource(context) || (id && item.id !== id))
    throw new Error('Unexpected automation owner response.')
  return item
}
export function automationAuthoringPath(target: string, suffix = '') {
  return `/api/organizations/${encodeURIComponent(target)}/artimation/automations${suffix}`
}
export async function readAutomationDrafts(context: ArtySecurityContext, signal: AbortSignal, skip = 0, query = '') {
  const { data } = await apiClient.get<ArtimationPage<AutomationDraftItem>>(automationAuthoringPath(context.targetOrganizationId, '/drafts'),
    { signal, params: { skip, take: 25, query } })
  data.items.forEach(item => verifyAutomationDraft(item, context)); return data
}
export async function readAutomationDraft(context: ArtySecurityContext, id: string, signal: AbortSignal) {
  const { data } = await apiClient.get<AutomationDraftItem>(automationAuthoringPath(context.targetOrganizationId, `/${encodeURIComponent(id)}/draft`), { signal })
  return verifyAutomationDraft(data, context, id)
}
export async function writeAutomation<T>(target: string, suffix: string, body: unknown, signal: AbortSignal, put = false) {
  const path = automationAuthoringPath(target, suffix)
  return (await (put ? apiClient.put<T>(path, body, { signal }) : apiClient.post<T>(path, body, { signal }))).data
}
export function newAutomationDraft(): ArtifactDefinitionDraft {
  return { name: '', description: null, artifactType: '', requirementLevel: 'Required', collectionMethod: 'Artimation', collectionInstructions: null,
    expectedEvidenceMetadataJson: '{}', customFieldSchemaRegistryId: null, customFieldSchemaVersionNumber: null,
    artimationDefinitionId: null, artimationVersionId: null, effectiveFromUtc: null, effectiveToUtc: null, frameworkMappings: [], relationships: [], applicability: null }
}
