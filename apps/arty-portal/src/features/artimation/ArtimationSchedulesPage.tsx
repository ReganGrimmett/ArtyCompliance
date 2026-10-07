import { useCallback, useState } from 'react'
import { Accordion, AccordionDetails, AccordionSummary, Alert, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { readExecutionAutomation } from '../../services/api/artimationRuns'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { changeSchedule, previewSchedule, readSchedule, readScheduleCapabilities, readScheduleHistory, readSchedules, saveSchedule, type Schedule, type ScheduleCapabilities, type ScheduleDraft, type SchedulePreview } from '../../services/api/artimationSchedules'
import { artimationRoot, artimationSessionStamp, canCollectArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { ArtimationAssessmentPicker, ArtimationAutomationPicker } from './ArtimationExecutionPickers'
import ArtimationTestConnectionPicker from './ArtimationTestConnectionPicker'
import { friendlyRunnerLabel, friendlyScheduleStatus } from './artimationDisplayLabels'
const readable = (session: ReturnType<typeof useArtySession>) => Boolean(artimationSessionStamp(session) && session.context?.permissions.includes(P.artimationAutomationView))
const simpleFrequency = (rule: string | null | undefined) => !rule ? 'once' : /^FREQ=DAILY(?:;INTERVAL=1)?$/i.test(rule) ? 'daily' : /^FREQ=WEEKLY(?:;INTERVAL=1)?$/i.test(rule) ? 'weekly' : 'saved'
const frequencyRule = (value: string, current: string) => value === 'once' ? '' : value === 'daily' ? 'FREQ=DAILY' : value === 'weekly' ? 'FREQ=WEEKLY' : current
const scheduleSummary = (rule: string | null | undefined) => simpleFrequency(rule) === 'once' ? 'One-time collection' : simpleFrequency(rule) === 'daily' ? 'Daily collection' : simpleFrequency(rule) === 'weekly' ? 'Weekly collection' : 'Custom saved schedule'
const commonTimeZones = [
  ['UTC', 'UTC'], ['America/New_York', 'Eastern Time'], ['America/Chicago', 'Central Time'],
  ['America/Denver', 'Mountain Time'], ['America/Los_Angeles', 'Pacific Time'], ['America/Anchorage', 'Alaska Time'],
  ['Pacific/Honolulu', 'Hawaii Time']
] as const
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
    <AuthoringReadState {...read} />{read.data?.totalCount === 0 && <Alert severity="info">No Schedules match the current organization.</Alert>}
    {read.data?.items.map(item => <Card key={item.id} variant="outlined"><CardContent><Stack spacing={0.75}>
      <Typography variant="h6" component={Link} to={artimationRoot + '/schedules/' + item.id}>{item.version.name}</Typography>
      <Typography>{friendlyScheduleStatus(item.status)}</Typography>
      <Typography color="text.secondary">{scheduleSummary(item.version.recurrence.recurrenceRule)} · {item.version.recurrence.timeZoneId}</Typography>
      <Typography variant="body2">Next run: {item.nextOccurrenceUtc ? new Date(item.nextOccurrenceUtc).toLocaleString() : item.cursorInitialized === undefined ? 'Not available' : 'No future run scheduled'}</Typography>
      <Typography variant="body2">Collection method: {friendlyRunnerLabel(item.version.runnerType)}</Typography>
      {item.originArtifactId && session.context!.permissions.includes(P.artifactView) && <Button component={Link} to={'/artifacts/' + encodeURIComponent(item.originArtifactId) + '?tab=automation'} sx={{ alignSelf: 'flex-start', color: 'primary.dark' }}>Open Artifact Automation</Button>}
    </Stack></CardContent></Card>)}
    {read.data && <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous</Button><Typography>{read.data.totalCount} Schedules</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next</Button></Stack>}
  </Stack>
}
export function ArtimationScheduleDetailPage() {
  const session = useArtySession(); const { scheduleId = '' } = useParams(); if (!readable(session)) return <Alert severity="info">Automation viewing permission is required for Schedules.</Alert>
  return <ScheduleDetail key={`${artimationSessionStamp(session)}:${scheduleId}`} id={scheduleId} />
}
function ScheduleDetail({ id, artifactId, fixedSelection, onSaved }: { id: string; artifactId?: string; fixedSelection?: { artifactDefinitionId: string; artifactDefinitionVersionId: string }; onSaved?: (schedule: Schedule) => void }) {
  const loader = useCallback((target: string, signal: AbortSignal) => readSchedule(target, id, signal, artifactId), [id, artifactId]); const read = useArtimationRead(loader, Boolean(id)); const capabilities = useArtimationRead(readScheduleCapabilities, true)
  return <Stack spacing={2}>{!artifactId && <Button component={Link} to={`${artimationRoot}/schedules`}>Back to Schedules</Button>}<AuthoringReadState {...read} /><AuthoringReadState {...capabilities} />
    {capabilities.data && (!id || read.data) && <ScheduleBody key={read.data?.concurrencyToken ?? 'new'} current={read.data ?? undefined} capabilities={capabilities.data} reload={read.reload} verified={!read.error && !capabilities.error} artifactId={artifactId} fixedSelection={fixedSelection} onSaved={onSaved} />}</Stack>
}
function ScheduleBody({ current, capabilities, reload, verified, artifactId, fixedSelection, onSaved }: { current?: Schedule; capabilities: ScheduleCapabilities; reload: () => void; verified: boolean; artifactId?: string; fixedSelection?: { artifactDefinitionId: string; artifactDefinitionVersionId: string }; onSaved?: (schedule: Schedule) => void }) {
  const session = useArtySession(); const navigate = useNavigate(); const target = session.context!.targetOrganizationId; const permissions = session.context!.permissions
  const canAudit = permissions.includes(P.artimationAuditView)
  const mutable = current?.status !== 'Retired'; const manage = verified && mutable && (!fixedSelection || Boolean(fixedSelection.artifactDefinitionId && fixedSelection.artifactDefinitionVersionId)) && permissions.includes(P.artimationScheduleManage) && canCollectArtimation(permissions)
  const [historySkip, setHistorySkip] = useState(0); const historyLoader = useCallback((owner: string, signal: AbortSignal) => readScheduleHistory(owner, current!.id, signal, historySkip, artifactId), [current, historySkip, artifactId]); const history = useArtimationRead(historyLoader, Boolean(current))
  const [operation, setOperation] = useState<'pause' | 'resume' | 'retire' | null>(null); const mutation = useAuthoringMutation()
  const change = () => void mutation.run(async signal => { if (!current || !operation || !verified) return; const result = await changeSchedule(target, current, operation, signal); if (!signal.aborted) { setOperation(null); onSaved?.(result); reload() } })
  return <Stack spacing={3}><Typography variant="h5">{current ? [current.version.name, friendlyScheduleStatus(current.status)].join(' · ') : 'Create Schedule'}</Typography>
    {current && <Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', gap: 1 }}><Button disabled={mutation.busy} onClick={reload}>Reload server version</Button>
      {mutable && current.status !== 'Paused' && permissions.includes(P.artimationSchedulePause) && <Button disabled={mutation.busy || !verified} onClick={() => setOperation('pause')}>Pause Schedule</Button>}
      {mutable && current.status === 'Paused' && permissions.includes(P.artimationScheduleResume) && canCollectArtimation(permissions) && <Button disabled={mutation.busy || !verified} onClick={() => setOperation('resume')}>Resume Schedule</Button>}
      {mutable && permissions.includes(P.artimationScheduleManage) && <Button color="error" disabled={mutation.busy || !verified} onClick={() => setOperation('retire')}>Retire Schedule</Button>}</Stack>}
    {mutation.message && <Alert severity="warning">{mutation.message} Reload the saved Schedule before retrying.</Alert>}
    {manage && <ScheduleForm current={current} capabilities={capabilities} artifactId={artifactId} fixedSelection={fixedSelection} onSaved={onSaved} saved={() => { if (current) reload() }} />}
    {!manage && !current && <Alert severity="info">Schedule creation requires Schedule management and collection permissions.</Alert>}
    {current && <><Typography variant="h6">Schedule history</Typography><AuthoringReadState {...history} />{history.data?.items.map(version => <Card key={version.id} variant="outlined"><CardContent><Stack spacing={1}>
      <Typography variant="h6">Version {version.versionNumber} · {version.name}</Typography>
      <Typography>{scheduleSummary(version.recurrence.recurrenceRule)} · {version.recurrence.timeZoneId}</Typography>
      <Typography>First run: {new Date(version.recurrence.anchorUtc).toLocaleString()}</Typography>
      <Typography>Collection scope: {version.assessmentId ? 'Selected Assessment' : 'Organization-wide collection'}</Typography>
      <Typography>Execution settings: Saved and versioned by ARTY</Typography>
      {!artifactId && canAudit && <Accordion disableGutters elevation={0} sx={{ border: 1, borderColor: 'divider', '&::before': { display: 'none' } }}>
        <AccordionSummary><Typography sx={{ fontWeight: 700 }}>Technical schedule details</Typography></AccordionSummary>
        <AccordionDetails><Stack spacing={0.75}>
          <Typography sx={{ overflowWrap: 'anywhere' }}>Recurrence rule: {version.recurrence.recurrenceRule ?? 'One-time run'}</Typography>
          <Typography sx={{ overflowWrap: 'anywhere' }}>Anchor UTC: {version.recurrence.anchorUtc}</Typography>
          <Typography>Missed run policy: {version.recurrence.misfirePolicy} · Catch-up limit {version.recurrence.maximumCatchUpOccurrences}</Typography>
          <Typography>Overlap policy: {version.recurrence.overlapPolicy} · Concurrent limit {version.recurrence.maximumConcurrentRuns}</Typography>
          <Typography sx={{ overflowWrap: 'anywhere' }}>Artifact version: {version.artifactDefinitionVersionId}</Typography>
          <Typography sx={{ overflowWrap: 'anywhere' }}>Recipe version: {version.artimationVersionId}</Typography>
          <Typography sx={{ overflowWrap: 'anywhere' }}>Connection version: {version.connectionVersionId}</Typography>
          <Typography sx={{ overflowWrap: 'anywhere' }}>Assessment identifier: {version.assessmentId ?? 'Organization run'}</Typography>
          <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>Fingerprint: {version.fingerprint}</Typography>
        </Stack></AccordionDetails>
      </Accordion>}
    </Stack></CardContent></Card>)}{history.data && <Stack direction="row" spacing={1}><Button disabled={!historySkip} onClick={() => setHistorySkip(Math.max(0, historySkip - 25))}>Previous versions</Button><Button disabled={historySkip + history.data.items.length >= history.data.totalCount} onClick={() => setHistorySkip(historySkip + 25)}>Next versions</Button></Stack>}</>}
    <Dialog open={operation !== null} onClose={() => !mutation.busy && setOperation(null)} fullWidth maxWidth="sm"><DialogTitle>{operation === 'pause' ? 'Pause Schedule?' : operation === 'resume' ? 'Resume Schedule?' : 'Retire Schedule?'}</DialogTitle><DialogContent><Typography>This changes future collection times. Previous schedules and runs remain available in history.</Typography></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={() => setOperation(null)}>Back</Button><Button disabled={mutation.busy || !verified} onClick={change}>Confirm</Button></DialogActions></Dialog>
    {!current && !artifactId && <Button onClick={() => navigate(`${artimationRoot}/schedules`)}>Return to Schedule inventory</Button>}
  </Stack>
}
function ScheduleForm({ current, capabilities, saved, artifactId, fixedSelection, onSaved }: { current?: Schedule; capabilities: ScheduleCapabilities; saved: () => void; artifactId?: string; onSaved?: (schedule: Schedule) => void; fixedSelection?: { artifactDefinitionId: string; artifactDefinitionVersionId: string } }) {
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
  const authority = fixedSelection ? { artifactId: artifactId ?? null, connectionId: null, connectionVersionId: null } : { artifactId: null, ...connection }
  const draft: ScheduleDraft = { name: name.trim(), selection: { ...selection, ...authority, assessmentId: assessment, initialVariablesJson: fixedSelection ? '{}' : variables }, recurrence: { anchorUtc: utc(anchor, initial.anchorUtc), endsAtUtc: ends ? utc(ends, initial.endsAtUtc) : null, timeZoneId: zone, recurrenceRule: rule.trim() || null, misfirePolicy: fixedSelection ? capabilities.defaults.misfirePolicy : misfire, maximumCatchUpOccurrences: fixedSelection ? capabilities.defaults.maximumCatchUpOccurrences : catchup, overlapPolicy: fixedSelection ? capabilities.defaults.overlapPolicy : overlap, maximumConcurrentRuns: fixedSelection ? capabilities.defaults.maximumConcurrentRuns : concurrency, misfireGraceSeconds: fixedSelection ? capabilities.defaults.misfireGraceSeconds : grace } }
  const automationLoader = useCallback((target: string, signal: AbortSignal) => readExecutionAutomation(target, selection.artifactDefinitionId, selection.artifactDefinitionVersionId, signal), [selection.artifactDefinitionId, selection.artifactDefinitionVersionId])
  const fixedAutomation = useArtimationRead(automationLoader, Boolean(fixedSelection && selection.artifactDefinitionVersionId))
  const identity = JSON.stringify([current?.concurrencyToken, key, draft]); const validVariables = (() => { try { const value: unknown = JSON.parse(variables); return value !== null && typeof value === 'object' && !Array.isArray(value) } catch { return false } })()
  const ready = Boolean(draft.name && selection.artifactDefinitionVersionId && (!fixedSelection || fixedAutomation.data && !fixedAutomation.error) && (fixedSelection || connection.connectionVersionId) && draft.recurrence.anchorUtc && zone && (fixedSelection || validVariables) && (current || fixedSelection || key.trim()))
  return <Card variant="outlined"><CardContent><Stack spacing={2}><Typography variant="h6">{fixedSelection ? current ? 'Update schedule' : 'Schedule settings' : current ? 'New immutable Schedule version' : 'Schedule configuration'}</Typography>
    {current && !fixedSelection && <Alert severity="info">Private runtime variables are not read back from historical versions. Enter the variables required by this new version.</Alert>}
    {!current && !fixedSelection && <TextField label="Schedule key" value={key} disabled={mutation.busy} onChange={event => setKey(event.target.value)} slotProps={{ htmlInput: { maxLength: 128 } }} />}
    <TextField label="Schedule name" value={name} disabled={mutation.busy} onChange={event => setName(event.target.value)} slotProps={{ htmlInput: { maxLength: 256 } }} />
    {fixedSelection ? <><AuthoringReadState {...fixedAutomation} />{fixedAutomation.data && <Typography>Collection workflow: {fixedAutomation.data.name}</Typography>}</> : <ArtimationAutomationPicker value={selection} disabled={mutation.busy} onChange={value => { setSelection(value); setConnection({ connectionId: '', connectionVersionId: '' }) }} />}
    {fixedSelection ? <Alert severity="info">ARTY will use this Artifact's saved collection setup automatically.</Alert> : <ArtimationTestConnectionPicker labelPrefix="Schedule" value={connection} disabled={mutation.busy} onChange={setConnection} />}
    {session.context!.permissions.includes(P.assessmentView) && <ArtimationAssessmentPicker value={assessment} onChange={setAssessment} disabled={mutation.busy} />}
    {!fixedSelection && <TextField label="Schedule runtime variables (JSON)" multiline minRows={3} value={variables} disabled={mutation.busy} onChange={event => setVariables(event.target.value)} slotProps={{ htmlInput: { maxLength: 65536 } }} helperText="Nonsecret variables only. Provider authentication is governed by the Connection." />}
    {fixedSelection ? <>
      <TextField select label="Run frequency" value={simpleFrequency(rule)} disabled={mutation.busy} onChange={event => setRule(frequencyRule(event.target.value, rule))} helperText={simpleFrequency(rule) === 'saved' ? 'This existing schedule uses a custom frequency. Select another option to simplify it.' : 'Choose how often ARTY should collect this Artifact.'}>
        <MenuItem value="once">One time</MenuItem><MenuItem value="daily">Daily</MenuItem><MenuItem value="weekly">Weekly</MenuItem>{simpleFrequency(rule) === 'saved' && <MenuItem value="saved">Existing custom frequency</MenuItem>}
      </TextField>
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}><TextField fullWidth label="First run" type="datetime-local" value={anchor} disabled={mutation.busy} onChange={event => setAnchor(event.target.value)} slotProps={{ inputLabel: { shrink: true }, htmlInput: { step: 0.001 } }} /><TextField fullWidth label="Stop after (optional)" type="datetime-local" value={ends} disabled={mutation.busy} onChange={event => setEnds(event.target.value)} slotProps={{ inputLabel: { shrink: true }, htmlInput: { step: 0.001 } }} /></Stack>
      <TextField select label="Time zone" value={zone} disabled={mutation.busy} onChange={event => setZone(event.target.value)} helperText="ARTY adjusts recurring collection times for daylight saving time.">
        {!commonTimeZones.some(([value]) => value === zone) && <MenuItem value={zone}>{zone} (saved)</MenuItem>}{commonTimeZones.map(([value, label]) => <MenuItem key={value} value={value}>{label}</MenuItem>)}
      </TextField>
      <Alert severity="info">ARTY manages retry behavior, overlapping runs, and other execution safeguards automatically.</Alert>
    </> : <>
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}><TextField fullWidth label="Anchor UTC" type="datetime-local" value={anchor} disabled={mutation.busy} onChange={event => setAnchor(event.target.value)} slotProps={{ inputLabel: { shrink: true }, htmlInput: { step: 0.001 } }} /><TextField fullWidth label="End UTC (optional)" type="datetime-local" value={ends} disabled={mutation.busy} onChange={event => setEnds(event.target.value)} slotProps={{ inputLabel: { shrink: true }, htmlInput: { step: 0.001 } }} /></Stack>
      <TextField label="Recurrence time zone" value={zone} disabled={mutation.busy} onChange={event => setZone(event.target.value)} helperText="Server-validated time zone for recurring wall-clock times and DST." slotProps={{ htmlInput: { maxLength: 128 } }} />
      <TextField label="Recurrence rule (optional)" value={rule} disabled={mutation.busy} onChange={event => setRule(event.target.value)} helperText="Leave empty for a one-time run. The existing calendar engine validates the recurrence rule." slotProps={{ htmlInput: { maxLength: 256 } }} />
      <TextField select label="Misfire policy" value={misfire} disabled={mutation.busy} onChange={event => { setMisfire(event.target.value); setCatchup(1) }}>{capabilities.misfirePolicies.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField>
      <TextField label="Maximum catch-up occurrences" type="number" value={catchup} disabled={mutation.busy || misfire === capabilities.defaults.misfirePolicy || misfire === 'SkipMissed'} onChange={event => setCatchup(Number(event.target.value))} slotProps={{ htmlInput: { min: 1, max: capabilities.maximumCatchUpOccurrences } }} />
      <TextField select label="Overlap policy" value={overlap} disabled={mutation.busy} onChange={event => { setOverlap(event.target.value); setConcurrency(1) }}>{capabilities.overlapPolicies.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField>
      <TextField label="Maximum concurrent runs" type="number" value={concurrency} disabled={mutation.busy || overlap === capabilities.defaults.overlapPolicy} onChange={event => setConcurrency(Number(event.target.value))} slotProps={{ htmlInput: { min: 1, max: capabilities.maximumConcurrentRuns } }} />
      <TextField label="Misfire grace seconds" type="number" value={grace} disabled={mutation.busy} onChange={event => setGrace(Number(event.target.value))} slotProps={{ htmlInput: { min: 0, max: capabilities.maximumMisfireGraceSeconds } }} />
    </>}
    {mutation.message && <Alert severity="warning">{mutation.message} Reconcile the persisted inventory after uncertain delivery before creating another Schedule.</Alert>}
    {preview?.identity === identity && <Alert severity="info">{fixedSelection ? 'Upcoming collection times' : `Server recurrence preview · ${preview.receipt.connectivityStatus}`}{preview.receipt.occurrencesUtc.map(value => <Typography key={value}>{fixedSelection ? new Date(value).toLocaleString() : new Date(value).toISOString()}</Typography>)}{preview.receipt.occurrencesUtc.length === 0 && <Typography>No occurrences in the requested range.</Typography>}</Alert>}
    <Stack direction="row" spacing={2}><Button disabled={mutation.busy || !ready} onClick={() => void mutation.run(async signal => { const receipt = await previewSchedule(session.context!.targetOrganizationId, draft, signal); if (!signal.aborted) setPreview({ identity, receipt }) })}>Preview Schedule</Button><Button variant="contained" disabled={mutation.busy || !ready || preview?.identity !== identity} onClick={() => setConfirm(true)}>{fixedSelection ? current ? 'Save schedule changes' : 'Save schedule' : current ? 'Publish Schedule version' : 'Create validated Schedule'}</Button></Stack>
    <Dialog open={confirm} onClose={() => !mutation.busy && setConfirm(false)} fullWidth maxWidth="sm"><DialogTitle>{fixedSelection ? current ? 'Save schedule changes?' : 'Save this schedule?' : current ? 'Publish immutable Schedule version?' : 'Create governed Schedule?'}</DialogTitle><DialogContent><Typography>{fixedSelection ? "ARTY will use this Artifact's published automation and saved connection. Confirm the collection timing and optional Assessment." : 'The server revalidates the exact published source, Connection and Assessment. Recurrence preview does not establish successful collection.'}</Typography></DialogContent><DialogActions><Button disabled={mutation.busy} onClick={() => setConfirm(false)}>Back</Button><Button disabled={mutation.busy || preview?.identity !== identity} onClick={() => void mutation.run(async signal => { const result = await saveSchedule(session.context!.targetOrganizationId, draft, signal, fixedSelection ? '' : key.trim(), current); if (!signal.aborted) { setConfirm(false); if (onSaved) onSaved(result); if (current) saved(); else if (!onSaved) navigate(`${artimationRoot}/schedules/${result.id}`) } })}>Confirm</Button></DialogActions></Dialog>
  </Stack></CardContent></Card>
}
export function ArtifactScheduleConfiguration({ artifactId, definitionId, versionId }: { artifactId: string; definitionId: string; versionId: string }) {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !session.context?.permissions.includes(P.artimationAutomationView) || !session.context.permissions.includes(P.artifactView)) return <Alert severity="info">Artifact and Automation viewing permissions are required for Schedule settings.</Alert>
  return <ArtifactSchedules key={`${stamp}:${artifactId}:${definitionId}:${versionId}`} artifactId={artifactId} definitionId={definitionId} versionId={versionId} />
}
function ArtifactSchedules({ artifactId, definitionId, versionId }: { artifactId: string; definitionId: string; versionId: string }) {
  const session = useArtySession(); const [skip, setSkip] = useState(0); const [selected, setSelected] = useState<string | null>(null)
  const loader = useCallback((target: string, signal: AbortSignal) => readSchedules(target, signal, skip, '', '', artifactId), [artifactId, skip])
  const read = useArtimationRead(loader, Boolean(artifactId))
  const manage = Boolean(definitionId && versionId && session.context!.permissions.includes(P.artimationScheduleManage) && canCollectArtimation(session.context!.permissions))
  return <Stack spacing={2}><AuthoringReadState {...read} />
    {!versionId && <Alert severity="info">Publish and bind the Artifact automation before configuring a Schedule. Recipe publication alone does not activate collection.</Alert>}
    {read.data?.totalCount === 0 && <Alert severity="info">No governed Schedules are configured for this Artifact.</Alert>}
    {read.data?.items.map(item => <Card variant="outlined" key={item.id}><CardContent><Stack spacing={1}><Typography sx={{ fontWeight: 750 }}>{item.version.name} · {friendlyScheduleStatus(item.status)}</Typography><Typography variant="body2">{scheduleSummary(item.version.recurrence.recurrenceRule)} · {item.version.recurrence.timeZoneId}</Typography><Button disabled={Boolean(read.error)} onClick={() => setSelected(item.id)}>Open Artifact Schedule</Button></Stack></CardContent></Card>)}
    <Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', gap: 1 }}><Button onClick={read.reload}>Refresh Artifact Schedules</Button>{manage && <Button disabled={Boolean(read.error)} onClick={() => setSelected('')}>Configure Artifact Schedule</Button>}</Stack>
    {read.data && <Stack direction="row" spacing={1}><Button disabled={!skip} onClick={() => setSkip(Math.max(0, skip - 25))}>Previous Artifact Schedules</Button><Typography>{read.data.totalCount} Schedules</Typography><Button disabled={skip + read.data.items.length >= read.data.totalCount} onClick={() => setSkip(skip + 25)}>Next Artifact Schedules</Button></Stack>}
    <Dialog open={selected !== null} onClose={() => setSelected(null)} fullWidth maxWidth="md"><DialogTitle>Artifact Schedule settings</DialogTitle><DialogContent>{selected !== null && <ScheduleDetail key={selected} id={selected} artifactId={artifactId} fixedSelection={{ artifactDefinitionId: definitionId, artifactDefinitionVersionId: versionId }} onSaved={result => { setSelected(result.id); read.reload() }} />}</DialogContent><DialogActions><Button onClick={() => setSelected(null)}>Close Schedule settings</Button></DialogActions></Dialog>
  </Stack>
}
