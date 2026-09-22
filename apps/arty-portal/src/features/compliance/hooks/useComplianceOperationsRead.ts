import { useCallback, useEffect, useState } from 'react'
import type { ComplianceRequestScope } from '../security/complianceOperationsAccess'
import { complianceWorkspaceRuntimeStamp } from '../../../services/api/complianceOperationsWorkspaceRuntime'

export type ComplianceReadScope = () => ComplianceRequestScope | null
export type ComplianceReadLoader<T> = (readScope: ComplianceReadScope, signal?: AbortSignal) => Promise<T>

/** No persisted read is permitted to issue a source-sync mutation.
 * Old target/session/permission results are hidden immediately and discarded on completion. */
export function useComplianceOperationsRead<T>(
  readScope: ComplianceReadScope,
  stamp: string | null,
  loader: ComplianceReadLoader<T>,
  enabled: boolean,
  refreshToken: string | number = 0,
) {
  const [version, setVersion] = useState(0)
  const [state, setState] = useState<{
    stamp: string
    requestKey: string
    data: T | null
    error: string | null
  } | null>(null)
  const requestKey = JSON.stringify([stamp, refreshToken, version])
  const reload = useCallback(() => setVersion(value => value + 1), [])

  useEffect(() => {
    if (!stamp || !enabled) return
    const controller = new AbortController()
    let active = true
    const stillCurrent = () => active && !controller.signal.aborted &&
      complianceWorkspaceRuntimeStamp(readScope()) === stamp

    void (async () => {
      if (!stillCurrent()) return
      try {
        const data = await loader(readScope, controller.signal)
        if (stillCurrent()) setState({ stamp, requestKey, data, error: null })
      } catch {
        if (stillCurrent()) setState({
          stamp, requestKey, data: null,
          error: 'The current workspace data could not be verified. Refresh to try again.',
        })
      }
    })()

    return () => { active = false; controller.abort() }
  }, [readScope, stamp, loader, enabled, requestKey])

  const current = enabled && state?.stamp === stamp ? state : null
  return {
    data: current?.data ?? null,
    error: current?.error ?? null,
    loading: Boolean(enabled && stamp && current?.requestKey !== requestKey),
    reload,
  }
}
