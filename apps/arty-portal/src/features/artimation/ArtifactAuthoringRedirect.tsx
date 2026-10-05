import { useCallback } from 'react'
import { Alert, Button, Stack, Typography } from '@mui/material'
import { Link, Navigate, useParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { readArtifactAuthoringContexts } from '../../services/api/artifactAutomationExperience'
import { canReadArtimationOverview } from './artimationWorkspaceModel'
import { buildArtifactWorkspaceRoute } from '../artifacts/models/artifactWorkspaceRouteModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function ArtifactAuthoringRedirect() {
  const { recipeId, definitionId } = useParams(); const reference = recipeId ?? definitionId
  const session = useArtySession()
  const loader = useCallback((target: string, signal: AbortSignal) => readArtifactAuthoringContexts(target, reference!, recipeId ? 'recipe' : 'automation', signal), [reference, recipeId])
  const allowed = canReadArtimationOverview(session.context?.permissions)
  const read = useArtimationRead(loader, allowed && Boolean(reference), reference ?? '')
  if (!allowed) return <Alert severity="info">Artifact automation authoring requires authorized Artifact and Automation access.</Alert>
  if (read.data?.length === 1) return <Navigate replace to={buildArtifactWorkspaceRoute(read.data[0].artifactId, 'automation')} />
  return <Stack spacing={2}><Typography variant="h5">Open Artifact Automation</Typography><AuthoringReadState {...read} />
    {read.data?.map(item => <Button component={Link} key={item.artifactId} to={buildArtifactWorkspaceRoute(item.artifactId, 'automation')}>{item.artifactName} — Automation</Button>)}
    {(!reference || read.data?.length === 0) && <Alert severity="info">Create or associate an automation from an existing Artifact’s Automation tab. Independent historical Recipe work is preserved; select it from the authorized Artifact configuration.</Alert>}
    <Button component={Link} to="/artifacts">Open Artifacts</Button>
  </Stack>
}