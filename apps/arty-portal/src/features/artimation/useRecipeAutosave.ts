import { useCallback, useEffect, useRef, useState } from 'react'
import axios from 'axios'
import { authoringWrite, type DefinitionState, type RecipeDraft } from '../../services/api/artimationAuthoring'
export function useRecipeAutosave(target: string, id: string, initialToken: string, initialDraft: RecipeDraft | null,
  draft: RecipeDraft, enabled: boolean, publishedBaseline = false) {
  const [state, setState] = useState({ token: initialToken, saved: initialDraft ? JSON.stringify(initialDraft) : '',
    saving: false, hasDraft: Boolean(initialDraft) && !publishedBaseline, error: null as string | null })
  const hasDraft = useRef(state.hasDraft); const token = useRef(initialToken); const saved = useRef(state.saved); const latest = useRef(draft)
  const initialInput = useRef(JSON.stringify(draft)); const pending = useRef<AbortController | null>(null)
  const alive = useRef(true); const paused = useRef(false); const timer = useRef<ReturnType<typeof setTimeout> | null>(null)
  useEffect(() => { alive.current = true; return () => { alive.current = false; pending.current?.abort(); if (timer.current) clearTimeout(timer.current) } }, [])
  const persist = useCallback(async function saveLatest(): Promise<boolean> {
    if (!enabled || !alive.current || pending.current || paused.current) return false
    const snapshot = latest.current; const json = JSON.stringify(snapshot)
    if (json === saved.current && hasDraft.current) return true
    const controller = new AbortController(); pending.current = controller
    setState(value => ({ ...value, saving: true, error: null }))
    let succeeded = false
    try {
      const result = await authoringWrite<DefinitionState>(target, 'recipes', id, 'draft/checkpoint',
        { expectedConcurrencyToken: token.current, draft: snapshot }, controller.signal, 'put')
      if (!controller.signal.aborted && alive.current) {
        token.current = result.concurrencyToken; saved.current = json; hasDraft.current = true; succeeded = true
        setState({ token: result.concurrencyToken, saved: json, saving: false, hasDraft: true, error: null })
      }
    } catch (error) {
      if (!controller.signal.aborted && alive.current) {
        paused.current = axios.isAxiosError(error) && error.response?.status === 409
        setState(value => ({ ...value, saving: false, error: paused.current
          ? 'Autosave paused because the server draft changed. Your current edits remain visible. Reload the server version to reconcile.'
          : 'Autosave could not checkpoint this draft. Keep the JSON and required metadata valid; the last server checkpoint is preserved.' }))
      }
    } finally {
      pending.current = null
      if (succeeded && alive.current && JSON.stringify(latest.current) !== saved.current) timer.current = setTimeout(() => void saveLatest(), 900)
    }
    return succeeded
  }, [target, id, enabled, setState])
  useEffect(() => {
    latest.current = draft
    const json = JSON.stringify(draft)
    if (!enabled || paused.current || json === saved.current || (!saved.current && json === initialInput.current)) return
    timer.current = setTimeout(() => void persist(), 900)
    return () => { if (timer.current) clearTimeout(timer.current) }
  }, [draft, enabled, persist])
  return { hasDraft: state.hasDraft, token: state.token, saved: JSON.stringify(draft) === state.saved, saving: state.saving,
    error: state.error, flush: persist, savedJson: state.saved }
}
