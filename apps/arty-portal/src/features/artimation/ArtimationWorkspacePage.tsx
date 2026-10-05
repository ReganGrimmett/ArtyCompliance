import { Alert, Box, Button, Card, CardContent, Chip, CircularProgress, Stack, Typography } from '@mui/material'
import { Link } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { readArtimationOverview, readArtimationFreshnessPreview, type ArtimationOverview } from '../../services/api/artimationWorkspace'
import { readWorkspaceRunners } from '../../services/api/artimationOperations'
import { canReadArtimationOverview, canAuthorArtimation, artimationRoot } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { buildArtifactWorkspaceRoute } from '../artifacts/models/artifactWorkspaceRouteModel'
const activeOverview = (data: ArtimationOverview) => (data.activeRunCount ?? 0) > 0 || (data.activeScheduleCount ?? 0) > 0
export default function ArtimationWorkspacePage() {
  const session = useArtySession()
  const allowed = canReadArtimationOverview(session.context?.permissions)
  const canRuns = allowed && Boolean(session.context?.permissions.includes(P.artimationRunsView))
  const canEvidence = allowed && Boolean(session.context?.permissions.includes(P.artimationEvidenceView))
  const canConnections = allowed && Boolean(session.context?.permissions.includes(P.artimationConnectionView))
  const canRunners = allowed && canAuthorArtimation(session.context, P.artimationRunnerAdmin)
  const read = useArtimationRead(readArtimationOverview, allowed, '', { intervalMs: 15000, while: activeOverview })
  const freshness = useArtimationRead(readArtimationFreshnessPreview, canEvidence)
  const runners = useArtimationRead(readWorkspaceRunners, canRunners)
  if (session.busy || session.initializing || read.loading) return <Stack direction="row" sx={{ alignItems: 'center', gap: 2 }} role="status"><CircularProgress size={24} />Loading Artimation overview</Stack>
  if (read.error && !read.data) return <Alert severity="error" action={<Button onClick={read.reload}>Retry</Button>}>The current workspace overview could not be verified.</Alert>
  if (!read.data) return null
  const data = read.data
  const metrics: [string, number | null | undefined, string][] = [['Published Artifact bindings', data.automationCount, 'automations'],
    ['Schedules', data.scheduleCount, 'schedules'], ['Active schedules', data.activeScheduleCount, 'schedules'],
    ...(canRuns ? [['Runs', data.runCount, 'runs'], ['Active runs', data.activeRunCount, 'runs'], ['Failed / timed-out runs', data.failedRunCount, 'runs'], ['Retrying runs', data.retryingRunCount, 'runs']] as [string, number | null | undefined, string][] : []),
    ...(canConnections ? [['Connections', data.connectionCount, 'connections']] as [string, number | null | undefined, string][] : []),
    ...(canEvidence ? [['Evidence versions', data.evidenceCount, 'automations']] as [string, number | null | undefined, string][] : [])]
  return <Stack spacing={2}>
    <Stack direction="row" useFlexGap sx={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
      <Box><Typography variant="h6">Overview</Typography><Typography variant="body2" color="text.secondary">Persisted operational state in the authorized Target workspace.</Typography></Box>
      <Button onClick={() => { read.reload(); if (canEvidence) freshness.reload(); if (canRunners) runners.reload() }}>Refresh overview</Button>
    </Stack>
    {read.error && <Alert severity="warning">Background refresh failed. Displaying the last verified operational snapshot.</Alert>}
    <Box sx={{ display: 'grid', gap: 1.5, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))', xl: 'repeat(3, minmax(0, 1fr))' } }}>
      {metrics.filter(([, value]) => value != null).map(([label, value, path]) => <Card key={label} variant="outlined">
        <CardContent><Typography color="text.secondary">{label}</Typography><Typography variant="h4" sx={{ mt: .5 }}>{value}</Typography><Button component={Link} to={`${artimationRoot}/${path}`} sx={{ color: 'primary.dark', p: 0 }}>Open {path}</Button></CardContent>
      </Card>)}
    </Box>
    {data.automationCount === 0 && <Alert severity="info">No published Artifact automations are available in this workspace.</Alert>}
    <Card variant="outlined"><CardContent><Typography variant="h6">Upcoming collection</Typography>
      {data.nextSchedule ? <><Typography sx={{ mt: 1 }}>{data.nextSchedule.name}</Typography><Typography variant="body2">{new Date(data.nextSchedule.scheduledForUtc).toLocaleString()} ({data.nextSchedule.timeZoneId})</Typography><Button component={Link} to={`${artimationRoot}/schedules/${encodeURIComponent(data.nextSchedule.scheduleId)}`} sx={{ color: 'primary.dark' }}>Open scheduled collection</Button></> : <Typography sx={{ mt: 1 }} color="text.secondary">{data.activeScheduleCount === undefined ? 'Next occurrence unavailable.' : 'No active schedule with a verified next occurrence.'}</Typography>}
    </CardContent></Card>
    {canEvidence && <Card variant="outlined"><CardContent><Typography variant="h6">Evidence freshness</Typography><AuthoringReadState {...freshness} />
      {freshness.data && <><Typography variant="body2" color="text.secondary" sx={{ my: 1 }}>Showing {freshness.data.items.length} of {freshness.data.totalCount} authorized Artifact records. Freshness and storage state do not imply accepted evidence.</Typography>
        {freshness.data.items.length === 0 && <Typography>No automation evidence records.</Typography>}
        <Stack spacing={1}>{freshness.data.items.map(item => <Stack key={item.artifactId} direction="row" useFlexGap sx={{ justifyContent: 'space-between', flexWrap: 'wrap', gap: 1 }}>
          <Button component={Link} to={item.artifactVersionId ? `${buildArtifactWorkspaceRoute(item.artifactId, 'versions')}&versionId=${encodeURIComponent(item.artifactVersionId)}` : buildArtifactWorkspaceRoute(item.artifactId, 'automation')} sx={{ color: 'primary.dark', overflowWrap: 'anywhere' }}>{item.name}</Button>
          <Stack direction="row" spacing={1}><Chip size="small" label={item.freshnessState} />{item.storageState && <Chip size="small" label={item.storageState} />}</Stack>
        </Stack>)}</Stack><Button component={Link} to={`${artimationRoot}/automations`} sx={{ color: 'primary.dark', mt: 1 }}>Open Artifact automation inventory</Button></>}
    </CardContent></Card>}
    {canRunners && <Card variant="outlined"><CardContent><Typography variant="h6">Runner observations</Typography><AuthoringReadState {...runners} />
      {runners.data && <><Typography variant="body2" color="text.secondary" sx={{ my: 1 }}>{runners.data.totalCount} enrolled runners. Recorded heartbeat and configured capacity do not guarantee immediate availability.</Typography>
        {runners.data.totalCount === 0 && <Typography>No runners enrolled in this Target.</Typography>}
        <Stack spacing={1}>{runners.data.items.slice(0, 5).map(item => <Box key={item.runnerInstanceId} sx={{ overflowWrap: 'anywhere' }}><Typography>{item.runnerType} · {item.isEnabled ? 'Enabled' : 'Disabled'} · {item.workloadEnrolled ? 'Workload enrolled' : 'Workload not enrolled'}</Typography><Typography variant="body2" color="text.secondary">Heartbeat: {new Date(item.lastHeartbeatAtUtc).toLocaleString()} · Configured capacity: {item.maxConcurrentJobs} · Build {item.applicationVersion} / protocol {item.protocolVersion}</Typography></Box>)}</Stack>
        <Button component={Link} to={`${artimationRoot}/runners`} sx={{ color: 'primary.dark', mt: 1 }}>Open Runners</Button></>}
    </CardContent></Card>}
    <Typography variant="body2" color="text.secondary">Verified at {new Date(data.asOfUtc).toLocaleString()}. Active run and Schedule summaries refresh from the server.</Typography>
  </Stack>
}