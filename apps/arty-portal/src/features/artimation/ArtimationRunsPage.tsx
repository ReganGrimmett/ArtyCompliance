import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readRuns, type ArtimationRun } from '../../services/api/artimationRuns'
import { artimationRoot, artimationSessionStamp } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import ArtimationCollectAction from './ArtimationCollectAction'
import { friendlyCloudLabel, friendlyRunnerLabel, friendlyRunState } from './artimationDisplayLabels'
const terminal = (state: string) => ['Succeeded', 'Failed', 'Cancelled', 'TimedOut'].includes(state)
const activeRun = (run: ArtimationRun) => !terminal(run.state)
const date = (value: string | null) => value ? new Date(value).toLocaleString() : 'Not recorded'
export default function ArtimationRunsPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !session.context?.permissions.includes(P.artimationRunsView)) return <Alert severity="info">Run viewing permission is required in the current workspace.</Alert>
  return <Runs key={stamp} />
}
const activeRunsPage = (data: { items: ArtimationRun[] }) => data.items.some(activeRun)
function Runs() {
  const session = useArtySession(); const canArtifact = Boolean(session.context?.permissions.includes(P.artifactView)); const canRecipes = canArtifact && Boolean(session.context?.permissions.includes(P.artimationAutomationView)); const canEvidence = canArtifact && Boolean(session.context?.permissions.includes(P.artimationEvidenceView))
  const [skip, setSkip] = useState(0); const [state, setState] = useState(''); const [runner, setRunner] = useState(''); const [filter, setFilter] = useState({ state: '', runner: '' })
  const loader = useCallback((target: string, signal: AbortSignal) => readRuns(target, signal, skip, filter.state, filter.runner), [skip, filter])
  const read = useArtimationRead(loader, true, JSON.stringify([skip, filter]), { intervalMs: 5000, while: activeRunsPage })
  return <Stack spacing={2}><Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', justifyContent: 'space-between', gap: 2 }}><Typography variant="h6">Runs</Typography><ArtimationCollectAction label="+ Run Collection" /></Stack>
    <Stack component="form" direction={{ xs: 'column', md: 'row' }} spacing={2} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter({ state: state.trim(), runner: runner.trim() }) }}>
      <TextField select label="Status" value={state} onChange={event => setState(event.target.value)} sx={{ minWidth: 190 }}><MenuItem value="">All statuses</MenuItem>{['Queued', 'Running', 'ReviewPending', 'Succeeded', 'Failed', 'TimedOut', 'Cancelled'].map(value => <MenuItem key={value} value={value}>{friendlyRunState(value)}</MenuItem>)}</TextField>
      <TextField select label="Collection method" value={runner} onChange={event => setRunner(event.target.value)} sx={{ minWidth: 190 }}><MenuItem value="">All methods</MenuItem><MenuItem value="Web">Secure browser</MenuItem><MenuItem value="Windows">Managed script</MenuItem></TextField>
      <Button type="submit">Apply filters</Button><Button onClick={read.reload}>Refresh runs</Button></Stack>
    <AuthoringReadState {...read} />{read.data?.totalCount === 0 && <Alert severity="info">No runs match this workspace and filter.</Alert>}
    {read.data?.items.map(item => <Card key={item.id} variant="outlined"><CardContent><Typography variant="h6" component={Link} to={`${artimationRoot}/runs/${item.id}`} sx={{ overflowWrap: 'anywhere' }}>{canArtifact && item.operationalSummary?.artifactName ? item.operationalSummary.artifactName : `${friendlyRunnerLabel(item.runnerType)} collection`} · {friendlyRunState(item.state)}</Typography>
      <Typography>{friendlyRunnerLabel(item.runnerType)} · {friendlyCloudLabel(item.cloudEnvironment)} · Attempt {item.attemptCount} of {item.maxAttempts}</Typography><Typography variant="body2">Organization: {session.context!.targetOrganizationName}</Typography><Typography color="text.secondary">Requested: {date(item.queuedAtUtc)} · Started: {date(item.startedAtUtc)} · Finished: {date(item.completedAtUtc)}</Typography>
      {item.operationalSummary && <Stack spacing={.5} sx={{ mt: 1, overflowWrap: 'anywhere' }}><Typography variant="body2">Artifact: {canArtifact && item.operationalSummary.artifactName ? item.operationalSummary.artifactName : 'Configured Artifact'}</Typography><Typography variant="body2">Automation: {canRecipes && item.operationalSummary.recipeName ? `${item.operationalSummary.recipeName}${item.operationalSummary.recipeVersionNumber ? ` · Version ${item.operationalSummary.recipeVersionNumber}` : ''}` : 'Saved workflow'}</Typography><Typography variant="body2">Progress: {item.operationalSummary.settledNodeCount} of {item.operationalSummary.nodeCount} workflow steps completed{item.operationalSummary.runningNodeCount ? ` · ${item.operationalSummary.runningNodeCount} in progress` : ''}</Typography>
      {canEvidence && item.operationalSummary.evidenceState && <Typography variant="body2">Evidence: {item.operationalSummary.completedOutputCount} of {item.operationalSummary.outputCount} outputs processed · {item.operationalSummary.evidenceState}</Typography>}
      {canArtifact && item.operationalSummary.originArtifactId && <Button component={Link} to={`/artifacts/${encodeURIComponent(item.operationalSummary.originArtifactId)}?tab=automation`} sx={{ alignSelf: 'flex-start', color: 'primary.dark' }}>Open Artifact Automation</Button>}</Stack>}
      {item.cancellationRequested && <Typography>Cancellation requested</Typography>}</CardContent></Card>)}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button><Typography>{read.data.totalCount} runs</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
  </Stack>
}
