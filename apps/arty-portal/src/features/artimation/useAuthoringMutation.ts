import { useEffect, useState, useRef } from 'react'
import axios from 'axios'
export function useAuthoringMutation() {
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<string | null>(null)
  const pending = useRef<AbortController | null>(null)
  useEffect(() => () => pending.current?.abort(), [])
  async function run(operation: (signal: AbortSignal) => Promise<void>) {
    if (pending.current) return
    const controller = new AbortController()
    pending.current = controller
    setBusy(true); setMessage(null)
    try { await operation(controller.signal) }
    catch (error) {
      if (!controller.signal.aborted) setMessage(axios.isAxiosError(error) && error.response?.data?.title === 'artimation.artifact.connection_unavailable'
        ? 'An administrator needs to configure one approved Connection matching this automation. You do not need to select a Connection when running.'
        : axios.isAxiosError(error) && ['artimation.collection.configuration_required', 'artimation.artifact_origin.invalid'].includes(error.response?.data?.title)
        ? 'This automation is not ready for its saved Artifact or Assessment scope. Review the collection readiness message and ask an administrator to finish its configuration.'
        : axios.isAxiosError(error) && error.response?.data?.title === 'artimation.artifact_binding.recipe_publication_required'
        ? 'Publish the saved Artifact automation before activating it.'
        : axios.isAxiosError(error) && error.response?.status === 409
        ? 'This item changed or cannot be modified in its current state. Reload the server version before retrying.'
        : 'The operation could not be verified. Your edits remain in this workspace; review them and retry.')
    } finally {
      if (!controller.signal.aborted) { pending.current = null; setBusy(false) }
    }
  }
  return { busy, message, run }
}
