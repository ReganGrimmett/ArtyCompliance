import { useRef } from 'react'
import { Alert, Button, Stack } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { queueArtifactRecipeTest } from '../../services/api/artimationRecipeTests'
import { artimationSessionStamp, canAuthorArtimation } from './artimationWorkspaceModel'
import { useAuthoringMutation } from './useAuthoringMutation'
export default function ArtifactTestRunAction({ artifactId, target, disabled, onQueued }: {
  artifactId: string; target: string; disabled: boolean; onQueued: () => void
}) {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || session.context?.targetOrganizationId !== target || !canAuthorArtimation(session.context, P.artimationValidationTest) ||
    !session.context.permissions.includes(P.artifactView) || !session.context.permissions.includes(P.artimationAutomationView)) return null
  return <Action key={`${stamp}:${artifactId}`} artifactId={artifactId} target={target} disabled={disabled} onQueued={onQueued} />
}
function Action({ artifactId, target, disabled, onQueued }: { artifactId: string; target: string; disabled: boolean; onQueued: () => void }) {
  const mutation = useAuthoringMutation(); const request = useRef<string | null>(null)
  return <Stack spacing={1}><Button variant="outlined" disabled={disabled || mutation.busy} onClick={() => void mutation.run(async signal => {
    request.current ??= crypto.randomUUID()
    await queueArtifactRecipeTest(target, artifactId, { requestId: request.current }, signal)
    if (!signal.aborted) { request.current = null; onQueued() }
  })}>{mutation.busy ? 'Starting test…' : 'Test Run'}</Button>{mutation.message && <Alert severity="error">{mutation.message}</Alert>}</Stack>
}