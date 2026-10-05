import ArtimationCollectAction from './ArtimationCollectAction'
import { useCallback } from 'react'
import { Alert, Button, Card, CardContent, Stack, Typography } from '@mui/material'
import { Link, useParams } from 'react-router-dom'
import { apiClient } from '../../services/api/client'
import type { ArtimationAutomation } from '../../services/api/artimationWorkspace'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artimationRoot, canReadArtimationOverview } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function ArtimationAutomationDetail() {
  const session = useArtySession(); const { definitionId, versionId } = useParams()
  const loader = useCallback(async (target: string, signal: AbortSignal) => (await apiClient.get<ArtimationAutomation>(
    `/api/organizations/${encodeURIComponent(target)}/artimation/automations/${encodeURIComponent(definitionId!)}/versions/${encodeURIComponent(versionId!)}`, { signal })).data, [definitionId, versionId])
  const allowed = canReadArtimationOverview(session.context?.permissions)
  const read = useArtimationRead(loader, allowed && Boolean(definitionId && versionId), `${definitionId}:${versionId}`)
  if (!allowed) return <Alert severity="info">Artifact automation details require automation and Artifact viewing permissions.</Alert>
  return <Stack spacing={2}><Button component={Link} to={`${artimationRoot}/automations`} sx={{ alignSelf: 'flex-start' }}>Back to Artifact automations</Button>
    <AuthoringReadState {...read} />{read.data && <Card variant="outlined"><CardContent><Stack spacing={2}>
      <ArtimationCollectAction definitionId={read.data.artifactDefinitionId} versionId={read.data.artifactDefinitionVersionId} label="Run Now" disabled={read.data.status !== 'Published'} />
      <Typography variant="h6">{read.data.name}</Typography><Typography>{read.data.key} · {read.data.status} · Version {read.data.versionNumber}</Typography>
      <Typography>Source: {read.data.sourceType}</Typography><Typography sx={{ overflowWrap: 'anywhere' }}>Recipe: {read.data.recipeId}</Typography>
      <Typography sx={{ overflowWrap: 'anywhere' }}>Exact Recipe version: {read.data.recipeVersionId}</Typography>
      <Typography sx={{ overflowWrap: 'anywhere' }}>Artifact version fingerprint: {read.data.artifactFingerprint}</Typography>
      <Alert severity="info">Execution uses these immutable Artifact and Recipe version bindings. Source-owner authoring remains in the authorized owner workspace.</Alert>
    </Stack></CardContent></Card>}</Stack>
}
