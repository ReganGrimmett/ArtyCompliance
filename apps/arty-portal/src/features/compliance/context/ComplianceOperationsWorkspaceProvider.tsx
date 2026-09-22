import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useArtySession } from '../../../auth/ArtySessionContext'
import { getComplianceOperationsAccess } from '../../../services/api/complianceOperationsAccess'
import { complianceWorkspaceRuntimeStamp } from '../../../services/api/complianceOperationsWorkspaceRuntime'
import { complianceOperationsRequestScope } from '../security/complianceOperationsSessionScope'
import { complianceOperationsPermissions as P } from '../security/complianceOperationsPermissions'
import { complianceScopeKey } from '../security/complianceOperationsAccess'
import { useComplianceOperationsRead } from '../hooks/useComplianceOperationsRead'
import { complianceWorkspaceRefreshEvent, matchesComplianceRefreshEvent } from '../models/complianceOperationsWorkspaceEvents'
import { ComplianceOperationsWorkspaceContext } from './ComplianceOperationsWorkspaceContext'

export default function ComplianceOperationsWorkspaceProvider({ children }: { children: ReactNode }) {
  const { context, workspaceSessionKey } = useArtySession()
  const scope = useMemo(() => complianceOperationsRequestScope(context, workspaceSessionKey),
    [context, workspaceSessionKey])
  const stamp = complianceWorkspaceRuntimeStamp(scope)
  const live = useRef(scope)
  useLayoutEffect(() => { live.current = scope; return () => { live.current = null } }, [scope])
  const readScope = useCallback(() => live.current, [])
  const [refreshVersion, setRefreshVersion] = useState(0)
  const refresh = useCallback(() => setRefreshVersion(value => value + 1), [])
  const enabled = Boolean(scope && complianceScopeKey(scope) && scope.permissions.includes(P.workspaceView))
  const authority = useComplianceOperationsRead(readScope, stamp, getComplianceOperationsAccess, enabled, refreshVersion)

  useEffect(() => {
    if (!scope || !enabled) return
    const onRefresh = (event: Event) => {
      if (matchesComplianceRefreshEvent(event, scope.target.kind, scope.target.id)) refresh()
    }
    const onFocus = () => { if (document.visibilityState === 'visible') refresh() }
    // Refresh only persisted Arty projections. Scheduled external collection stays server-owned.
    const timer = window.setInterval(onFocus, 60_000)
    window.addEventListener(complianceWorkspaceRefreshEvent, onRefresh)
    window.addEventListener('focus', onFocus)
    document.addEventListener('visibilitychange', onFocus)
    return () => {
      window.clearInterval(timer)
      window.removeEventListener(complianceWorkspaceRefreshEvent, onRefresh)
      window.removeEventListener('focus', onFocus)
      document.removeEventListener('visibilitychange', onFocus)
    }
  }, [scope, enabled, refresh])

  const value = useMemo(() => ({
    scope, stamp, readScope, access: authority.data, loading: authority.loading,
    error: authority.error, refreshVersion, refresh,
  }), [scope, stamp, readScope, authority.data, authority.loading, authority.error, refreshVersion, refresh])

  return <ComplianceOperationsWorkspaceContext.Provider value={value}>{children}</ComplianceOperationsWorkspaceContext.Provider>
}
