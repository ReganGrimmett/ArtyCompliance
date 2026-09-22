import { describe, expect, it } from 'vitest'
import router from '../../../app/router.tsx?raw'
import layout from '../../../components/layout/AppLayout.tsx?raw'
import navigation from './ApplicationUserAdministrationNavigation.tsx?raw'
import page from './ApplicationUsersPage.tsx?raw'
import picker from './ApplicationPrincipalPicker.tsx?raw'
import api from '../../../services/api/applicationUsers.ts?raw'

describe('Admin Users canonical workspace integration', () => {
  it('registers list and detail routes behind the existing users view permission', () => {
    for (const path of ['admin/users', 'admin/users/:userId']) {
      const entry = router.slice(router.indexOf(`path: '${path}'`))
      expect(entry.slice(0, 300)).toContain('artyPermissions.usersView')
      expect(entry.slice(0, 300)).toContain('<ApplicationUsersPage />')
    }
  })
  it('mounts one contextual Admin Users navigation surface instead of another inventory entry', () => {
    expect(layout).toContain('<ApplicationUserAdministrationNavigation')
    expect(navigation).toContain('applicationUsersScope(context, workspaceSessionKey)')
    expect(navigation).not.toContain('compliance/inventory/users')
  })
  it('uses target bound APIs and rejects token replacement by the shared interceptor', () => {
    expect(api).toContain('/api/admin/targets/')
    expect(api).toContain('transformRequest:')
    expect(api).toContain("headers.get('Authorization')")
    expect(api).toContain('applicationUsersScopeKey(current) !== key')
    expect(api).not.toContain('/inventory/')
  })
  it('distinguishes persisted refresh from synchronization and scopes permission display', () => {
    expect(page).toContain('does not synchronize Microsoft assignments')
    expect(page).toContain('Permission grants are not combined')
    expect(page).toContain('Link dates are not sign-in or synchronization dates')
    expect(page).not.toContain('Authorized User')
  })
  it('keeps selectors typed and server filtered without loading complete inventory', () => {
    expect(picker).toContain('getApplicationPrincipalOptions')
    expect(picker).toContain('filterOptions={options => options}')
    expect(picker).toContain("kind: ApplicationPrincipalKind")
    expect(picker).toContain('controller.abort()')
  })
})
