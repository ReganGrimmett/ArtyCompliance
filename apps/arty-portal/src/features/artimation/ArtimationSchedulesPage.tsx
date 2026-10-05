import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { changeSchedule, previewSchedule, readSchedule, readScheduleCapabilities, readScheduleHistory, readSchedules, saveSchedule, type Schedule, type ScheduleCapabilities, type ScheduleDraft, type SchedulePreview } from '../../services/api/artimationSchedules'
import { artimationRoot, artimationSessionStamp, canCollectArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { ArtimationAssessmentPicker, ArtimationAutomationPicker } from './ArtimationExecutionPickers'
import ArtimationTestConnectionPicker from './ArtimationTestConnectionPicker'
const readable = (session: ReturnType<typeof useArtySession>) => Boolean(artimationSessionStamp(session) && session.context?.permissions.includes(P.artimationAutomationView))
export default function ArtimationSchedulesPage() {
  const session = useArtySession(); if (!readable(session)) return <Alert severity="info">Automation viewing permission is required for Schedules.</Alert>
  return <Schedules key={artimationSessionStamp(session)} />
}
function Schedules() {
  const session = useArtySession(); const [skip, setSkip] = useState(0); const [query, setQuery] = useState(''); const [filter, setFilter] = useState('')
  const loader = useCallback((target: string, signal: AbortSignal) => readSchedules(target, signal, skip, filter), [skip, filter]); const read = useArtimationRead(loader, true)
  const canManage = session.context!.permissions.includes(P.artimationScheduleManage) && canCollectArtimation(session.context!.permissions)
  return <Stack spacing={2}><Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', justifyContent: 'space-between', gap: 2 }}><Typography variant="h6">Schedules</Typography>{canManage && <Button component={Link} variant="contained" to={`${artimationRoot}/schedules/new`}>Create Schedule</Button>}</Stack>
    <Stack component="form" direction="row" spacing={2} onSubmit={event => { event.preventDefault(); setSkip(0); setFilter(query.trim()) }}><TextField label="Search Schedules" value={query} fullWidth onChange={event => setQuery(event.target.value)} slotProps={{ htmlInput: { maxLength: 256 } }} /><Button type="submit">Search</Button><Button onClick={read.reload}>Refresh</Button></Stack>
    <AuthoringReadState {...read} />{read.data?.totalCount === 0 && <Alert severity="info">No Schedules match the current Target workspace.</Alert>}
    {read.data?.items.map(item => <Card key={item.id} variant="outlined"><CardContent><Typography variant="h6" component={Link} to={`${artimationRoot}/schedules/${item.id}`}>{item.version.name}</Typography><Typography>{item.key} · {item.status} · Version {item.currentVersionNumber}</Typography><Typography color="text.secondary">{item.version.recurrence.recurrenceRule ?? 'One-time run'} · {item.version.recurrence.timeZoneId}</Typography></CardContent></Card>)}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button><Typography>{read.data.totalCount} Schedules</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
  </Stack>
}
export function ArtimationScheduleDetailPage() {
  const session = useArtySession(); const { scheduleId = '' } = useParams(); if (!readable(session)) return <Alert severity="info">Automation viewing permission is required for Schedules.</Alert>
  return <ScheduleDetail key={`${artimationSessionStamp(session)}:${scheduleId}`} id={scheduleId} />
}
function ScheduleDetail({ id }: { id: string }) {
  const loader = useCallback((target: string, signal: AbortSignal) => readSchedule(target, id, signal), [id]); const read = useArtimationRead(loader, Boolean(id)); const capabilities = useArtimationRead(readScheduleCapabilities, true)
  return <Stack spacing={2}><Button component={Link} to={`${artimationRoot}/schedules`}>Back to Schedules</Button><AuthoringReadState {...read} /><AuthoringReadState {...capabilities} />
    {capabilities.data && (!id || read.data) && <ScheduleBody key={read.data?.concurrencyToken ?? 'new'} current={read.data ?? undefined} capabilities={capabilities.data} reload={read.reload} />}</Stack>
}
function ScheduleBody({ current, capabilities, reload }: { current?: Schedule; capabilities: ScheduleCapabilities; reload: () => void }) {
  const session = useArtySession(); const navigate = useNavigate(); const target = session.context!.targetOrganizationId; const permissions = session.context!.permissions
  const mutable = current?.status !== 'Retired'; const manage = mutable && permissions.includes(P.artimationScheduleManage) && canCollectArtimation(permissions)
  const [historySkip, setHistorySkip] = useState(0); const historyLoader = useCallback((owner: string, signal: AbortSignal) => readScheduleHistory(owner, current!.id, signal, historySkip), [current, historySkip]); const history = useArtimationRead(historyLoader, Boolean(current))
  const [operation, setOperation] = useState<'pause' | 'resume' | 'retire' | null>(null); const mutation = useAuthoringMutation()
  const change = () => void mutation.run(async signal => { if (!current || !operation) return; await changeSchedule(target, current, operation, signal); if (!signal.aborted) { setOperation(null); reload() } })
  return <Stack spacing={3}><Typography variant="h5">{current ? `${current.version.name} · ${current.status}` : 'Create Schedule'}</Typography>
    {current && <Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', gap: 1 }}><Button disabled={mutation.busy} onClick={reload}>Reload server version</Button>
      {mutable && current.status !== 'Paused' && permissions.includes(P.artimationSchedulePause) && <Button disabled={mutation.busy} onClick={() => setOperation('pause')}>Pause Schedule</Button>}
      {mutable && current.status === 'Paused' && permissions.includes(P.artimationScheduleResume) && canCollectArtimation(permissions) && <Button disabled={mutation.busy} onClick={() => setOperation('resume')}>Resume Schedule</Button>}
      {mutable && permissions.includes(P.artimationScheduleManage) && <Button color="warning" disabled={mutation.busy} onClick={() => setOperation('retire')}>Retire Schedule</Button>}</Stack>}
    {mutation.message && <Alert severity="warning">{mutation.message} Reload the persisted Schedule to reconcile an uncertain result.</Alert>}
    {manage && <ScheduleForm current={current} capabilities={capabilities} saved={() => { if (current) reload() }} />}
    {!manage && !current && <Alert severity="info">Schedule creation requires Schedule management and collection permissions.</Alert>}
    {current && <><Typography variant="h6">Immutable Schedule history</Typography><AuthoringReadState {...history} />{history.data?.items.map(version => <Card key={version.id} variant="outlined"><CardContent><Stack spacing={1}>
      <Typography variant="h6">Version {version.versionNumber} · {version.name}</Typography><Typography>{version.recurrence.recurrenceRule ?? 'One-time run'} · {version.recurrence.timeZoneId}</Typography><Typography>Anchor UTC: {version.recurrence.anchorUtc}</Typography>
      <Typography>Misfire: {version.recurrence.misfirePolicy} · Catch-up limit {version.recurrence.maximumCatchUpOccurrences}</Typography><Typography>Overlap: {version.recurrence.overlapPolicy} · Concurrent limit {version.recurrence.maximumConcurrentRuns}</Typography>
      <Typography sx={{ overflowWrap: 'anywhere' }}>Artifact version: {version.artifactDefinitionVersionId}</Typography><Typography sx={{ overflowWrap: 'anywhere' }}>Recipe version: {version.artimationVersionId}</Typography><Typography sx={{ overflowWrap: 'anywhere' }}>Connection version: {version.connectionVersionId}</Typography>
      <Typography sx={{ overflowWrap: 'anywhere' }}>Assessment: {version.assessmentId ?? 'Organization run'}</Typography><Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>Fingerprint: {version.fingerprint}</Typography>
    </Stack></CardContent></Card>)}{history.data && <Stack direction="row" spacing={1}><Button disabled={!historySkip} onClick={() => setHistorySkip(Math.max(0, historySkip - 25))}>Previous versions</Button><Button disabled={historySkip + history.data.items.length >= history.data.totalCount} onClick={() => setHistorySkip(historySkip + 25)}>Next versions</Button></Stack>}</>}
    <Dialog open={operation !== null} onClose={() => !mutation.busy && setOperation(null)} fullWidth maxWidth="sm"><DialogTitle>{operation === 'pause' ? 'Pause Schedule?' : operation === 'resume' ? 'Resume Schedule?' : 'Retire Schedule?'}</DialogTitle><DialogContent><Typography>This changes future dispatch availability for the persisted Target Schedule. Prior versions, occurrences and runs remain preserved.</Typography></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={() => setOperation(null)}>Back</Button><Button disabled={mutation.busy} onClick={change}>Confirm</Button></DialogActions></Dialog>
    {!current && <Button onClick={() => navigate(`${artimationRoot}/schedules`)}>Return to Schedule inventory</Button>}
  </Stack>
}
function ScheduleForm({ current, capabilities, saved, fixedSelection }: { current?: Schedule; capabilities: ScheduleCapabilities; saved: () => void; fixedSelection?: { artifactDefinitionId: string; artifactDefinitionVersionId: string } }) {
  const session = useArtySession(); const navigate = useNavigate(); const [key, setKey] = useState(''); const [name, setName] = useState(current?.version.name ?? '')
  const [selection, setSelection] = useState({ artifactDefinitionId: fixedSelection?.artifactDefinitionId ?? current?.version.artifactDefinitionId ?? '', artifactDefinitionVersionId: fixedSelection?.artifactDefinitionVersionId ?? current?.version.artifactDefinitionVersionId ?? '' })
  const [connection, setConnection] = useState({ connectionId: current?.version.connectionId ?? '', connectionVersionId: current?.version.connectionVersionId ?? '' }); const [assessment, setAssessment] = useState<string | null>(current?.version.assessmentId ?? null); const [variables, setVariables] = useState('{}')
  const [initial] = useState(() => current?.version.recurrence ?? { ...capabilities.defaults, anchorUtc: new Date(Date.now() + 3600000).toISOString() })
  const [anchor, setAnchor] = useState(initial.anchorUtc.replace(/Z$/, '')); const [ends, setEnds] = useState(initial.endsAtUtc?.replace(/Z$/, '') ?? ''); const [zone, setZone] = useState(initial.timeZoneId); const [rule, setRule] = useState(initial.recurrenceRule ?? '')
  const [misfire, setMisfire] = useState(initial.misfirePolicy); const [catchup, setCatchup] = useState(initial.maximumCatchUpOccurrences); const [overlap, setOverlap] = useState(initial.overlapPolicy); const [concurrency, setConcurrency] = useState(initial.maximumConcurrentRuns); const [grace, setGrace] = useState(initial.misfireGraceSeconds)
  const [preview, setPreview] = useState<{ identity: string; receipt: SchedulePreview } | null>(null); const [confirm, setConfirm] = useState(false); const mutation = useAuthoringMutation()
  const utc = (value: string, original?: string | null) => {
    if (original && value === original.replace(/Z$/, '')) return original
    return value && Number.isFinite(Date.parse(`${value}Z`)) ? new Date(`${value}Z`).toISOString() : ''
  }
  const draft: ScheduleDraft = { name: name.trim(), selection: { ...selection, ...connection, assessmentId: assessment, initialVariablesJson: variables }, recurrence: { anchorUtc: utc(anchor, initial.anchorUtc), endsAtUtc: ends ? utc(ends, initial.endsAtUtc) : null, timeZoneId: zone, recurrenceRule: rule.trim() || null, misfirePolicy: misfire, maximumCatchUpOccurrences: catchup, overlapPolicy: overlap, maximumConcurrentRuns: concurrency, misfireGraceSeconds: grace } }
  const identity = JSON.stringify([current?.concurrencyToken, key, draft]); const validVariables = (() => { try { const value: unknown = JSON.parse(variables); return value !== null && typeof value === 'object' && !Array.isArray(value) } catch { return false } })()
  const ready = Boolean(draft.name && selection.artifactDefinitionVersionId && connection.connectionVersionId && draft.recurrence.anchorUtc && zone && validVariables && (current || key.trim()))
  return <Card variant="outlined"><CardContent><Stack spacing={2}><Typography variant="h6">{current ? 'New immutable Schedule version' : 'Schedule configuration'}</Typography>
    {current && <Alert severity="info">Private runtime variables are not read back from historical versions. Enter the variables required by this new version.</Alert>}
    {!current && <TextField label="Schedule key" value={key} disabled={mutation.busy} onChange={event => setKey(event.target.value)} slotProps={{ htmlInput: { maxLength: 128 } }} />}
    <TextField label="Schedule name" value={name} disabled={mutation.busy} onChange={event => setName(event.target.value)} slotProps={{ htmlInput: { maxLength: 256 } }} />
    <ArtimationAutomationPicker value={selection} disabled={mutation.busy || Boolean(fixedSelection)} onChange={value => { setSelection(value); setConnection({ connectionId: '', connectionVersionId: '' }) }} />
    <ArtimationTestConnectionPicker labelPrefix="Schedule" value={connection} disabled={mutation.busy} onChange={setConnection} />
    {session.context!.permissions.includes(P.assessmentView) && <ArtimationAssessmentPicker value={assessment} onChange={setAssessment} disabled={mutation.busy} />}
    <TextField label="Schedule runtime variables (JSON)" multiline minRows={3} value={variables} disabled={mutation.busy} onChange={event => setVariables(event.target.value)} slotProps={{ htmlInput: { maxLength: 65536 } }} helperText="Nonsecret variables only. Provider authentication is governed by the Connection." />
    <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}><TextField fullWidth label="Anchor UTC" type="datetime-local" value={anchor} disabled={mutation.busy} onChange={event => setAnchor(event.target.value)} slotProps={{ inputLabel: { shrink: true }, htmlInput: { step: 0.001 } }} /><TextField fullWidth label="End UTC (optional)" type="datetime-local" value={ends} disabled={mutation.busy} onChange={event => setEnds(event.target.value)} slotProps={{ inputLabel: { shrink: true }, htmlInput: { step: 0.001 } }} /></Stack>
    <TextField label="Recurrence time zone" value={zone} disabled={mutation.busy} onChange={event => setZone(event.target.value)} helperText="Server-validated time zone for recurring wall-clock times and DST." slotProps={{ htmlInput: { maxLength: 128 } }} />
    <TextField label="Recurrence rule (optional)" value={rule} disabled={mutation.busy} onChange={event => setRule(event.target.value)} helperText="Leave empty for a one-time run. The existing calendar engine validates the recurrence rule." slotProps={{ htmlInput: { maxLength: 256 } }} />
    <TextField select label="Misfire policy" value={misfire} disabled={mutation.busy} onChange={event => { setMisfire(event.target.value); setCatchup(1) }}>{capabilities.misfirePolicies.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField>
    <TextField label="Maximum catch-up occurrences" type="number" value={catchup} disabled={mutation.busy || misfire === capabilities.defaults.misfirePolicy || misfire === 'SkipMissed'} onChange={event => setCatchup(Number(event.target.value))} slotProps={{ htmlInput: { min: 1, max: capabilities.maximumCatchUpOccurrences } }} />
    <TextField select label="Overlap policy" value={overlap} disabled={mutation.busy} onChange={event => { setOverlap(event.target.value); setConcurrency(1) }}>{capabilities.overlapPolicies.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField>
    <TextField label="Maximum concurrent runs" type="number" value={concurrency} disabled={mutation.busy || overlap === capabilities.defaults.overlapPolicy} onChange={event => setConcurrency(Number(event.target.value))} slotProps={{ htmlInput: { min: 1, max: capabilities.maximumConcurrentRuns } }} />
    <TextField label="Misfire grace seconds" type="number" value={grace} disabled={mutation.busy} onChange={event => setGrace(Number(event.target.value))} slotProps={{ htmlInput: { min: 0, max: capabilities.maximumMisfireGraceSeconds } }} />
    {mutation.message && <Alert severity="warning">{mutation.message} Reconcile the persisted inventory after uncertain delivery before creating another Schedule.</Alert>}
    {preview?.identity === identity && <Alert severity="info">Server recurrence preview · {preview.receipt.connectivityStatus}{preview.receipt.occurrencesUtc.map(value => <Typography key={value}>{new Date(value).toISOString()}</Typography>)}{preview.receipt.occurrencesUtc.length === 0 && <Typography>No occurrences in the requested range.</Typography>}</Alert>}
    <Stack direction="row" spacing={2}><Button disabled={mutation.busy || !ready} onClick={() => void mutation.run(async signal => { const receipt = await previewSchedule(session.context!.targetOrganizationId, draft, signal); if (!signal.aborted) setPreview({ identity, receipt }) })}>Preview Schedule</Button><Button variant="contained" disabled={mutation.busy || !ready || preview?.identity !== identity} onClick={() => setConfirm(true)}>{current ? 'Publish Schedule version' : 'Create validated Schedule'}</Button></Stack>
    <Dialog open={confirm} onClose={() => !mutation.busy && setConfirm(false)} fullWidth maxWidth="sm"><DialogTitle>{current ? 'Publish immutable Schedule version?' : 'Create governed Schedule?'}</DialogTitle><DialogContent><Typography>The server revalidates the exact published source, Connection and Assessment. Recurrence preview does not establish successful collection.</Typography></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={() => setConfirm(false)}>Back</Button><Button disabled={mutation.busy || preview?.identity !== identity} onClick={() => void mutation.run(async signal => { const result = await saveSchedule(session.context!.targetOrganizationId, draft, signal, key.trim(), current); if (!signal.aborted) { setConfirm(false); if (current) saved(); else navigate(`${artimationRoot}/schedules/${result.id}`) } })}>Confirm</Button></DialogActions></Dialog>
  </Stack></CardContent></Card>
}
export function ArtifactScheduleConfiguration({ definitionId, versionId }: { definitionId: string; versionId: string }) {
  const session = useArtySession()
  const allowed = Boolean(definitionId && versionId && session.context?.permissions.includes(P.artimationScheduleManage) && canCollectArtimation(session.context?.permissions))
  const loader = useCallback((target: string, signal: AbortSignal) => readScheduleCapabilities(target, signal), [])
  const capabilities = useArtimationRead(loader, allowed, `${definitionId}:${versionId}`)
  if (!definitionId || !versionId) return <Alert severity="info">Publish and bind the Artifact automation before configuring a Schedule. Recipe publication alone does not activate collection.</Alert>
  if (!allowed) return <Alert severity="info">Schedule management and collection permissions with an approved Connection are required.</Alert>
  return <><AuthoringReadState {...capabilities} />{capabilities.data && <ScheduleForm key={`${artimationSessionStamp(session)}:${definitionId}:${versionId}`} capabilities={capabilities.data} fixedSelection={{ artifactDefinitionId: definitionId, artifactDefinitionVersionId: versionId }} saved={capabilities.reload} />}</>
}