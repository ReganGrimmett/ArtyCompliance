import ArtimationCollectAction from './ArtimationCollectAction'
import { Link } from 'react-router-dom'
import { artimationRoot } from './artimationWorkspaceModel'
import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, CircularProgress, Stack, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { readArtimationAutomations } from '../../services/api/artimationWorkspace'
import { canReadArtimationOverview, artimationSessionStamp } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'

export default function ArtimationAutomationWorkspacePage() {
  const session = useArtySession()
  const stamp = artimationSessionStamp(session)
  const [page, setPage] = useState<{ stamp: string | null; skip: number }>({ stamp: null, skip: 0 })
  const skip = page.stamp === stamp ? page.skip : 0
  const loader = useCallback((target: string, signal: AbortSignal) => readArtimationAutomations(target, signal, skip), [skip])
  const read = useArtimationRead(loader, canReadArtimationOverview(session.context?.permissions), skip)
  if (session.busy || session.initializing || read.loading) return <Stack role="status" direction="row" sx={{ gap: 2 }}><CircularProgress size={24} />Loading Artifact automations</Stack>
  if (read.error) return <Alert severity="error" action={<Button onClick={read.reload}>Retry</Button>}>Artifact automations could not be verified.</Alert>
  if (!read.data) return null
  return <Stack spacing={2}>
    <Typography variant="h6">Artifact automations</Typography>
    {read.data.totalCount === 0 && <Alert severity="info">No published Artifact automations are available in this workspace.</Alert>}
    {read.data.items.map(item => <Card key={item.artifactDefinitionVersionId} variant="outlined"><CardContent>
      <Typography variant="h6" component={Link} to={`${artimationRoot}/automations/${item.artifactDefinitionId}/versions/${item.artifactDefinitionVersionId}`}>{item.name}</Typography>
      <Typography color="text.secondary">{item.key} · {item.sourceType} · {item.status} · Version {item.versionNumber}</Typography>
      <Typography variant="body2" sx={{ mt: 1, overflowWrap: 'anywhere' }}>Recipe version: {item.recipeVersionId}</Typography>
      <ArtimationCollectAction definitionId={item.artifactDefinitionId} versionId={item.artifactDefinitionVersionId} label="Collect Now" disabled={item.status !== 'Published'} />
      {item.canConfigure && <Button component={Link} to={`${artimationRoot}/automations/drafts/${item.artifactDefinitionId}`}>Edit owned draft</Button>}
    </CardContent></Card>)}
    <Stack direction="row" sx={{ gap: 2, alignItems: 'center' }}>
      <Button disabled={skip === 0} onClick={() => setPage({ stamp, skip: Math.max(0, skip - 25) })}>Previous</Button>
      <Typography>{read.data.totalCount} automations</Typography>
      <Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setPage({ stamp, skip: skip + 25 })}>Next</Button>
    </Stack>
  </Stack>
}
