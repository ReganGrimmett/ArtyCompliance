import { useCallback, useState } from 'react'
import { Alert, Box, Button, Card, CardContent, Chip, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readArtifactAutomationInventory, type ArtifactAutomationInventoryItem } from '../../services/api/artifactAutomationExperience'
import { canReadArtimationOverview, artimationSessionStamp, artimationRoot } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { buildArtifactWorkspaceRoute } from '../artifacts/models/artifactWorkspaceRouteModel'
const activeInventory = (data: { items: ArtifactAutomationInventoryItem[] }) => data.items.some(item => (item.activeRunCount ?? 0) > 0 || (item.activeScheduleCount ?? 0) > 0)
export default function ArtimationAutomationWorkspacePage() {
  const session = useArtySession()
  if (!canReadArtimationOverview(session.context?.permissions)) return <Alert severity="info">Automation and Artifact viewing permissions are required.</Alert>
  return <Inventory key={artimationSessionStamp(session)} />
}
function Inventory() {
  const session = useArtySession()
  const canRuns = Boolean(session.context?.permissions.includes(P.artimationRunsView))
  const canEvidence = canRuns && Boolean(session.context?.permissions.includes(P.artimationEvidenceView))
  const [query, setQuery] = useState(''); const [filter, setFilter] = useState(''); const [skip, setSkip] = useState(0)
  const loader = useCallback((target: string, signal: AbortSignal) => readArtifactAutomationInventory(target, signal, skip, filter), [skip, filter])
  const read = useArtimationRead(loader, true, JSON.stringify([skip, filter]), { intervalMs: 15000, while: activeInventory })
  const headings = ['Artifact', 'Target Organization', 'Recipe/version', 'Binding', 'Schedule', ...(canRuns ? ['Latest run'] : []), ...(canEvidence ? ['Evidence freshness'] : []), 'Actions']
  return <Stack spacing={2}>
    <Stack direction="row" useFlexGap sx={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}><Box><Typography variant="h5" sx={{ fontWeight: 800 }}>Automations</Typography><Typography variant="body2" color="text.secondary">Artifact collections in the authorized Target workspace. Design and configuration belong to the originating Artifact.</Typography></Box><Button onClick={read.reload}>Refresh automations</Button></Stack>
    <Stack component="form" direction="row" spacing={1} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter(query.trim()) }}><TextField size="small" fullWidth label="Search Artifact automations" value={query} onChange={event => setQuery(event.target.value)} /><Button type="submit">Search</Button></Stack>
    <AuthoringReadState {...read} />
    {read.data?.totalCount === 0 && <Card variant="outlined"><CardContent><Typography variant="h6">No Artifact automations configured</Typography><Typography color="text.secondary" sx={{ my: 1 }}>Open an existing automatic Artifact and choose its Automation tab to configure collection.</Typography><Button component={Link} to="/artifacts">Open Artifacts</Button></CardContent></Card>}
    {read.data && read.data.items.length > 0 && <TableContainer component={Card} variant="outlined" sx={{ maxWidth: '100%', overflowX: 'auto' }}><Table aria-label="Artifact automations" sx={{ minWidth: canEvidence ? 1180 : 900 }}><TableHead><TableRow>{headings.map(label => <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead><TableBody>{read.data.items.map(item => <TableRow key={item.artifactId}>
      <TableCell><Typography component={Link} to={buildArtifactWorkspaceRoute(item.artifactId, 'automation')} sx={{ fontWeight: 750, color: 'primary.dark' }}>{item.artifactName}</Typography></TableCell>
      <TableCell>{session.context!.targetOrganizationName}</TableCell>
      <TableCell sx={{ overflowWrap: 'anywhere', maxWidth: 230 }}><Typography variant="body2" sx={{ fontWeight: 650 }}>{item.recipeName ?? (item.recipeId ? 'Saved Recipe' : 'Not selected')}</Typography><Typography variant="body2" color="text.secondary">{item.recipeVersionNumber ? `v${item.recipeVersionNumber}` : item.recipeVersionId ? 'Immutable published version' : 'Draft'}</Typography></TableCell>
      <TableCell><Stack spacing={.5}><Chip size="small" label={item.state} />{((item.activeScheduleCount ?? 0) > 0 || (canRuns && (item.activeRunCount ?? 0) > 0)) && <Chip size="small" color="success" label="Active" />}</Stack></TableCell>
      <TableCell>{item.scheduleCount === undefined ? 'Schedule status unavailable' : item.scheduleCount === 0 ? 'Not scheduled' : `${item.activeScheduleCount ?? 0} active / ${item.scheduleCount} configured`}{item.nextSchedule && <Typography variant="body2">Next: {new Date(item.nextSchedule.scheduledForUtc).toLocaleString()} ({item.nextSchedule.timeZoneId})</Typography>}</TableCell>
      {canRuns && <TableCell>{item.latestRun ? <><Button component={Link} to={`${artimationRoot}/runs/${encodeURIComponent(item.latestRun.id)}`} sx={{ color: 'primary.dark', p: 0, justifyContent: 'flex-start' }}>{item.latestRun.state}</Button><Typography variant="body2">{item.latestRun.runnerType} · {item.latestRun.attemptCount} attempts</Typography><Typography variant="body2" color="text.secondary">{new Date(item.latestRun.completedAtUtc ?? item.latestRun.startedAtUtc ?? item.latestRun.queuedAtUtc).toLocaleString()}</Typography></> : item.activeRunCount == null ? 'Run status unavailable' : 'Not run yet'}</TableCell>}
      {canEvidence && <TableCell>{item.latestEvidence ? <><Typography variant="body2">{item.evidenceFreshnessState ?? 'Freshness unverified'} · {item.latestEvidence.storageState}</Typography><Button component={Link} to={`${buildArtifactWorkspaceRoute(item.artifactId, 'versions')}&versionId=${encodeURIComponent(item.latestEvidence.artifactVersionId)}`} sx={{ color: 'primary.dark', p: 0 }}>Evidence v{item.latestEvidence.versionNumber}</Button></> : item.activeRunCount == null ? 'Evidence status unavailable' : 'No automation evidence'}</TableCell>}
      <TableCell><Button component={Link} to={buildArtifactWorkspaceRoute(item.artifactId, 'automation')} sx={{ color: 'primary.dark' }}>Open Artifact Automation</Button></TableCell>
    </TableRow>)}</TableBody></Table></TableContainer>}
    {read.data && <Stack direction="row" useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap', gap: 1 }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button><Typography>{read.data.totalCount} configured automations</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
  </Stack>
}