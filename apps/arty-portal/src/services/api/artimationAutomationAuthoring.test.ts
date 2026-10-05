import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { artyPermissions as P } from '../../auth/permissions'
import type { ArtySecurityContext } from '../../auth/ArtySessionContext'
import { canEditAutomation, readAutomationDraft, readAutomationDrafts, writeAutomation } from './artimationAutomationAuthoring'
const context = { targetOrganizationId: 'target', actorOrganizationId: 'target', accessPath: 'DirectMember', accessGrantId: null,
  permissions: [P.artimationAutomationEdit, P.frameworkManage] } as ArtySecurityContext
afterEach(() => vi.restoreAllMocks())
it('gates direct and delegated draft edits independently from publication', () => {
  expect(canEditAutomation(context)).toBe(true)
  expect(canEditAutomation(context, P.artimationAutomationPublish)).toBe(false)
  expect(canEditAutomation({ ...context, actorOrganizationId: 'provider', accessPath: 'ProviderDelegated', accessGrantId: 'grant' })).toBe(true)
  expect(canEditAutomation({ ...context, accessPath: 'ExternalGrant', accessGrantId: 'grant' })).toBe(false)
  expect(canEditAutomation({ ...context, permissions: [P.artimationAutomationEdit] })).toBe(false)
})
it('rejects source ownership mismatches before exposing private drafts', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { id: 'draft', sourceType: 'Provider', sourceOrganizationId: 'foreign' } })
  await expect(readAutomationDraft(context, 'draft', new AbortController().signal)).rejects.toThrow('Unexpected automation owner')
})
it('rejects a foreign source item in an inventory page', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { items: [{ id: 'draft', sourceType: 'Customer', sourceOrganizationId: 'foreign' }] } })
  await expect(readAutomationDrafts(context, new AbortController().signal)).rejects.toThrow()
})
it('passes exact server token and signal without browser-supplied authority', async () => {
  const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: { id: 'draft' } }); const signal = new AbortController().signal
  const body = { expectedConcurrencyToken: 'server-token', draft: { name: 'Draft' } }
  await writeAutomation('target', '/draft/draft', body, signal, true)
  expect(put).toHaveBeenCalledWith('/api/organizations/target/artimation/automations/draft/draft', body, { signal })
})
