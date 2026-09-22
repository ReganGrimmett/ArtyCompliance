import { describe, expect, it } from 'vitest'
import { artyPermissions } from '../../../auth/permissions'
import { complianceOperationsPermissions as P } from './complianceOperationsPermissions'
import { canComplianceOperation, canComplianceSubject, complianceScopeKey, resolveComplianceAccess } from './complianceOperationsAccess'
import { actorId, grantId, response, scope, targetId, userId } from './complianceOperationsAccessFixtures'

describe('Compliance Operations granular authorization and target binding', () => {
  it("registers every new key through the canonical frontend permission registry", () => {
    const keys = Object.values(P)
    expect(keys).toHaveLength(97)
    expect(new Set(keys).size).toBe(97)
    for (const key of keys) expect(Object.values(artyPermissions)).toContain(key)
  })

  it("accepts a fully authorized direct response", () => {
    const live = scope()
    expect(resolveComplianceAccess(response(live), live, live)?.target.id).toBe(targetId)
  })

  it("keeps ProviderSelf explicit and requires the self permission", () => {
    const live = { ...scope(), target: { kind: 'ProviderSelf' as const, id: targetId } }
    const data = response(live)
    expect(resolveComplianceAccess(data, live, live)?.target.kind).toBe('ProviderSelf')
    data.grantedPermissions = data.grantedPermissions.filter(key => key !== P.workspaceViewProviderSelf)
    expect(resolveComplianceAccess(data, live, live)).toBeNull()
  })

  it("does not guess the prerequisite behind provider capability", () => {
    const live = { ...scope(), target: { kind: 'ProviderSelf' as const, id: targetId } }
    const changed = { ...live, permissions: live.permissions.filter(key => key !== artyPermissions.providerOperationsView) }
    expect(resolveComplianceAccess(response(live), live, changed)).toBeNull()
  })

  it("accepts a bound delegated customer response", () => {
    const live = { ...scope(), actorOrganizationId: actorId, accessPath: 'ProviderDelegated', accessGrantId: grantId }
    expect(resolveComplianceAccess(response(live), live, live)?.target.id).toBe(targetId)
  })

  it("rejects delegated ProviderSelf", () => {
    const live = { ...scope(), target: { kind: 'ProviderSelf' as const, id: targetId },
      actorOrganizationId: actorId, accessPath: 'ProviderDelegated', accessGrantId: grantId }
    expect(complianceScopeKey(live)).toBeNull()
  })

  it("rejects a foreign target response", () => {
    const live = scope()
    expect(resolveComplianceAccess({ ...response(live), targetId: actorId }, live, live)).toBeNull()
  })

  it("rejects a stale session after switching users or workspaces", () => {
    const issued = scope()
    expect(resolveComplianceAccess(response(issued), issued, { ...issued, sessionKey: 'replacement' })).toBeNull()
  })

  it("rejects a changed actor", () => {
    const issued = scope()
    expect(resolveComplianceAccess(response(issued), issued, { ...issued, actorOrganizationId: actorId })).toBeNull()
  })

  it("rejects a changed access grant", () => {
    const issued = { ...scope(), actorOrganizationId: actorId, accessPath: 'ProviderDelegated', accessGrantId: grantId }
    expect(resolveComplianceAccess(response(issued), issued, { ...issued, accessGrantId: userId })).toBeNull()
  })

  it("preserves and binds provider designations", () => {
    const issued = { ...scope(), actorOrganizationId: actorId, accessPath: 'ProviderDelegated',
      accessGrantId: grantId, designation: 'Consultant' }
    expect(resolveComplianceAccess(response(issued), issued, issued)).not.toBeNull()
    expect(resolveComplianceAccess(response(issued), issued, { ...issued, designation: 'Reviewer' })).toBeNull()
  })

  it("denies external grants", () => {
    const issued = { ...scope(), accessPath: 'ExternalGrant', accessGrantId: grantId, designation: 'Assessor' }
    expect(complianceScopeKey(issued)).toBeNull()
  })

  it("denies unknown and numeric access paths", () => {
    for (const accessPath of ['0', 'Direct', 'unknown'])
      expect(complianceScopeKey({ ...scope(), accessPath })).toBeNull()
  })

  it("rejects malformed IDs", () => {
    for (const id of ['', 'not-a-guid', '00000000-0000-0000-0000-000000000000'])
      expect(complianceScopeKey({ ...scope(), target: { kind: 'Organization', id } })).toBeNull()
  })

  it("never promotes a workspace view into inventory edit or export", () => {
    const live = { ...scope(), permissions: [P.workspaceView] }
    const access = resolveComplianceAccess(response(live), live, live)
    expect(access).not.toBeNull()
    expect(canComplianceOperation(access, live, P.usersClassify)).toBe(false)
    expect(canComplianceOperation(access, live, P.usersExport)).toBe(false)
  })

  it("requires the explicit action and all server prerequisites", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    expect(canComplianceOperation(access, live, P.usersClassify)).toBe(true)
    expect(canComplianceOperation(access, { ...live,
      permissions: live.permissions.filter(key => key !== P.usersView) }, P.usersClassify)).toBe(false)
  })

  it("fails closed after permission removal even with a retained response", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    expect(canComplianceOperation(access, { ...live,
      permissions: live.permissions.filter(key => key !== P.changeReviewsApprove) }, P.changeReviewsApprove)).toBe(false)
  })

  it("does not authorize role names or wildcard keys", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    for (const key of ['Owner', 'Admin', 'compliance.operations.manage', '*'])
      expect(canComplianceOperation(access, live, key)).toBe(false)
  })

  it("denies missing or malformed permission metadata", () => {
    const live = scope()
    for (const permissionRequirements of [null, {}, []])
      expect(resolveComplianceAccess({ ...response(live), permissionRequirements }, live, live)).toBeNull()
  })

  it("denies an empty prerequisite list", () => {
    const live = scope()
    const data = response(live)
    data.permissionRequirements[P.usersClassify] = []
    expect(resolveComplianceAccess(data, live, live)).toBeNull()
  })

  it("denies unknown grants and duplicate grants", () => {
    const live = scope()
    for (const extra of ['unknown.permission', P.workspaceView]) {
      const data = response(live)
      data.grantedPermissions.push(extra)
      expect(resolveComplianceAccess(data, live, live)).toBeNull()
    }
  })

  it("does not mutate or retain mutable input arrays", () => {
    const live = scope()
    const data = response(live)
    const access = resolveComplianceAccess(data, live, live)
    data.grantedPermissions.length = 0
    data.permissionRequirements[P.usersView].length = 0
    expect(canComplianceOperation(access, live, P.usersView)).toBe(true)
    expect(Object.isFrozen(access?.grantedPermissions)).toBe(true)
  })

  it("requires the correct inventory review right for a change decision", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    const restricted = { ...live, permissions: live.permissions.filter(key => key !== P.devicesReviewChanges) }
    expect(canComplianceSubject(access, restricted, P.changeReviewsApprove, 'Users')).toBe(true)
    expect(canComplianceSubject(access, restricted, P.changeReviewsApprove, 'Devices')).toBe(false)
  })

  it("separates certification from change-review rights", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    const restricted = { ...live, permissions: live.permissions.filter(key => key !== P.usersCertify) }
    expect(canComplianceSubject(access, restricted, P.changeReviewsApprove, 'Users')).toBe(true)
    expect(canComplianceSubject(access, restricted, P.scheduledReviewsAttest, 'Users')).toBe(false)
  })

  it("requires per-subject export permission", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    const restricted = { ...live, permissions: live.permissions.filter(key => key !== P.softwareExport) }
    expect(canComplianceSubject(access, restricted, P.changeReviewsExport, 'Software')).toBe(false)
  })

  it("requires per-subject technical visibility", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    const restricted = { ...live, permissions: live.permissions.filter(key => key !== P.usersViewSourceDetails) }
    expect(canComplianceSubject(access, restricted, P.changeReviewsViewSourceEvidence, 'Users')).toBe(false)
  })

  it("rejects unknown or prototype-shaped subjects", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    for (const subject of ['Unknown', '__proto__', 'constructor'])
      expect(canComplianceSubject(access, live, P.changeReviewsView, subject)).toBe(false)
  })

  it("keeps settings permissions independent", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    const restricted = { ...live, permissions: live.permissions.filter(key => key !== P.settingsSoftwareRulesManage) }
    expect(canComplianceOperation(access, restricted, P.settingsAlertRulesManage)).toBe(true)
    expect(canComplianceOperation(access, restricted, P.settingsSoftwareRulesManage)).toBe(false)
  })

  it("requires canonical remediation and Assessment permissions", () => {
    const live = scope()
    const access = resolveComplianceAccess(response(live), live, live)
    expect(canComplianceOperation(access, { ...live, permissions: live.permissions.filter(key => key !== 'finding.create') },
      P.softwareMarkUnauthorized)).toBe(false)
    expect(canComplianceOperation(access, { ...live, permissions: live.permissions.filter(key => key !== 'artifact.reuse') },
      P.assessmentImportImport)).toBe(false)
  })

  it("rejects an invalid capability timestamp", () => {
    const live = scope()
    expect(resolveComplianceAccess({ ...response(live), evaluatedAtUtc: 'invalid' }, live, live)).toBeNull()
  })

  it('does not show provider portfolio as a customer-target capability', () => {
    const live = { ...scope(), actorOrganizationId: actorId, accessPath: 'ProviderDelegated', accessGrantId: grantId }
    const access = resolveComplianceAccess(response(live), live, live)
    expect(canComplianceOperation(access, live, P.workspaceViewPortfolio)).toBe(false)
  })

  it('permits authorized portfolio access only in ProviderSelf', () => {
    const live = { ...scope(), target: { kind: 'ProviderSelf' as const, id: targetId } }
    const access = resolveComplianceAccess(response(live), live, live)
    expect(canComplianceOperation(access, live, P.workspaceViewPortfolio)).toBe(true)
  })

  it('revokes retained ProviderSelf inventory capabilities when its self permission is removed', () => {
    const live = { ...scope(), target: { kind: 'ProviderSelf' as const, id: targetId } }
    const access = resolveComplianceAccess(response(live), live, live)
    const revoked = { ...live, permissions: live.permissions.filter(key => key !== P.workspaceViewProviderSelf) }
    expect(canComplianceOperation(access, revoked, P.usersView)).toBe(false)
    expect(canComplianceSubject(access, revoked, P.changeReviewsApprove, 'Users')).toBe(false)
  })

  it('revokes all retained ProviderSelf capabilities when the canonical provider permission disappears', () => {
    const live = { ...scope(), target: { kind: 'ProviderSelf' as const, id: targetId } }
    const access = resolveComplianceAccess(response(live), live, live)
    const revoked = { ...live, permissions: live.permissions.filter(key => key !== artyPermissions.providerOperationsView) }
    expect(canComplianceOperation(access, revoked, P.devicesView)).toBe(false)
    expect(canComplianceOperation(access, revoked, P.workspaceView)).toBe(false)
  })

})
