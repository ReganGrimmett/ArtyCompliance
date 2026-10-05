import { useEffect, useState, useCallback } from 'react'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artimationSessionStamp } from './artimationWorkspaceModel'
export function useArtimationRead<T>(loader: (target: string, signal: AbortSignal) => Promise<T>, enabled: boolean, requestIdentity: string | number = '') {
  const session = useArtySession()
  const stamp = artimationSessionStamp(session)
  const target = session.context?.targetOrganizationId
  const [revision, setRevision] = useState(0)
  const key = JSON.stringify([stamp, revision, requestIdentity])
  const [state, setState] = useState<{ key: string; data: T | null; error: boolean } | null>(null)
  const reload = useCallback(() => setRevision(value => value + 1), [setRevision])
  useEffect(() => {
    if (!enabled || !stamp || !target) return
    const controller = new AbortController()
    let active = true
    void loader(target, controller.signal).then(data => {
      if (active && !controller.signal.aborted) setState({ key, data, error: false })
    }).catch(() => {
      if (active && !controller.signal.aborted) setState({ key, data: null, error: true })
    })
    return () => { active = false; controller.abort() }
  }, [enabled, stamp, target, loader, key])
  const current = enabled && stamp && state?.key === key ? state : null
  return { data: current?.data ?? null, error: current?.error ?? false,
    loading: Boolean(enabled && stamp && !current), reload }
}