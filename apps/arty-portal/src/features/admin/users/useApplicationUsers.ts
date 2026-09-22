import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useArtySession } from '../../../auth/ArtySessionContext'
import {
  getApplicationUsers, getApplicationUserDetail,
  type ApplicationUserList, type ApplicationUserDetail,
} from '../../../services/api/applicationUsers'
import {
  applicationUsersScope, applicationUsersScopeKey, applicationUserQueryParams,
  type ApplicationUserQuery,
} from './applicationUsersModel'

export function useApplicationUsers(query: ApplicationUserQuery, userId: string | undefined) {
  const { context, workspaceSessionKey } = useArtySession()
  const scope = useMemo(() => applicationUsersScope(context, workspaceSessionKey),
    [context, workspaceSessionKey])
  const scopeKey = scope ? applicationUsersScopeKey(scope) : null
  const currentScope = useRef(scope)
  useEffect(() => { currentScope.current = scope }, [scope])
  const readScope = useCallback(() => currentScope.current, [])
  const [revision, setRevision] = useState(0)
  const queryText = applicationUserQueryParams(query).toString()
  const requestKey = scopeKey ? JSON.stringify([scopeKey, userId ?? null, queryText, revision]) : null
  const [state, setState] = useState<{
    key: string
    list?: ApplicationUserList
    detail?: ApplicationUserDetail
    error?: string
  } | null>(null)

  useEffect(() => {
    if (!requestKey || !scopeKey) return
    const controller = new AbortController()
    let active = true
    const load = async () => {
      try {
        const result = userId
          ? { detail: await getApplicationUserDetail(readScope, userId, controller.signal) }
          : { list: await getApplicationUsers(readScope, query, controller.signal) }
        if (active && !controller.signal.aborted) setState({ key: requestKey, ...result })
      } catch {
        if (active && !controller.signal.aborted)
          setState({ key: requestKey, error:
            'Application users could not be loaded. Your access may have changed. Refresh or select your workspace again.' })
      }
    }
    void load()
    return () => { active = false; controller.abort() }
  }, [requestKey, scopeKey, userId, query, readScope])

  const current = state?.key === requestKey ? state : null
  return {
    scope, scopeKey, readScope, list: current?.list, detail: current?.detail,
    error: current?.error, loading: !!requestKey && !current,
    refresh: () => setRevision(value => value + 1),
  }
}
