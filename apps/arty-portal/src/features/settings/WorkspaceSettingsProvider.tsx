import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useArtySession } from '../../auth/ArtySessionContext'
import { WorkspaceSettingsContext } from './WorkspaceSettingsContext'
import {
  workspaceSettingsRegistrations, workspaceSettingsSessionIdentity,
  type WorkspaceSettingsAccess, type WorkspaceSettingsSession,
} from './workspaceSettingsRegistry'

type CatalogState = Readonly<{
  requestKey: string
  entries: readonly WorkspaceSettingsAccess[]
  error: string | null
}>

/** A session-bound catalog of navigation capabilities. No configuration is cached or copied. */
export default function WorkspaceSettingsProvider({ children }: { children: ReactNode }) {
  const { context, workspaceSessionKey } = useArtySession()
  const session = useMemo<WorkspaceSettingsSession>(() => ({
    context, sessionKey: workspaceSessionKey,
  }), [context, workspaceSessionKey])
  const sessionRef = useRef(session)
  const [revision, setRevision] = useState(0)
  const [resolved, setResolved] = useState<CatalogState | null>(null)
  const identity = workspaceSettingsSessionIdentity(session)
  const requestKey = identity ? JSON.stringify([identity, revision]) : null

  useEffect(() => { sessionRef.current = session }, [session])
  const readSession = useCallback(() => sessionRef.current, [])
  const reload = useCallback(() => setRevision(value => value + 1), [])

  useEffect(() => {
    if (!requestKey) return
    const controller = new AbortController()
    void Promise.all(workspaceSettingsRegistrations.map(registration =>
      registration.resolveAccess(readSession, controller.signal)))
      .then(entries => {
        if (controller.signal.aborted ||
          workspaceSettingsSessionIdentity(readSession()) !== identity) return
        setResolved({
          requestKey,
          entries: entries.filter((entry): entry is WorkspaceSettingsAccess => entry !== null),
          error: null,
        })
      })
      .catch(() => {
        if (!controller.signal.aborted &&
          workspaceSettingsSessionIdentity(readSession()) === identity) {
          setResolved({
            requestKey, entries: [],
            error: 'Workspace settings could not be loaded. Refresh to retry.',
          })
        }
      })
    return () => controller.abort()
  }, [identity, requestKey, readSession])

  // A target, grant, session, permission, or refresh change hides the old catalog immediately.
  const current = requestKey && resolved?.requestKey === requestKey ? resolved : null
  const value = useMemo(() => ({
    entries: current?.entries ?? [],
    loading: Boolean(requestKey && !current),
    error: current?.error ?? null,
    reload,
  }), [current, requestKey, reload])

  return <WorkspaceSettingsContext.Provider value={value}>{children}</WorkspaceSettingsContext.Provider>
}
