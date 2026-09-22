import { describe, expect, it } from 'vitest'
import { complianceOperationsPermissions as P } from '../security/complianceOperationsPermissions'
import type { ComplianceRequestScope } from '../security/complianceOperationsAccess'
import {
  pendingChangePreferenceKey, pendingChangeReviewPath,
  parsePendingChangeCollapsedPreference, showPendingChangeBanner,
} from './complianceOperationsAttentionModel'

const user = '20000000-0000-0000-0000-000000000001'
function scope(): ComplianceRequestScope {
  const id = '10000000-0000-0000-0000-000000000001'
  return {
    sessionKey: 'session', target: { kind: 'Organization', id }, targetOrganizationId: id,
    actorOrganizationId: id, accessPath: 'DirectMember', designation: null, accessGrantId: null,
    permissions: [P.workspaceView, P.changeReviewsView, P.usersView],
  }
}

describe('Batch C pending-change presentation rules', () => {
  it.each(['Users', 'Devices', 'Groups', 'PrivilegedAccess', 'ServiceAccounts', 'Software'])(
    'uses the canonical Pending query for %s', category => {
      const url = new URL(pendingChangeReviewPath(category), 'https://arty.invalid')
      expect(url.pathname).toBe('/compliance/change-reviews')
      expect(url.searchParams.get('statuses')).toBe('Pending')
      expect(url.searchParams.get('categories')).toBe(category)
    },
  )

  it('links the overall total without inventing a category', () => {
    const url = new URL(pendingChangeReviewPath(), 'https://arty.invalid')
    expect(url.searchParams.get('statuses')).toBe('Pending')
    expect(url.searchParams.has('categories')).toBe(false)
  })

  it('rejects arbitrary category values', () => {
    expect(() => pendingChangeReviewPath('../admin')).toThrow('Unsupported')
  })

  it('keeps a workspace-scoped banner visible on detail pages', () => {
    expect(showPendingChangeBanner('Workspace', '/compliance/inventory/users/record', 2)).toBe(true)
    expect(showPendingChangeBanner('Workspace', '/compliance/change-reviews/record', 2)).toBe(true)
  })

  it('honors OverviewOnly without leaking into other workspaces', () => {
    expect(showPendingChangeBanner('OverviewOnly', '/compliance', 2)).toBe(true)
    expect(showPendingChangeBanner('OverviewOnly', '/compliance/', 2)).toBe(true)
    expect(showPendingChangeBanner('OverviewOnly', '/compliance/inventory', 2)).toBe(false)
    expect(showPendingChangeBanner('Workspace', '/compliance-other', 2)).toBe(false)
    expect(showPendingChangeBanner('Workspace', '/admin/users', 2)).toBe(false)
  })

  it('does not manufacture an alert for zero or invalid counts', () => {
    for (const count of [0, -1, Number.NaN, 1.2])
      expect(showPendingChangeBanner('Workspace', '/compliance', count)).toBe(false)
  })

  it('persists the preference across sessions for the same user and authority', () => {
    expect(pendingChangePreferenceKey(user, scope())).toBe(
      pendingChangePreferenceKey(user, { ...scope(), sessionKey: 'new-login' }),
    )
  })

  it('separates preference keys between canonical users', () => {
    expect(pendingChangePreferenceKey(user, scope())).not.toBe(
      pendingChangePreferenceKey('20000000-0000-0000-0000-000000000002', scope()),
    )
  })

  it('separates Organization and ProviderSelf preferences', () => {
    const current = scope()
    expect(pendingChangePreferenceKey(user, current)).not.toBe(pendingChangePreferenceKey(user, {
      ...current, target: { ...current.target, kind: 'ProviderSelf' },
    }))
  })

  it('separates preferences for different target organizations', () => {
    const id = '10000000-0000-0000-0000-000000000002'
    expect(pendingChangePreferenceKey(user, scope())).not.toBe(pendingChangePreferenceKey(user, {
      ...scope(), target: { kind: 'Organization', id }, targetOrganizationId: id, actorOrganizationId: id,
    }))
  })

  it('defaults to expanded when no valid collapsed preference exists', () => {
    for (const value of [null, '', '{', 'null', 'true', '{"version":2,"collapsed":true}', '{"version":1,"collapsed":"true"}'])
      expect(parsePendingChangeCollapsedPreference(value)).toBe(false)
    expect(parsePendingChangeCollapsedPreference('{"version":1,"collapsed":true}')).toBe(true)
  })

  it('requires a canonical principal rather than accepting an arbitrary storage key', () => {
    expect(() => pendingChangePreferenceKey('email@example.test', scope())).toThrow()
  })
})
