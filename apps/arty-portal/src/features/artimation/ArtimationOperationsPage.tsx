import { useCallback, useState } from 'react'
import ArtimationInfrastructurePanel from './ArtimationInfrastructurePanel'
import { Alert, Button, Card, CardContent, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { canEditAutomation } from '../../services/api/artimationAutomationAuthoring'
import { readOperationalSettings, readWorkspaceRunners } from '../../services/api/artimationOperations'
import { artimationSessionStamp, canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
export default function ArtimationRunnersPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !canAuthorArtimation(session.context, P.artimationRunnerAdmin)) return <Alert severity="info">Runner inventory requires direct Target membership and Runner administration permission.</Alert>
  return <Runners key={stamp} />
}
function Runners() {
  const [skip, setSkip] = useState(0); const [type, setType] = useState(''); const [filter, setFilter] = useState(''); const [enabled, setEnabled] = useState('all')
  const loader = useCallback((target: string, signal: AbortSignal) => readWorkspaceRunners(target, signal, skip, filter, enabled === 'all' ? undefined : enabled === 'enabled'), [skip, filter, enabled]); const read = useArtimationRead(loader, true)
  return <Stack spacing={2}><Typography variant="h6">Runners</Typography><ArtimationInfrastructurePanel onChanged={read.reload} /><Typography color="text.secondary">Registered Organization and Provider runners for this Target workspace. Heartbeat time and enrollment reflect persisted state; they do not establish current availability.</Typography>
    <Stack component="form" direction={{ xs: 'column', md: 'row' }} spacing={2} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter(type.trim()) }}><TextField fullWidth label="Runner type filter" value={type} onChange={event => setType(event.target.value)} slotProps={{ htmlInput: { maxLength: 64 } }} /><TextField select label="Registration status" value={enabled} onChange={event => { setSkip(0); setEnabled(event.target.value) }} sx={{ minWidth: 200 }}><MenuItem value="all">All registrations</MenuItem><MenuItem value="enabled">Enabled</MenuItem><MenuItem value="disabled">Disabled</MenuItem></TextField><Button type="submit">Apply filter</Button><Button onClick={read.reload}>Refresh Runners</Button></Stack>
    <AuthoringReadState {...read} />{read.data?.totalCount === 0 && <Alert severity="info">No registered Runners match the current Target filters.</Alert>}
    {read.data?.items.map(item => <Card key={item.runnerInstanceId} variant="outlined"><CardContent><Stack spacing={1}><Typography variant="h6">{item.runnerType} · {item.scopeType}</Typography><Typography sx={{ overflowWrap: 'anywhere' }}>Runner: {item.runnerInstanceId}</Typography><Typography>Registration: {item.isEnabled ? 'Enabled' : 'Disabled'} · Workload enrollment: {item.workloadEnrolled ? 'Enrolled' : 'Not enrolled'}</Typography><Typography>Application {item.applicationVersion || 'Not reported'} · Protocol {item.protocolVersion} · Capacity limit {item.maxConcurrentJobs}</Typography><Typography>Last persisted heartbeat: {item.lastHeartbeatAtUtc}</Typography></Stack></CardContent></Card>)}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous Runners</Button><Typography>{read.data.totalCount} registered Runners</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next Runners</Button></Stack>}
  </Stack>
}
export function ArtimationSettingsPage() {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !canEditAutomation(session.context)) return <Alert severity="info">Operational Settings require Automation editing and Artifact definition management permissions.</Alert>
  return <Settings key={stamp} />
}
function Settings() {
  const read = useArtimationRead(readOperationalSettings, true); const policy = (value: boolean | null) => value === null ? 'Not configured' : value ? 'Required' : 'Not required'
  return <Stack spacing={2}><Stack direction="row" sx={{ justifyContent: 'space-between' }}><Typography variant="h6">Artimation Settings</Typography><Button onClick={read.reload}>Refresh Settings</Button></Stack><AuthoringReadState {...read} />
    {read.data && <><Card variant="outlined"><CardContent><Stack spacing={1}><Typography variant="h6">Effective runtime configuration</Typography><Typography>Protocol version: {read.data.protocolVersion}</Typography><Typography>Schedule sweep interval: {read.data.scheduleSweepIntervalSeconds} seconds</Typography><Typography>Schedule candidate timeout: {read.data.scheduleCandidateTimeoutSeconds} seconds</Typography></Stack></CardContent></Card>
      <Card variant="outlined"><CardContent><Stack spacing={1}><Typography variant="h6">Target applicability policy</Typography><Typography>{read.data.hasConfiguredApplicabilityPolicy ? 'Persisted policy configured' : 'No persisted applicability policy'}</Typography><Typography>Technology associations: {policy(read.data.requireTechnologyAssociations)}</Typography><Typography>Service agreement associations: {policy(read.data.requireServiceAgreementAssociations)}</Typography></Stack></CardContent></Card>
      <Typography variant="h6">Governed action catalog</Typography>{read.data.actions.map(action => <Card key={`${action.actionType}:${action.version}`} variant="outlined"><CardContent><Stack spacing={1}><Typography variant="subtitle1">{action.label} · Version {action.version}</Typography><Typography>{action.category} · {action.riskClassification} · {action.supportedRunnerTypes.join(', ')}</Typography><Typography>Publication: {action.enabledForPublication ? 'Enabled' : 'Unavailable'}{action.availabilityReason ? ` · ${action.availabilityReason}` : ''}</Typography>{action.requiredPermission && <Typography sx={{ overflowWrap: 'anywhere' }}>Required permission: {action.requiredPermission}</Typography>}</Stack></CardContent></Card>)}</>}
  </Stack>
}