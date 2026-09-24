import { describe, expect, it } from 'vitest'
import {
  complianceServiceAccountSubtypes,
  complianceServiceAccountSubtypeLabel,
  isComplianceServiceAccountSubtype,
} from './complianceOperationsInventoryGovernanceModel'
import { retainComplianceInventoryDetail } from './complianceOperationsInventoryDetailSessionModel'
import actionsSource from '../components/workspace/ComplianceOperationsInventoryGovernanceActions.tsx?raw'
import pageSource from '../components/workspace/ComplianceOperationsInventoryDetailWorkspacePage.tsx?raw'
import apiSource from '../../../services/api/complianceOperationsInventoryGovernance.ts?raw'

const resource = 'organization-a|session-a|service-accounts|profile-a'
const firstRequest = `${resource}|0|0`
const nextRequest = `${resource}|0|1`
const firstDetail = { concurrencyToken: 'original-token' }
const state = { key: firstRequest, resourceKey: resource, value: firstDetail }

describe('Service Account subtype and editor session boundary', () => {
  it('uses the six canonical backend subtype keys', () => {
    expect(complianceServiceAccountSubtypes).toEqual([
      'BreakGlass', 'Automation', 'Application',
      'Integration', 'SharedTechnical', 'Other',
    ])
    for (const key of complianceServiceAccountSubtypes) {
      expect(isComplianceServiceAccountSubtype(key)).toBe(true)
    }
  })

  it('keeps friendly labels separate from submitted subtype keys', () => {
    expect(complianceServiceAccountSubtypes.map(complianceServiceAccountSubtypeLabel)).toEqual([
      'Break-Glass Account', 'Automation Account', 'Application Account',
      'Integration Account', 'Shared Technical Account', 'Other',
    ])
  })

  it('rejects display labels, unsupported values, and the persistence-only sentinel', () => {
    for (const value of [
      'Automation Account', 'Break-Glass Account', 'Shared Technical Account',
      'LegacyUnspecified', 'Unknown', '', null, undefined, 42,
    ]) {
      expect(isComplianceServiceAccountSubtype(value)).toBe(false)
    }
  })

  it('has no detail before the first authorized response', () => {
    expect(retainComplianceInventoryDetail(null, resource, firstRequest, null)).toBeNull()
    expect(retainComplianceInventoryDetail(state, null, null, null)).toBeNull()
  })

  it('returns a completed response for the current resource', () => {
    expect(retainComplianceInventoryDetail(state, resource, firstRequest, firstRequest))
      .toBe(firstDetail)
  })

  it('keeps the same detail object while a same-resource refresh is pending', () => {
    expect(retainComplianceInventoryDetail(state, resource, nextRequest, firstRequest))
      .toBe(firstDetail)
  })

  it('drops retained content after a failed refresh completes', () => {
    expect(retainComplianceInventoryDetail(state, resource, nextRequest, nextRequest))
      .toBeNull()
  })

  it('does not retain detail across an organization or security-session change', () => {
    for (const otherResource of [
      'organization-b|session-a|service-accounts|profile-a',
      'organization-a|session-b|service-accounts|profile-a',
    ]) {
      expect(retainComplianceInventoryDetail(
        state, otherResource, `${otherResource}|0|0`, firstRequest,
      )).toBeNull()
    }
  })

  it('does not retain detail across a profile or inventory-area change', () => {
    for (const otherResource of [
      'organization-a|session-a|service-accounts|profile-b',
      'organization-a|session-a|users|profile-a',
    ]) {
      expect(retainComplianceInventoryDetail(
        state, otherResource, `${otherResource}|0|0`, firstRequest,
      )).toBeNull()
    }
  })

  it('replaces completed detail with the newly returned authoritative response', () => {
    const nextDetail = { concurrencyToken: 'new-token' }
    expect(retainComplianceInventoryDetail(
      { key: nextRequest, resourceKey: resource, value: nextDetail },
      resource, nextRequest, nextRequest,
    )).toBe(nextDetail)
  })

  it('pins open Service Account drafts to their opening detail and concurrency token', () => {
    expect(actionsSource).toContain('dialog.detail')
    expect(actionsSource).toContain('serviceDialogDetail')
    expect(actionsSource).toContain('STEP240OBR33CR2A_PINNED_SERVICE_DIALOG')
    expect(pageSource).toContain('key={resourceKey}')
    expect(pageSource).toContain('retainComplianceInventoryDetail(')
  })

  it('renders labels but validates canonical keys at the API boundary', () => {
    expect(actionsSource).toContain('complianceServiceAccountSubtypeLabel(subtype)')
    expect(apiSource).toContain('isComplianceServiceAccountSubtype(request.subtype)')
    expect(apiSource).toContain('P.serviceAccountsConfirm')
    expect(apiSource).toContain('request,')
  })
})
