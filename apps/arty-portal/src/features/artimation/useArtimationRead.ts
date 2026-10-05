import { useEffect, useState, useCallback } from 'react'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artimationSessionStamp } from './artimationWorkspaceModel'
type RefreshOptions<T> = { intervalMs: number; while: (data: T) => boolean }
export function useArtimationRead<T>(loader: (target: string, signal: AbortSignal) => Promise<T>, enabled: boolean, requestIdentity: string | number = '', refresh?: RefreshOptions<T>) {
  const session = useArtySession()
  const stamp = artimationSessionStamp(session)
  const target = session.context?.targetOrganizationId
  const [revision, setRevision] = useState(0)
  const key = JSON.stringify([stamp, revision, requestIdentity])
  const [state, setState] = useState<{ key: string; data: T | null; error: boolean; updatedAt: number | null } | null>(null)
  const reload = useCallback(() => setRevision(value => value + 1), [setRevision])
  const intervalMs = refresh?.intervalMs ?? 0
  const pollWhile = refresh?.while
  useEffect(() => {
    if (!enabled || !stamp || !target) return
    const controller = new AbortController()
    let active = true
    let timer: ReturnType<typeof setTimeout> | undefined
    let lastData: T | null = null
    const load = async () => {
      try {
        const data = await loader(target, controller.signal)
        if (!active || controller.signal.aborted) return
        lastData = data
        setState({ key, data, error: false, updatedAt: Date.now() })
      } catch {
        if (active && !controller.signal.aborted) setState(previous => ({ key,
          data: intervalMs > 0 && previous?.key === key ? previous.data : null, error: true,
          updatedAt: intervalMs > 0 && previous?.key === key ? previous.updatedAt : null }))
      } finally {
        // Schedule after settlement: slow requests never overlap. Retain the last
        // verified snapshot on a background outage, and stop at terminal state.
        if (active && !controller.signal.aborted && intervalMs > 0 && lastData && pollWhile?.(lastData)) {
          timer = setTimeout(() => {
            if (document.visibilityState === 'hidden') scheduleVisibleRead()
            else void load()
          }, intervalMs)
        }
      }
    }
    const scheduleVisibleRead = () => {
      timer = setTimeout(() => {
        if (document.visibilityState === 'hidden') scheduleVisibleRead()
        else void load()
      }, intervalMs)
    }
    void load()
    return () => { active = false; controller.abort(); clearTimeout(timer) }
  }, [enabled, stamp, target, loader, key, intervalMs, pollWhile])
  const current = enabled && stamp && state?.key === key ? state : null
  return { data: current?.data ?? null, error: current?.error ?? false,
    loading: Boolean(enabled && stamp && !current), updatedAt: current?.updatedAt ?? null, reload }
}
